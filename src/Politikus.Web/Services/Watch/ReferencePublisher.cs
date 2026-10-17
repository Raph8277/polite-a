using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Politikus.Web.Models;
using Politikus.Web.Services.News;

namespace Politikus.Web.Services.Watch;

/// <summary>
/// Publie dans la base de référence les détections validées (sondages, propositions). Cette base étant
/// reconstruite depuis Data/*.json à chaque démarrage, les validations y sont réappliquées ensuite,
/// sauf si elles figurent désormais dans les JSON.
/// </summary>
public sealed class ReferencePublisher(IDbContextFactory<PolitikusDbContext> factory)
{
    /// <summary>Publie un élément validé ; renvoie le nombre d'enregistrements ajoutés.</summary>
    public async Task<int> PublishAsync(ReviewItem item, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await ApplyAsync(db, [item], ct);
    }

    public static async Task<int> ApplyAcceptedAsync(PolitikusDbContext db, IDbContextFactory<NewsDbContext> news, CancellationToken ct = default)
    {
        await using var newsDb = await news.CreateDbContextAsync(ct);
        var accepted = await newsDb.ReviewItems.AsNoTracking()
            .Where(r => r.Status == ReviewStatus.Accepted && r.PayloadJson != null)
            .OrderBy(r => r.DecidedUtc).ToListAsync(ct);
        return await ApplyAsync(db, accepted.Where(r => r.IsPublishable), ct);
    }

    private static async Task<int> ApplyAsync(PolitikusDbContext db, IEnumerable<ReviewItem> items, CancellationToken ct)
    {
        var candidates = await db.Candidates.Select(c => c.Id).ToHashSetAsync(ct);
        var polls = await db.Polls.AsNoTracking().Include(p => p.Results).ToListAsync(ct);
        var runoffs = await db.RunoffPolls.AsNoTracking().ToListAsync(ct);
        var added = 0;

        foreach (var item in items)
        {
            switch (item.Kind)
            {
                case ReviewKind.Poll:
                    foreach (var poll in JsonSerializer.Deserialize<List<Poll>>(item.PayloadJson!, ReviewStore.Json) ?? [])
                    {
                        poll.Results.RemoveAll(r => !candidates.Contains(r.CandidateId));
                        if (poll.Results.Count == 0 || PollMatcher.IsKnown(poll, polls)) continue;
                        db.Polls.Add(poll);
                        polls.Add(poll);
                        added++;
                    }
                    break;

                case ReviewKind.Runoff:
                    var runoff = JsonSerializer.Deserialize<RunoffPoll>(item.PayloadJson!, ReviewStore.Json);
                    if (runoff is null || !candidates.Contains(runoff.CandidateA) || !candidates.Contains(runoff.CandidateB)
                        || PollMatcher.IsKnown(runoff, runoffs)) break;
                    db.RunoffPolls.Add(runoff);
                    runoffs.Add(runoff);
                    added++;
                    break;

                case ReviewKind.Proposal:
                    var proposal = JsonSerializer.Deserialize<Proposal>(item.PayloadJson!, ReviewStore.Json);
                    if (proposal is null || !candidates.Contains(proposal.CandidateId)) break;
                    var title = TextKey.Normalize(proposal.Title);
                    var titles = await db.Proposals.Where(p => p.CandidateId == proposal.CandidateId).Select(p => p.Title).ToListAsync(ct);
                    if (titles.Any(t => TextKey.Normalize(t) == title)) break;
                    db.Proposals.Add(proposal);
                    added++;
                    break;
            }
        }
        await db.SaveChangesAsync(ct);
        return added;
    }
}
