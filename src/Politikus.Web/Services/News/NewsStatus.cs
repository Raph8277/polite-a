using System.Collections.Concurrent;
using System.Threading.Channels;

namespace Politikus.Web.Services.News;

public sealed record FeedRunStatus(string Name, DateTime? LastSuccessUtc, string? LastError, int LastNewCount, bool NotModified);

/// <summary>
/// État partagé de la mise à jour (affiché dans l'interface) et canal pour la déclencher à la demande.
/// Notifie les pages connectées quand de nouveaux articles arrivent.
/// </summary>
public sealed class NewsStatus
{
    private readonly Channel<bool> _trigger = Channel.CreateBounded<bool>(new BoundedChannelOptions(1) { FullMode = BoundedChannelFullMode.DropWrite });

    public DateTime? LastRunUtc { get; private set; }
    public DateTime? NextRunUtc { get; set; }
    public bool IsRunning { get; private set; }
    public int LastNewCount { get; private set; }
    public ConcurrentDictionary<string, FeedRunStatus> Feeds { get; } = new();

    /// <summary>Déclenché à la fin de chaque passage, avec le nombre de nouveaux articles.</summary>
    public event Action<int>? Updated;

    /// <summary>Demande une mise à jour immédiate (sans effet si une demande est déjà en attente).</summary>
    public void RequestRefresh() => _trigger.Writer.TryWrite(true);

    public ChannelReader<bool> Requests => _trigger.Reader;

    public void MarkStarted()
    {
        IsRunning = true;
        Updated?.Invoke(0); // permet aux pages d'afficher « mise à jour en cours »
    }

    public void MarkCompleted(int newCount)
    {
        IsRunning = false;
        LastRunUtc = DateTime.UtcNow;
        LastNewCount = newCount;
        Updated?.Invoke(newCount);
    }
}
