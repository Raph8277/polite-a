using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Politeia.Web.Models;
using Politeia.Web.Services.News;

namespace Politeia.Web.Services.Watch;

/// <summary>Une page officielle lue pour un candidat : son adresse et ses passages de texte.</summary>
public sealed record ProgramPage(string Url, IReadOnlyList<string> Lines);

/// <summary>
/// Choisit, parmi les liens d'une page programme, les sous-pages du même site susceptibles de détailler
/// le programme (chapitres, priorités, propositions…), en écartant les pages de service.
/// </summary>
public static partial class ProgramLinks
{
    private static readonly string[] Wanted =
    [
        "programme", "projet", "priorit", "proposition", "mesure", "engagement", "idee", "idée", "plan", "chapitre",
        "theme", "thème", "ambition", "solution", "axe", "contrat", "pacte", "agir", "france"
    ];

    private static readonly string[] Unwanted =
    [
        "mention", "legal", "légal", "contact", "don", "adhe", "adhé", "cookie", "login", "connexion", "compte", "presse",
        "agenda", "boutique", "rgpd", "confidential", "newsletter", "recrut", "benevol", "bénévol", "evenement", "événement",
        "actualit", "article", "blog", "video", "vidéo", "photo", "media", "média", "tag", "categor", "auteur", "author",
        "wp-", "feed", "search", "recherche", "share", "partag"
    ];

    private static readonly string[] SkippedExtensions = [".pdf", ".jpg", ".jpeg", ".png", ".gif", ".svg", ".webp", ".zip", ".mp4", ".css", ".js", ".xml", ".docx"];

    public static List<string> Select(string html, Uri pageUri, int max)
    {
        var rootDir = pageUri.AbsolutePath.EndsWith('/') ? pageUri.AbsolutePath : pageUri.AbsolutePath[..(pageUri.AbsolutePath.LastIndexOf('/') + 1)];
        var found = new List<(string Url, int Score)>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { Normalize(pageUri) };
        foreach (Match m in HrefRegex().Matches(html))
        {
            var raw = WebUtility.HtmlDecode(m.Groups[1].Value).Trim();
            if (raw.StartsWith('#') || raw.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase)
                || raw.StartsWith("tel:", StringComparison.OrdinalIgnoreCase) || raw.StartsWith("javascript:", StringComparison.OrdinalIgnoreCase))
                continue;
            if (!Uri.TryCreate(pageUri, raw, out var uri) || uri.Scheme is not ("http" or "https")) continue;
            if (!string.Equals(Host(uri), Host(pageUri), StringComparison.OrdinalIgnoreCase)) continue;

            var path = Uri.UnescapeDataString(uri.AbsolutePath).ToLowerInvariant();
            if (path is "/" or "" || SkippedExtensions.Any(path.EndsWith)) continue;
            if (Unwanted.Any(u => Segments(path).Any(s => s.StartsWith(u)))) continue;

            var key = Normalize(uri);
            if (!seen.Add(key)) continue;

            // Sous-page du programme (même dossier) : priorité ; sinon, seulement si l'adresse évoque le programme.
            var underRoot = rootDir.Length > 1 && uri.AbsolutePath.StartsWith(rootDir, StringComparison.OrdinalIgnoreCase);
            var keywords = Wanted.Count(w => path.Contains(w));
            if (!underRoot && keywords == 0) continue;
            found.Add((key, (underRoot ? 10 : 0) + keywords));
        }
        return found.OrderByDescending(f => f.Score).ThenBy(f => f.Url.Length).Take(max).Select(f => f.Url).ToList();
    }

    private static string Host(Uri u) => u.Host.StartsWith("www.", StringComparison.OrdinalIgnoreCase) ? u.Host[4..] : u.Host;
    private static IEnumerable<string> Segments(string path) => path.Split('/', '-', '_', '.').Where(s => s.Length > 0);
    private static string Normalize(Uri u) => $"{u.Scheme}://{u.Host}{u.AbsolutePath.TrimEnd('/')}{u.Query}";

    [GeneratedRegex("""<a\b[^>]*?\bhref\s*=\s*["']([^"']+)["']""", RegexOptions.IgnoreCase)]
    private static partial Regex HrefRegex();
}

/// <summary>Demande à l'IA des mesures pour les seuls enjeux encore vides d'un candidat, et vérifie chaque citation.</summary>
public static class IssueFiller
{
    public const int MaxPerIssue = 2;
    public const int MaxPerCandidate = 20;
    private const int MaxCharsPerPage = 7000;
    private const int MaxCharsTotal = 36000;

    public const string SystemPrompt = """
        Tu aides un site d'information neutre sur l'élection présidentielle française de 2027.
        On te donne des pages OFFICIELLES (site du candidat ou de son parti), numérotées, et une liste d'enjeux pour lesquels
        aucune proposition de ce candidat n'est encore recensée.
        Pour chaque enjeu de la liste, relève au plus 2 engagements concrets (mesures) explicitement écrits dans ces pages.
        N'invente rien, ne déduis rien : si les pages ne contiennent pas de mesure pour un enjeu, ne renvoie rien pour lui.
        Pour chaque mesure, donne :
        - "theme" : l'enjeu, recopié exactement depuis la liste fournie ;
        - "topic" : un sous-thème court (facultatif) ;
        - "title" : un titre court et neutre, fidèle au texte, sans jugement (100 caractères au plus) ;
        - "description" : une phrase de contexte fidèle au texte ;
        - "quote" : une citation EXACTE, copiée mot pour mot, de 20 à 200 caractères, contenant la mesure ;
        - "page" : le numéro de la page où figure la citation.
        Réponds uniquement avec un objet JSON de la forme
        {"proposals":[{"theme":"…","topic":"…","title":"…","description":"…","quote":"…","page":1}]}.
        """;

    public static string BuildPrompt(string candidateName, IEnumerable<string> missingThemes, IReadOnlyList<ProgramPage> pages)
    {
        var sb = new StringBuilder($"Candidat : {candidateName}\nEnjeux sans proposition : {string.Join(" ; ", missingThemes)}\n");
        var total = 0;
        for (var i = 0; i < pages.Count && total < MaxCharsTotal; i++)
        {
            sb.Append($"\n=== Page {i + 1} : {pages[i].Url}\n");
            var pageChars = 0;
            foreach (var line in pages[i].Lines)
            {
                if (pageChars > MaxCharsPerPage || total > MaxCharsTotal) break;
                sb.Append(line).Append('\n');
                pageChars += line.Length;
                total += line.Length;
            }
        }
        return sb.ToString();
    }

    public sealed record Found(string Theme, string? Topic, string Title, string? Description, string Quote, int Page);
    private sealed record ResponseDto(List<Found?>? Proposals);

    /// <summary>
    /// Ne garde que les mesures d'un enjeu demandé, dont la citation figure mot pour mot sur la page indiquée
    /// (ou, à défaut, sur une autre des pages lues, qui devient alors la source).
    /// </summary>
    public static List<(Found Proposal, string SourceUrl)> Parse(string text, IReadOnlyCollection<string> missingThemes, IReadOnlyList<ProgramPage> pages)
    {
        var comparable = pages.Select(p => ProgramText.Comparable(string.Join("\n", p.Lines))).ToList();
        var result = new List<(Found, string)>();
        var perTheme = new Dictionary<string, int>();
        var titles = new HashSet<string>();
        foreach (var f in (ClaudeClient.ParseJson<ResponseDto>(text)?.Proposals ?? []).OfType<Found>())
        {
            var theme = missingThemes.FirstOrDefault(t => string.Equals(t, f.Theme?.Trim(), StringComparison.OrdinalIgnoreCase));
            var quote = f.Quote?.Trim() ?? "";
            if (theme is null || string.IsNullOrWhiteSpace(f.Title) || f.Title.Length > 150 || quote.Length < 20) continue;

            var needle = ProgramText.Comparable(quote);
            var index = f.Page - 1;
            if (index < 0 || index >= pages.Count || !comparable[index].Contains(needle))
                index = comparable.FindIndex(c => c.Contains(needle));
            if (index < 0) continue;

            if (perTheme.GetValueOrDefault(theme) >= MaxPerIssue || !titles.Add(TextKey.Normalize(f.Title))) continue;
            perTheme[theme] = perTheme.GetValueOrDefault(theme) + 1;
            result.Add((f with { Theme = theme, Quote = quote, Page = index + 1 }, pages[index].Url));
            if (result.Count >= MaxPerCandidate) break;
        }
        return result;
    }

    public static string Fingerprint(IEnumerable<string> missingThemes, IEnumerable<ProgramPage> pages) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(
            string.Join("|", missingThemes.Order()) + "\n" + string.Join("\n", pages.Select(p => p.Url + "\n" + string.Join("\n", p.Lines))))));
}

/// <summary>
/// Dépose une proposition repérée par l'IA : publiée d'office (marquée « ajoutée automatiquement ») si
/// <see cref="WatchOptions.AutoPublishProposals"/>, sinon placée dans la file de validation.
/// </summary>
public sealed class ProposalIntake(IReviewStore reviews, ReferencePublisher publisher, IOptions<WatchOptions> options)
{
    public bool AutoPublish => options.Value.AutoPublishProposals;

    /// <summary>Renvoie true si la proposition est nouvelle (publiée ou mise en file).</summary>
    public async Task<bool> SubmitAsync(Candidate c, string theme, string? topic, string title, string? description,
        string quote, string sourceUrl, CancellationToken ct)
    {
        var proposal = new Proposal
        {
            CandidateId = c.Id,
            Theme = theme,
            Topic = string.IsNullOrWhiteSpace(topic) ? null : topic.Trim(),
            Title = title.Trim(),
            Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
            SourceUrl = sourceUrl,
            Quote = quote.Trim(),
            AutoExtracted = AutoPublish
        };
        var item = new ReviewItem
        {
            Kind = ReviewKind.Proposal,
            Key = $"proposal:{c.Id}:{TextKey.ShortHash(TextKey.Normalize(proposal.Title))}",
            Title = proposal.Title,
            Detail = $"{c.Name} · {proposal.Theme}{(proposal.Topic is null ? "" : " · " + proposal.Topic)}\n" +
                     $"{proposal.Description}\nCitation : « {proposal.Quote} »",
            SourceUrl = sourceUrl,
            CandidateId = c.Id,
            PayloadJson = JsonSerializer.Serialize(proposal, ReviewStore.Json),
            Score = 1
        };
        if (!AutoPublish) return await reviews.UpsertAsync(item, ct);
        if (!await reviews.AddAcceptedAsync(item, ct)) return false;
        return await publisher.PublishAsync(item, ct) > 0;
    }
}

/// <summary>
/// Remplit les enjeux restés vides : pour chaque candidat, lit sa page programme officielle et ses sous-pages,
/// et y relève (IA) des mesures pour les seuls enjeux sans proposition. Chaque citation est vérifiée sur la page.
/// Un candidat n'est réinterrogé que si ses pages ou ses enjeux manquants ont changé.
/// </summary>
public sealed class IssueFillJob(
    IHttpClientFactory http,
    IDbContextFactory<NewsDbContext> dbFactory,
    ICandidateRepository repo,
    IIssueCatalog issues,
    ProposalIntake intake,
    ClaudeClient claude,
    IOptions<WatchOptions> options,
    ILogger<IssueFillJob> logger) : IntervalJob(TimeSpan.FromHours(Math.Max(1, options.Value.IssuesFillIntervalHours)))
{
    private const int MaxBytes = 3 * 1024 * 1024;

    public override string Name => "issues-fill";
    public override string Title => "Remplissage des enjeux";

    public override async Task<string> RunAsync(CancellationToken ct)
    {
        if (!claude.IsConfigured)
            return "IA désactivée (clé Anthropic absente) : les enjeux vides ne sont pas remplis.";

        var themes = issues.Survey.Issues.Select(i => i.Name).ToList();
        var candidates = (await repo.GetAllAsync())
            .Where(c => c.ProgramUrl is not null)
            .Select(c => (Candidate: c, Missing: themes.Where(t => c.Proposals.All(p => p.Theme != t)).ToList()))
            .Where(x => x.Missing.Count > 0)
            .ToList();

        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var attempts = await db.IssueFillAttempts.ToDictionaryAsync(a => a.CandidateId, ct);
        int asked = 0, unchanged = 0, added = 0, failed = 0, filledIssues = 0;

        foreach (var (c, missing) in candidates)
        {
            try
            {
                var pages = await CollectAsync(c.ProgramUrl!, ct);
                if (pages.Count == 0) continue;
                var fingerprint = IssueFiller.Fingerprint(missing, pages);
                if (attempts.TryGetValue(c.Id, out var last) && last.Fingerprint == fingerprint)
                {
                    unchanged++;
                    continue;
                }

                asked++;
                var answer = await claude.CompleteAsync(IssueFiller.SystemPrompt, IssueFiller.BuildPrompt(c.Name, missing, pages), 4000, ct);
                var found = IssueFiller.Parse(answer, missing, pages);
                var count = 0;
                foreach (var (f, url) in found)
                    if (await intake.SubmitAsync(c, f.Theme, f.Topic, f.Title, f.Description, f.Quote, url, ct)) count++;
                added += count;
                filledIssues += found.Select(f => f.Proposal.Theme).Distinct().Count();

                if (last is null) db.IssueFillAttempts.Add(last = new IssueFillAttempt { CandidateId = c.Id, Fingerprint = fingerprint });
                last.Fingerprint = fingerprint;
                last.AttemptedUtc = DateTime.UtcNow;
                last.PagesRead = pages.Count;
                last.Added = count;
                attempts[c.Id] = last;
            }
            catch (Exception ex) when (!ct.IsCancellationRequested && ex is HttpRequestException or TaskCanceledException or InvalidOperationException)
            {
                failed++;
                logger.LogWarning(ex, "Remplissage des enjeux impossible pour {Candidate}.", c.Name);
            }
        }
        await db.SaveChangesAsync(ct);

        var verb = intake.AutoPublish ? "publiée(s)" : "à valider";
        return $"{candidates.Count} candidat(s) avec des enjeux vides : {asked} programme(s) analysé(s), {unchanged} inchangé(s), " +
               $"{added} proposition(s) {verb} sur {filledIssues} enjeu(x)" + (failed > 0 ? $", {failed} en erreur." : ".");
    }

    /// <summary>Page programme + sous-pages pertinentes du même site (HTML uniquement).</summary>
    private async Task<List<ProgramPage>> CollectAsync(string programUrl, CancellationToken ct)
    {
        var root = await FetchAsync(programUrl, ct);
        if (root is null) return [];
        var pages = new List<ProgramPage> { new(programUrl, ProgramText.Extract(root)) };
        var max = Math.Max(1, options.Value.IssuesFillMaxPages);
        foreach (var url in ProgramLinks.Select(root, new Uri(programUrl), max - 1))
        {
            try
            {
                if (await FetchAsync(url, ct) is { } html && ProgramText.Extract(html) is { Count: > 0 } lines)
                    pages.Add(new ProgramPage(url, lines));
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !ct.IsCancellationRequested)
            {
                logger.LogDebug(ex, "Sous-page illisible : {Url}", url);
            }
        }
        return pages;
    }

    private async Task<string?> FetchAsync(string url, CancellationToken ct)
    {
        using var response = await http.CreateClient("watch").GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
        response.EnsureSuccessStatusCode();
        if (response.Content.Headers.ContentType?.MediaType is { } type && !type.Contains("html")) return null;

        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int read;
        while ((read = await stream.ReadAsync(chunk, ct)) > 0 && buffer.Length < MaxBytes)
            buffer.Write(chunk, 0, read);

        var charset = response.Content.Headers.ContentType?.CharSet?.Trim('"');
        Encoding encoding;
        try { encoding = charset is null ? Encoding.UTF8 : Encoding.GetEncoding(charset); }
        catch (ArgumentException) { encoding = Encoding.UTF8; }
        return encoding.GetString(buffer.ToArray());
    }
}
