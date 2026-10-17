using Microsoft.Extensions.Options;
using Politikus.Web.Models;

namespace Politikus.Web.Services.News;

/// <summary>
/// Un passage de mise à jour : lit chaque flux, garde les articles de campagne, les rattache aux candidats,
/// les enregistre sans doublon et purge les plus anciens. Indépendant de la planification, donc réutilisable
/// tel quel dans un processus séparé (Worker Service, tâche planifiée…).
/// </summary>
public sealed class NewsUpdater(
    FeedReader reader,
    INewsStore store,
    ICandidateRepository candidates,
    NewsStatus status,
    IOptions<NewsOptions> options,
    ILogger<NewsUpdater> logger)
{
    public async Task<int> RunOnceAsync(CancellationToken ct)
    {
        var o = options.Value;
        var tagger = new NewsTagger(await candidates.GetAllAsync(), o.AmbiguousLastNames, o.Keywords);
        var total = 0;
        status.MarkStarted();
        try
        {
            // Les flux sont lus en parallèle ; un flux en erreur n'empêche pas les autres.
            var results = await Task.WhenAll(o.Feeds.Select(f => FetchFeedAsync(f, tagger, o.MaxItemsPerFeed, ct)));
            total = results.Sum();
            var pruned = await store.PruneAsync(DateTime.UtcNow.AddDays(-o.RetentionDays), ct);
            logger.LogInformation("Actualités : {New} nouvel(s) article(s), {Pruned} purgé(s).", total, pruned);
        }
        finally
        {
            status.MarkCompleted(total);
        }
        return total;
    }

    private async Task<int> FetchFeedAsync(FeedSource feed, NewsTagger tagger, int max, CancellationToken ct)
    {
        try
        {
            var result = await reader.FetchAsync(feed.Url, max, ct);
            var now = DateTime.UtcNow;
            var items = new List<NewsItem>();
            foreach (var e in result.Entries)
            {
                var text = $"{e.Title} {e.Summary}";
                var ids = tagger.CandidatesIn(text);
                if (!tagger.IsRelevant(text, ids)) continue;
                items.Add(new NewsItem
                {
                    Url = e.Url, Title = e.Title, Summary = e.Summary, Source = feed.Name,
                    // Une date dans le futur (fuseau mal déclaré) est ramenée à l'heure de collecte.
                    PublishedUtc = e.PublishedUtc > now ? now : e.PublishedUtc,
                    FetchedUtc = now, CandidateIds = ids
                });
            }
            var added = await store.AddNewAsync(items, ct);
            status.Feeds[feed.Name] = new FeedRunStatus(feed.Name, now, null, added, result.NotModified);
            return added;
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Flux « {Feed} » indisponible.", feed.Name);
            var previous = status.Feeds.GetValueOrDefault(feed.Name);
            status.Feeds[feed.Name] = new FeedRunStatus(feed.Name, previous?.LastSuccessUtc, ex.Message, 0, false);
            return 0;
        }
    }
}
