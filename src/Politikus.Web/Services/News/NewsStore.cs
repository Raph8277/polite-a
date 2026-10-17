using Microsoft.EntityFrameworkCore;
using Politikus.Web.Models;

namespace Politikus.Web.Services.News;

public interface INewsStore
{
    /// <summary>Ajoute les articles absents (dédoublonnés par URL) et renvoie le nombre d'ajouts.</summary>
    Task<int> AddNewAsync(IEnumerable<NewsItem> items, CancellationToken ct = default);

    /// <summary>Supprime les articles publiés avant la date donnée.</summary>
    Task<int> PruneAsync(DateTime olderThanUtc, CancellationToken ct = default);

    Task<IReadOnlyList<NewsItem>> GetLatestAsync(int take, string? candidateId = null, string? source = null,
        string? search = null, CancellationToken ct = default);

    Task<IReadOnlyList<string>> GetSourcesAsync(CancellationToken ct = default);
}

public sealed class NewsStore(IDbContextFactory<NewsDbContext> factory) : INewsStore
{
    public async Task<int> AddNewAsync(IEnumerable<NewsItem> items, CancellationToken ct = default)
    {
        var batch = items.GroupBy(i => i.Url).Select(g => g.First()).ToList();
        if (batch.Count == 0) return 0;

        await using var db = await factory.CreateDbContextAsync(ct);
        var urls = batch.Select(i => i.Url).ToList();
        var existing = (await db.Items.Where(i => urls.Contains(i.Url)).Select(i => i.Url).ToListAsync(ct)).ToHashSet();
        var fresh = batch.Where(i => !existing.Contains(i.Url)).ToList();
        db.Items.AddRange(fresh);
        await db.SaveChangesAsync(ct);
        return fresh.Count;
    }

    public async Task<int> PruneAsync(DateTime olderThanUtc, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.Items.Where(i => i.PublishedUtc < olderThanUtc).ExecuteDeleteAsync(ct);
    }

    public async Task<IReadOnlyList<NewsItem>> GetLatestAsync(int take, string? candidateId = null, string? source = null,
        string? search = null, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        var q = db.Items.AsNoTracking();
        if (candidateId is not null) q = q.Where(i => i.CandidateIds.Contains(candidateId));
        if (source is not null) q = q.Where(i => i.Source == source);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = $"%{search.Trim()}%";
            q = q.Where(i => EF.Functions.Like(i.Title, s) || (i.Summary != null && EF.Functions.Like(i.Summary, s)));
        }
        return await q.OrderByDescending(i => i.PublishedUtc).Take(take).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<string>> GetSourcesAsync(CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.Items.Select(i => i.Source).Distinct().OrderBy(s => s).ToListAsync(ct);
    }
}
