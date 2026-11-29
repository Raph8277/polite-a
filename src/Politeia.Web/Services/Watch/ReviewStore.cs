using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Politeia.Web.Models;
using Politeia.Web.Services.News;

namespace Politeia.Web.Services.Watch;

public interface IReviewStore
{
    /// <summary>Déclenché quand la file change (ajout, mise à jour, décision).</summary>
    event Action? Changed;

    /// <summary>
    /// Ajoute une détection, ou met à jour la détection en attente de même clé.
    /// Sans effet sur une détection déjà publiée ou écartée. Renvoie true si l'élément est nouveau.
    /// </summary>
    Task<bool> UpsertAsync(ReviewItem item, CancellationToken ct = default);

    /// <summary>Ajoute des indices à une personnalité repérée (fusionnés par URL, les plus récents gardés).</summary>
    Task<bool> AddCandidateSignalAsync(string name, IEnumerable<Evidence> evidence, CancellationToken ct = default);

    /// <summary>
    /// Enregistre une détection publiée d'office (statut « publié »). Sans effet si la clé est déjà connue,
    /// notamment si un humain l'a écartée : un retrait n'est jamais annulé par la tâche. Renvoie true si ajoutée.
    /// </summary>
    Task<bool> AddAcceptedAsync(ReviewItem item, CancellationToken ct = default);

    Task<bool> ExistsAsync(string key, CancellationToken ct = default);
    Task<IReadOnlyList<ReviewItem>> GetAsync(ReviewStatus status, int take = 200, CancellationToken ct = default);
    Task<int> CountPendingAsync(CancellationToken ct = default);
    Task<ReviewItem?> DecideAsync(int id, ReviewStatus status, CancellationToken ct = default);
}

public sealed class ReviewStore(IDbContextFactory<NewsDbContext> factory) : IReviewStore
{
    public const int MaxEvidence = 8;
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public event Action? Changed;

    public async Task<bool> UpsertAsync(ReviewItem item, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        var existing = await db.ReviewItems.FirstOrDefaultAsync(r => r.Key == item.Key, ct);
        var now = DateTime.UtcNow;
        if (existing is null)
        {
            item.Status = ReviewStatus.Pending;
            item.DetectedUtc = item.UpdatedUtc = now;
            db.ReviewItems.Add(item);
        }
        else if (existing.Status == ReviewStatus.Pending)
        {
            existing.Title = item.Title;
            existing.Detail = item.Detail;
            existing.SourceUrl = item.SourceUrl;
            existing.CandidateId = item.CandidateId;
            existing.PayloadJson = item.PayloadJson;
            existing.Score = item.Score;
            existing.UpdatedUtc = now;
        }
        else return false;

        await db.SaveChangesAsync(ct);
        Changed?.Invoke();
        return existing is null;
    }

    public async Task<bool> AddAcceptedAsync(ReviewItem item, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        if (await db.ReviewItems.AnyAsync(r => r.Key == item.Key, ct)) return false;
        var now = DateTime.UtcNow;
        item.Status = ReviewStatus.Accepted;
        item.DetectedUtc = item.UpdatedUtc = now;
        item.DecidedUtc = now;
        db.ReviewItems.Add(item);
        await db.SaveChangesAsync(ct);
        Changed?.Invoke();
        return true;
    }

    public static string CandidateKey(string name) => "candidate:" + TextKey.Normalize(name);

    public async Task<bool> AddCandidateSignalAsync(string name, IEnumerable<Evidence> evidence, CancellationToken ct = default)
    {
        var key = CandidateKey(name);
        List<Evidence> previous = [];
        await using (var db = await factory.CreateDbContextAsync(ct))
        {
            var existing = await db.ReviewItems.AsNoTracking().FirstOrDefaultAsync(r => r.Key == key, ct);
            if (existing is { Status: not ReviewStatus.Pending }) return false;
            if (existing?.PayloadJson is { } json)
                previous = JsonSerializer.Deserialize<List<Evidence>>(json, Json) ?? [];
        }

        var merged = previous.Concat(evidence)
            .GroupBy(e => e.Url).Select(g => g.OrderByDescending(e => e.DateUtc).First())
            .OrderByDescending(e => e.DateUtc).ToList();
        var sources = merged.Select(e => e.Source).Distinct().ToList();
        return await UpsertAsync(new ReviewItem
        {
            Kind = ReviewKind.Candidate,
            Key = key,
            Title = name,
            Detail = $"{merged.Count} indice(s) : {string.Join(", ", sources)}.",
            PayloadJson = JsonSerializer.Serialize(merged.Take(MaxEvidence), Json),
            Score = merged.Count
        }, ct);
    }

    public async Task<bool> ExistsAsync(string key, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.ReviewItems.AnyAsync(r => r.Key == key, ct);
    }

    public async Task<IReadOnlyList<ReviewItem>> GetAsync(ReviewStatus status, int take = 200, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        var q = db.ReviewItems.AsNoTracking().Where(r => r.Status == status);
        q = status == ReviewStatus.Pending
            ? q.OrderByDescending(r => r.Score).ThenByDescending(r => r.UpdatedUtc)
            : q.OrderByDescending(r => r.DecidedUtc);
        return await q.Take(take).ToListAsync(ct);
    }

    public async Task<int> CountPendingAsync(CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.ReviewItems.CountAsync(r => r.Status == ReviewStatus.Pending, ct);
    }

    public async Task<ReviewItem?> DecideAsync(int id, ReviewStatus status, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        var item = await db.ReviewItems.FirstOrDefaultAsync(r => r.Id == id, ct);
        if (item is null) return null;
        item.Status = status;
        item.DecidedUtc = status == ReviewStatus.Pending ? null : DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        Changed?.Invoke();
        return item;
    }
}
