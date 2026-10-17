using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Politikus.Web.Components.Shared;
using Politikus.Web.Models;
using Politikus.Web.Services.News;

namespace Politikus.Web.Services.Watch;

/// <summary>
/// « Le point du jour » : résumé des dernières 24 h du fil, rédigé par Claude uniquement à partir des titres
/// et chapôs collectés. Chaque point doit citer ses articles ; un point sans source valide est écarté.
/// </summary>
public sealed class DailyBriefService(IDbContextFactory<NewsDbContext> factory, INewsStore news, ClaudeClient claude)
{
    public const int MinArticles = 3;
    public const int MaxArticles = 80;

    public const string SystemPrompt = """
        Tu rédiges « Le point du jour » de Politikus, un site neutre d'information sur l'élection présidentielle française de 2027.
        À partir UNIQUEMENT des articles numérotés fournis (titre et chapô), résume les faits de campagne marquants.

        Règles :
        - 3 à 6 points, en français, d'une ou deux phrases chacun (300 caractères au plus).
        - Uniquement des faits rapportés par les articles : aucune information extérieure, aucune opinion, aucun pronostic, aucun adjectif évaluatif.
        - Attribue propos et chiffres à leur auteur (« selon un sondage Ifop », « a déclaré »…).
        - Traite les candidats de façon équilibrée et regroupe les articles qui relatent le même fait.
        - Chaque point cite les numéros des articles qui le justifient.

        Réponds uniquement avec un objet JSON de la forme {"points":[{"text":"…","sources":[1,4]}]}.
        """;

    public static IReadOnlyList<BriefPoint> Points(DailyBrief brief) =>
        JsonSerializer.Deserialize<List<BriefPoint>>(brief.PointsJson, ReviewStore.Json) ?? [];

    public async Task<DailyBrief?> GetLatestAsync(CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.DailyBriefs.AsNoTracking().OrderByDescending(b => b.Day).FirstOrDefaultAsync(ct);
    }

    public static string BuildPrompt(IReadOnlyList<NewsItem> items)
    {
        var sb = new StringBuilder("Articles des dernières 24 heures :\n\n");
        for (var i = 0; i < items.Count; i++)
        {
            var it = items[i];
            sb.Append($"[{i + 1}] {it.Source}, {ParisTime.ToParis(it.PublishedUtc):dd/MM HH:mm} — {it.Title}");
            if (it.Summary is not null) sb.Append($". {it.Summary}");
            sb.Append('\n');
        }
        return sb.ToString();
    }

    private sealed record PointDto(string? Text, List<int>? Sources);
    private sealed record ResponseDto(List<PointDto>? Points);

    /// <summary>Garde les points dont le texte est non vide et qui citent au moins un article existant.</summary>
    public static List<BriefPoint> ParseResponse(string text, IReadOnlyList<NewsItem> items)
    {
        var dto = ClaudeClient.ParseJson<ResponseDto>(text);
        return (dto?.Points ?? [])
            .Select(p => (Text: p.Text?.Trim(), Sources: (p.Sources ?? []).Where(n => n >= 1 && n <= items.Count).Distinct().ToList()))
            .Where(p => !string.IsNullOrEmpty(p.Text) && p.Sources.Count > 0)
            .Select(p => new BriefPoint(p.Text!.Length > 400 ? p.Text[..400] + "…" : p.Text,
                p.Sources.Select(n => items[n - 1]).Select(i => new BriefSource(i.Title, i.Url, i.Source)).ToList()))
            .Take(8)
            .ToList();
    }

    /// <summary>Rédige le point du jour ; sans effet s'il existe déjà pour ce jour (sauf <paramref name="force"/>).</summary>
    public async Task<string> GenerateAsync(DateOnly day, bool force, CancellationToken ct)
    {
        if (!claude.IsConfigured) return "Désactivé : clé d'API Claude absente (Anthropic:ApiKey).";

        await using var db = await factory.CreateDbContextAsync(ct);
        var existing = await db.DailyBriefs.FirstOrDefaultAsync(b => b.Day == day, ct);
        if (existing is not null && !force) return $"Point du {day:dd/MM} déjà rédigé.";

        var since = DateTime.UtcNow.AddHours(-24);
        var items = (await news.GetLatestAsync(MaxArticles, ct: ct)).Where(i => i.PublishedUtc >= since).ToList();
        if (items.Count < MinArticles) return $"Pas assez d'articles sur 24 h ({items.Count}).";

        var answer = await claude.CompleteAsync(SystemPrompt, BuildPrompt(items), 1500, ct);
        var points = ParseResponse(answer, items);
        if (points.Count == 0) throw new InvalidOperationException("Réponse de l'IA inexploitable (aucun point sourcé).");

        var brief = existing ?? new DailyBrief { Day = day, PointsJson = "", Model = "" };
        brief.PointsJson = JsonSerializer.Serialize(points, ReviewStore.Json);
        brief.ArticleCount = items.Count;
        brief.Model = claude.Model;
        brief.CreatedUtc = DateTime.UtcNow;
        if (existing is null) db.DailyBriefs.Add(brief);
        await db.SaveChangesAsync(ct);
        return $"Point du {day:dd/MM} rédigé : {points.Count} points, {items.Count} articles.";
    }
}

/// <summary>Rédige le point du jour une fois par jour, à <see cref="WatchOptions.BriefHour"/> (heure de Paris).</summary>
public sealed class BriefJob(DailyBriefService briefs, IOptions<WatchOptions> options) : IWatchJob
{
    public string Name => "brief";
    public string Title => "Le point du jour (IA)";

    public DateTime NextRunUtc(DateTime? lastRunUtc, DateTime nowUtc)
    {
        var today = ParisTime.ToParis(nowUtc).Date;
        var slot = UtcAt(today);
        return lastRunUtc is null || lastRunUtc < slot ? slot : UtcAt(today.AddDays(1));
    }

    private DateTime UtcAt(DateTime parisDay) =>
        TimeZoneInfo.ConvertTimeToUtc(parisDay.AddHours(Math.Clamp(options.Value.BriefHour, 0, 23)), ParisTime.Zone);

    public Task<string> RunAsync(CancellationToken ct) =>
        briefs.GenerateAsync(DateOnly.FromDateTime(ParisTime.Now), force: false, ct);
}
