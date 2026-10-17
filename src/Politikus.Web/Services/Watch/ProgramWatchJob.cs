using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Politikus.Web.Models;
using Politikus.Web.Services.News;

namespace Politikus.Web.Services.Watch;

/// <summary>Texte « utile » d'une page web : un passage par ligne, sans menus, scripts ni mentions courtes.</summary>
public static partial class ProgramText
{
    public const int MinPassageLength = 40;

    public static List<string> Extract(string html)
    {
        var s = NoiseRegex().Replace(html, " ");
        s = BlockRegex().Replace(s, "\n");
        s = TagRegex().Replace(s, " ");
        s = WebUtility.HtmlDecode(s);
        return s.Split('\n')
            .Select(l => SpaceRegex().Replace(l, " ").Trim())
            .Where(l => l.Length >= MinPassageLength)
            .Distinct()
            .ToList();
    }

    public static string Hash(IEnumerable<string> lines) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join('\n', lines))));

    /// <summary>Passages présents dans la nouvelle version et absents de l'ancienne.</summary>
    public static List<string> Added(IEnumerable<string> before, IEnumerable<string> after)
    {
        var old = before.ToHashSet();
        return after.Where(l => !old.Contains(l)).ToList();
    }

    /// <summary>Pour vérifier une citation : espaces et apostrophes normalisés, casse ignorée.</summary>
    public static string Comparable(string text) =>
        SpaceRegex().Replace(text.Replace('’', '\'').Replace('«', '"').Replace('»', '"'), " ").Trim().ToLowerInvariant();

    [GeneratedRegex(@"<(script|style|noscript|svg|template|head|nav|footer)\b.*?</\1\s*>|<!--.*?-->", RegexOptions.Singleline | RegexOptions.IgnoreCase)]
    private static partial Regex NoiseRegex();
    [GeneratedRegex(@"<\s*(br|/p|/div|/li|/h[1-6]|/section|/article|/tr|/td|/blockquote|/ul|/ol)\b[^>]*>", RegexOptions.IgnoreCase)]
    private static partial Regex BlockRegex();
    [GeneratedRegex("<[^>]+>")] private static partial Regex TagRegex();
    [GeneratedRegex(@"\s+")] private static partial Regex SpaceRegex();
}

/// <summary>Propositions suggérées par l'IA dans des passages ajoutés, chacune justifiée par une citation exacte.</summary>
public static class ProposalSuggester
{
    public const string SystemPrompt = """
        Tu extrais des propositions de programme présidentiel à partir de passages NOUVEAUX de la page officielle d'un candidat.
        Ne retiens que des engagements concrets (mesures) explicitement écrits dans ces passages ; aucune si les passages n'en contiennent pas.
        Pour chacune, donne :
        - "theme" : l'enjeu correspondant, recopié exactement depuis la liste fournie ;
        - "topic" : un sous-thème court (facultatif) ;
        - "title" : un titre court et neutre, fidèle au texte (100 caractères au plus) ;
        - "description" : une phrase de contexte ;
        - "quote" : une citation EXACTE, copiée mot pour mot, de 20 à 200 caractères, du passage qui contient la mesure.
        8 propositions au plus. Réponds uniquement avec un objet JSON de la forme {"proposals":[{"theme":"…","topic":"…","title":"…","description":"…","quote":"…"}]}.
        """;

    public static string BuildPrompt(string candidateName, IEnumerable<string> themes, IEnumerable<string> added)
    {
        var sb = new StringBuilder($"Candidat : {candidateName}\nEnjeux possibles : {string.Join(" ; ", themes)}\n\nPassages ajoutés :\n");
        var total = 0;
        foreach (var passage in added)
        {
            if ((total += passage.Length) > 8000) break;
            sb.Append("- ").Append(passage).Append('\n');
        }
        return sb.ToString();
    }

    public sealed record Suggestion(string Theme, string? Topic, string Title, string? Description, string Quote);
    private sealed record ResponseDto(List<Suggestion?>? Proposals);

    /// <summary>Ne garde que les suggestions dont l'enjeu existe et dont la citation figure bien dans les passages ajoutés.</summary>
    public static List<Suggestion> Parse(string text, IReadOnlyCollection<string> themes, IEnumerable<string> added)
    {
        var source = ProgramText.Comparable(string.Join("\n", added));
        return (ClaudeClient.ParseJson<ResponseDto>(text)?.Proposals ?? [])
            .OfType<Suggestion>()
            .Select(s => s with { Theme = themes.FirstOrDefault(t => string.Equals(t, s.Theme?.Trim(), StringComparison.OrdinalIgnoreCase)) ?? "" })
            .Where(s => s.Theme.Length > 0 && !string.IsNullOrWhiteSpace(s.Title) && s.Title.Length <= 150
                        && s.Quote?.Trim().Length >= 20 && source.Contains(ProgramText.Comparable(s.Quote)))
            .Take(8)
            .ToList();
    }
}

/// <summary>
/// Idée 3 : relit chaque jour la page programme officielle de chaque candidat et signale les passages ajoutés.
/// Avec une clé d'API Claude, propose aussi les mesures qu'ils contiennent, à valider une par une.
/// </summary>
public sealed class ProgramWatchJob(
    IHttpClientFactory http,
    IDbContextFactory<NewsDbContext> dbFactory,
    ICandidateRepository repo,
    IIssueCatalog issues,
    IReviewStore reviews,
    ClaudeClient claude,
    IOptions<WatchOptions> options,
    ILogger<ProgramWatchJob> logger) : IntervalJob(TimeSpan.FromHours(Math.Max(1, options.Value.ProgramsIntervalHours)))
{
    private const int MaxBytes = 5 * 1024 * 1024;

    public override string Name => "programs";
    public override string Title => "Pages programmes officielles";

    public override async Task<string> RunAsync(CancellationToken ct)
    {
        var candidates = (await repo.GetAllAsync()).Where(c => c.ProgramUrl is not null).ToList();
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var snapshots = await db.ProgramSnapshots.ToDictionaryAsync(s => s.CandidateId, ct);
        int changed = 0, suggested = 0, failed = 0;

        foreach (var c in candidates)
        {
            if (!snapshots.TryGetValue(c.Id, out var snap) || snap.Url != c.ProgramUrl)
            {
                if (snap is not null) db.ProgramSnapshots.Remove(snap);
                snap = new ProgramSnapshot { CandidateId = c.Id, Url = c.ProgramUrl! };
                db.ProgramSnapshots.Add(snap);
                snapshots[c.Id] = snap;
            }
            try
            {
                var page = await FetchAsync(snap, ct);
                snap.CheckedUtc = DateTime.UtcNow;
                snap.LastError = null;
                if (page is null) continue; // inchangée (304)

                var (lines, hash, isPdf) = page.Value;
                if (snap.Hash is not null && snap.Hash != hash)
                {
                    List<string> added = isPdf ? [] : ProgramText.Added((snap.Text ?? "").Split('\n'), lines);
                    if (isPdf || added.Sum(a => a.Length) >= options.Value.ProgramMinChangedChars)
                    {
                        changed++;
                        suggested += await ReportAsync(c, snap.Url, hash, added, isPdf, ct);
                    }
                    snap.ChangedUtc = DateTime.UtcNow;
                }
                snap.Hash = hash;
                snap.Text = string.Join('\n', lines);
            }
            catch (Exception ex) when (!ct.IsCancellationRequested)
            {
                failed++;
                snap.LastError = ex.Message;
                logger.LogWarning(ex, "Page programme de {Candidate} illisible.", c.Name);
            }
        }
        await db.SaveChangesAsync(ct);

        return $"{candidates.Count} pages relues : {changed} modifiée(s), {suggested} proposition(s) suggérée(s)" +
               (failed > 0 ? $", {failed} en erreur." : ".") +
               (claude.IsConfigured ? "" : " Suggestions IA désactivées (clé absente).");
    }

    private async Task<int> ReportAsync(Candidate c, string url, string hash, List<string> added, bool isPdf, CancellationToken ct)
    {
        await reviews.UpsertAsync(new ReviewItem
        {
            Kind = ReviewKind.Program,
            Key = $"program:{c.Id}:{hash[..12]}",
            Title = $"Programme de {c.Name} modifié",
            Detail = isPdf ? "Le document PDF a changé : relire le programme."
                : string.Join("\n", added.Take(6).Select(a => "+ " + (a.Length > 300 ? a[..300] + "…" : a)))
                  + (added.Count > 6 ? $"\n(+ {added.Count - 6} autres passages)" : ""),
            SourceUrl = url,
            CandidateId = c.Id,
            Score = Math.Max(1, added.Count)
        }, ct);

        if (!claude.IsConfigured || added.Count == 0) return 0;
        var themes = issues.Survey.Issues.Select(i => i.Name).ToList();
        string answer;
        try
        {
            answer = await claude.CompleteAsync(ProposalSuggester.SystemPrompt, ProposalSuggester.BuildPrompt(c.Name, themes, added), 2000, ct);
        }
        catch (HttpRequestException ex)
        {
            logger.LogWarning(ex, "Suggestions IA indisponibles pour {Candidate}.", c.Name);
            return 0;
        }

        var count = 0;
        foreach (var s in ProposalSuggester.Parse(answer, themes, added))
        {
            var proposal = new Proposal
            {
                CandidateId = c.Id, Theme = s.Theme, Topic = string.IsNullOrWhiteSpace(s.Topic) ? null : s.Topic.Trim(),
                Title = s.Title.Trim(), Description = s.Description?.Trim(), SourceUrl = url
            };
            if (await reviews.UpsertAsync(new ReviewItem
            {
                Kind = ReviewKind.Proposal,
                Key = $"proposal:{c.Id}:{TextKey.ShortHash(TextKey.Normalize(proposal.Title))}",
                Title = proposal.Title,
                Detail = $"{c.Name} · {proposal.Theme}{(proposal.Topic is null ? "" : " · " + proposal.Topic)}\n" +
                         $"{proposal.Description}\nCitation : « {s.Quote.Trim()} »",
                SourceUrl = url,
                CandidateId = c.Id,
                PayloadJson = JsonSerializer.Serialize(proposal, ReviewStore.Json),
                Score = 1
            }, ct)) count++;
        }
        return count;
    }

    /// <summary>Télécharge la page (requête conditionnelle) ; null si elle n'a pas changé.</summary>
    private async Task<(List<string> Lines, string Hash, bool IsPdf)?> FetchAsync(ProgramSnapshot snap, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, snap.Url);
        if (snap.ETag is not null) request.Headers.TryAddWithoutValidation("If-None-Match", snap.ETag);
        if (snap.LastModifiedUtc is { } lm) request.Headers.IfModifiedSince = new DateTimeOffset(lm, TimeSpan.Zero);

        using var response = await http.CreateClient("watch").SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        if (response.StatusCode == HttpStatusCode.NotModified) return null;
        response.EnsureSuccessStatusCode();
        snap.ETag = response.Headers.ETag?.ToString();
        snap.LastModifiedUtc = response.Content.Headers.LastModified?.UtcDateTime;

        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int read;
        while ((read = await stream.ReadAsync(chunk, ct)) > 0 && buffer.Length < MaxBytes)
            buffer.Write(chunk, 0, read);
        var bytes = buffer.ToArray();

        if (response.Content.Headers.ContentType?.MediaType?.Contains("pdf") == true)
            return ([], Convert.ToHexStringLower(SHA256.HashData(bytes)), true);

        var charset = response.Content.Headers.ContentType?.CharSet?.Trim('"');
        Encoding encoding;
        try { encoding = charset is null ? Encoding.UTF8 : Encoding.GetEncoding(charset); }
        catch (ArgumentException) { encoding = Encoding.UTF8; }
        var lines = ProgramText.Extract(encoding.GetString(bytes));
        return (lines, ProgramText.Hash(lines), false);
    }
}
