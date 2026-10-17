using Microsoft.Extensions.Options;

namespace Politikus.Web.Services.News;

/// <summary>
/// Planifie la mise à jour du fil d'actualité : un passage au démarrage, puis toutes les
/// <see cref="NewsOptions.IntervalMinutes"/> minutes, ou immédiatement sur demande (bouton « Actualiser »).
/// </summary>
public sealed class NewsBackgroundService(
    IServiceScopeFactory scopes,
    NewsStatus status,
    IOptions<NewsOptions> options,
    ILogger<NewsBackgroundService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.Enabled)
        {
            logger.LogInformation("Mise à jour des actualités désactivée (News:Enabled = false).");
            return;
        }

        // Laisse l'application finir de démarrer avant le premier passage.
        await Task.Delay(TimeSpan.FromSeconds(3), stoppingToken);

        var interval = options.Value.Interval;
        using var timer = new PeriodicTimer(interval);
        Task<bool>? tick = null;
        Task<bool>? request = null;

        while (!stoppingToken.IsCancellationRequested)
        {
            await RunAsync(stoppingToken);
            status.NextRunUtc = DateTime.UtcNow + interval;

            // On attend le prochain créneau ou une demande manuelle ; la tâche non terminée est conservée
            // pour le tour suivant (PeriodicTimer n'accepte qu'une attente à la fois).
            tick ??= timer.WaitForNextTickAsync(stoppingToken).AsTask();
            request ??= status.Requests.WaitToReadAsync(stoppingToken).AsTask();
            var done = await Task.WhenAny(tick, request);
            if (!await done) return; // minuteur arrêté ou canal fermé

            if (done == tick) tick = null;
            else
            {
                request = null;
                status.Requests.TryRead(out _);
            }
        }
    }

    private async Task RunAsync(CancellationToken ct)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<NewsUpdater>().RunOnceAsync(ct);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            // Une erreur ne doit jamais arrêter le service : on réessaiera au prochain créneau.
            logger.LogError(ex, "Échec de la mise à jour des actualités.");
        }
    }
}
