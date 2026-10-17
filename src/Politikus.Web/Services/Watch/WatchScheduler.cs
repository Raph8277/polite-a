using System.Collections.Concurrent;
using System.Threading.Channels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Politikus.Web.Models;
using Politikus.Web.Services.News;

namespace Politikus.Web.Services.Watch;

/// <summary>Une tâche de veille : détecte, et dépose ses trouvailles dans la file de validation.</summary>
public interface IWatchJob
{
    /// <summary>Identifiant stable (clé de l'état persistant).</summary>
    string Name { get; }
    string Title { get; }

    /// <summary>Prochaine exécution, d'après la précédente (null : jamais exécutée).</summary>
    DateTime NextRunUtc(DateTime? lastRunUtc, DateTime nowUtc);

    /// <summary>Exécute la tâche et renvoie un compte rendu court (affiché dans /veille).</summary>
    Task<string> RunAsync(CancellationToken ct);
}

public sealed record JobRunStatus(string Name, string Title, DateTime? LastRunUtc, DateTime? NextRunUtc,
    bool IsRunning, string? LastResult, string? LastError);

/// <summary>État des tâches (affiché dans /veille) et canal pour en lancer une à la demande.</summary>
public sealed class WatchStatus
{
    private readonly Channel<string> _requests = Channel.CreateUnbounded<string>();

    public ConcurrentDictionary<string, JobRunStatus> Jobs { get; } = new();
    public event Action? Changed;

    public void RequestRun(string name) => _requests.Writer.TryWrite(name);
    public ChannelReader<string> Requests => _requests.Reader;

    public void Set(JobRunStatus status)
    {
        Jobs[status.Name] = status;
        Changed?.Invoke();
    }
}

/// <summary>
/// Exécute les tâches de veille à leur rythme (vérification chaque minute) ou à la demande, l'une après
/// l'autre. La date de dernière exécution est conservée en base : un redémarrage ne relance pas tout.
/// </summary>
public sealed class WatchScheduler(
    IServiceScopeFactory scopes,
    IDbContextFactory<NewsDbContext> dbFactory,
    WatchStatus status,
    IOptions<WatchOptions> options,
    ILogger<WatchScheduler> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.Enabled)
        {
            logger.LogInformation("Veille désactivée (Watch:Enabled = false).");
            return;
        }

        await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
        Dictionary<string, JobState> states;
        await using (var db = await dbFactory.CreateDbContextAsync(stoppingToken))
            states = await db.JobStates.AsNoTracking().ToDictionaryAsync(s => s.Name, stoppingToken);

        var requested = new HashSet<string>();
        Task<bool>? request = null;
        while (!stoppingToken.IsCancellationRequested)
        {
            await using (var scope = scopes.CreateAsyncScope())
            {
                foreach (var job in scope.ServiceProvider.GetServices<IWatchJob>())
                {
                    var state = states.GetValueOrDefault(job.Name) ?? new JobState { Name = job.Name };
                    var now = DateTime.UtcNow;
                    if (requested.Remove(job.Name) || job.NextRunUtc(state.LastRunUtc, now) <= now)
                        states[job.Name] = state = await RunAsync(job, state, stoppingToken);
                    Publish(job, state, running: false);
                }
            }

            request ??= status.Requests.WaitToReadAsync(stoppingToken).AsTask();
            var done = await Task.WhenAny(request, Task.Delay(TimeSpan.FromMinutes(1), stoppingToken));
            if (done == request)
            {
                if (!await request) return;
                request = null;
                while (status.Requests.TryRead(out var name)) requested.Add(name);
            }
        }
    }

    private async Task<JobState> RunAsync(IWatchJob job, JobState state, CancellationToken ct)
    {
        Publish(job, state, running: true);
        var next = new JobState { Name = job.Name, LastRunUtc = DateTime.UtcNow };
        try
        {
            next.LastResult = await job.RunAsync(ct);
            logger.LogInformation("Veille « {Job} » : {Result}", job.Title, next.LastResult);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            // Une tâche en échec ne bloque ni les autres ni le service ; elle repassera au prochain créneau.
            next.LastResult = state.LastResult;
            next.LastError = ex.Message;
            logger.LogWarning(ex, "Échec de la tâche de veille « {Job} ».", job.Title);
        }

        await using var db = await dbFactory.CreateDbContextAsync(ct);
        if (await db.JobStates.AnyAsync(s => s.Name == job.Name, ct)) db.JobStates.Update(next);
        else db.JobStates.Add(next);
        await db.SaveChangesAsync(ct);
        return next;
    }

    private void Publish(IWatchJob job, JobState state, bool running) =>
        status.Set(new JobRunStatus(job.Name, job.Title, state.LastRunUtc, job.NextRunUtc(state.LastRunUtc, DateTime.UtcNow),
            running, state.LastResult, state.LastError));
}

/// <summary>Tâche à intervalle fixe ; la première exécution a lieu au démarrage.</summary>
public abstract class IntervalJob(TimeSpan interval) : IWatchJob
{
    public abstract string Name { get; }
    public abstract string Title { get; }

    public DateTime NextRunUtc(DateTime? lastRunUtc, DateTime nowUtc) => lastRunUtc is { } last ? last + interval : nowUtc;

    public abstract Task<string> RunAsync(CancellationToken ct);
}
