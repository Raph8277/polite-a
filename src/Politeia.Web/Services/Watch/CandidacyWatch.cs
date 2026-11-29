using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;
using Politeia.Web.Components.Shared;
using Politeia.Web.Models;
using Politeia.Web.Services.News;

namespace Politeia.Web.Services.Watch;

/// <summary>Une candidature déclarée lue sur Wikipédia.</summary>
public sealed record ParsedCandidacy(string Name, string Party, string? Function, string? Announcement, string? PhotoFile);

/// <summary>
/// Lit le tableau « Candidats déclarés » de la page Wikipédia des candidatures à la présidentielle 2027 :
/// une ligne par candidat (en-tête {{TriNom|Prénom|Nom}}, âge et parti), puis les cellules photo, couleur,
/// fonctions actuelles, campagne et commentaires (où figure l'annonce de la candidature).
/// </summary>
public static partial class WikipediaCandidacyParser
{
    public const string PageUrl =
        "https://fr.wikipedia.org/wiki/Candidatures_%C3%A0_l%27%C3%A9lection_pr%C3%A9sidentielle_fran%C3%A7aise_de_2027";

    public const string Declared = "Candidats déclarés";
    public const string Potential = "Candidats pressentis";
    public const string Withdrawn = "Candidatures retirées";
    public const string Declined = "Candidats pressentis ayant décliné";

    private static readonly CultureInfo Fr = CultureInfo.GetCultureInfo("fr-FR");

    /// <summary>Lignes du tableau d'une section (« Candidats déclarés » par défaut, ou « Candidats pressentis »).</summary>
    public static List<ParsedCandidacy> Parse(string wikitext, string section = Declared)
    {
        var result = new List<ParsedCandidacy>();
        foreach (var cells in Rows(Section(wikitext, section)))
        {
            // En-tête « {{TriNom|Prénom|Nom}} » ou, plus rarement, « [[Prénom Nom]] ».
            var first = BreakRegex().Split(cells[0])[0].Trim();
            var name = TriNomRegex().Match(first) is { Success: true } t
                ? $"{t.Groups[1].Value.Trim()} {t.Groups[2].Value.Trim()}"
                : first.StartsWith("[[") ? Render(first) : "";
            if (name.Length == 0) continue;

            // Parti : après le dernier saut de ligne de l'en-tête, notes exclues (« Renaissance / Agir »).
            var party = Render(BreakRegex().Split(cells[0].Split("{{note")[0])[^1]);

            var photo = cells.Count > 1 && PhotoRegex().Match(cells[1]) is { Success: true } p ? p.Groups[1].Value.Trim() : null;
            if (photo is not null && photo.Contains("replace this image", StringComparison.OrdinalIgnoreCase)) photo = null;

            var function = cells.Count > 3
                ? cells[3].Split('\n').Where(l => l.TrimStart().StartsWith('*')).Select(l => Render(l.TrimStart('*', ' '))).FirstOrDefault()
                : null;

            // Annonce : premier passage (hors listes) parlant de la candidature, sinon d'une annonce
            // (« Il annonce vouloir se présenter »), à défaut du candidat (souvent les candidatures passées).
            var passages = cells.Skip(4).SelectMany(c => c.Split('\n'))
                .Where(l => !l.TrimStart().StartsWith('*') && !l.StartsWith("----")).Select(Render).ToList();
            var announcement = passages.FirstOrDefault(t => CandidacyRegex().IsMatch(t))
                ?? passages.FirstOrDefault(t => AnnouncementRegex().IsMatch(t))
                ?? passages.FirstOrDefault(t => CandidateRegex().IsMatch(t));

            result.Add(new ParsedCandidacy(name,
                party.Length > 0 ? party : "Sans étiquette", NullIfEmpty(function), announcement is null ? null : FirstSentence(announcement), photo));
        }
        return result;
    }

    /// <summary>Personnalités d'une section en liste à puces (« * [[Nom]] (parti), … »), sous-sections comprises.</summary>
    public static List<string> ListedNames(string wikitext, string section) =>
        Section(wikitext, section).Where(l => l.StartsWith('*'))
            .Select(l => LinkRegex().Match(l)).Where(m => m.Success).Select(m => m.Groups[2].Value.Trim())
            .Where(n => n.Length > 0).ToList();

    /// <summary>Lignes d'une section de niveau 2, références retirées (vide si la section est absente).</summary>
    private static string[] Section(string wikitext, string title)
    {
        var lines = RefRegex().Replace(wikitext.Replace("\r", ""), "").Split('\n');
        var start = Array.FindIndex(lines, l => SectionRegex().Match(l) is { Success: true } m && m.Groups[1].Value == title);
        if (start < 0) return [];
        var end = Array.FindIndex(lines, start + 1, l => SectionRegex().IsMatch(l));
        return lines[(start + 1)..(end < 0 ? lines.Length : end)];
    }

    /// <summary>
    /// Fiche non vérifiée, à relire avant de la reporter dans Data/candidates.json. L'orientation est reprise
    /// d'un candidat suivi du même parti ; à défaut, elle reste « Autre ».
    /// </summary>
    public static Candidate ToCandidate(ParsedCandidacy p, IEnumerable<Candidate> known)
    {
        var party = TextKey.Normalize(MainParty(p.Party));
        var file = p.PhotoFile is null ? null : Uri.EscapeDataString(p.PhotoFile.Replace(' ', '_'));
        return new Candidate
        {
            Id = TextKey.Normalize(p.Name),
            Name = p.Name,
            Party = p.Party,
            Status = CandidacyStatus.Declared,
            Orientation = known.FirstOrDefault(c => TextKey.Normalize(MainParty(c.Party)) == party)?.Orientation ?? PoliticalOrientation.Other,
            Summary = string.Join(" ", new[] { p.Function, p.Announcement }.Where(s => s is not null).Select(s => s!.TrimEnd('.') + ".")),
            PhotoUrl = file is null ? null : $"https://fr.wikipedia.org/wiki/Special:FilePath/{file}?width=330",
            PhotoCreditUrl = file is null ? null : $"https://fr.wikipedia.org/wiki/Fichier:{file}",
            Verified = false
        };
    }

    /// <summary>Premier parti d'une étiquette composée (« Renaissance / Agir » → « Renaissance »).</summary>
    public static string MainParty(string party) => party.Split(" / ")[0].Trim();

    /// <summary>Cellules de chaque ligne du tableau (« ! » ou « | » en début de ligne ; « |- » sépare les lignes).</summary>
    private static IEnumerable<List<string>> Rows(string[] lines)
    {
        var cells = new List<string>();
        foreach (var line in lines)
        {
            if (line.StartsWith("|-") || line.StartsWith("|}"))
            {
                if (cells.Count > 0) yield return cells;
                cells = [];
            }
            else if (line.StartsWith('!') || (line.StartsWith('|') && !line.StartsWith("|+")))
                cells.Add(CellAttributesRegex().Replace(line[1..], ""));
            else if (cells.Count > 0)
                cells[^1] += "\n" + line;
        }
        if (cells.Count > 0) yield return cells;
    }

    /// <summary>Wikitext → texte : modèles courants rendus, liens réduits à leur libellé, balises et images retirées.</summary>
    public static string Render(string wiki)
    {
        var text = ImageRegex().Replace(wiki, "");
        string previous;
        do
        {
            previous = text;
            text = TemplateRegex().Replace(text, m => RenderTemplate(m.Groups[1].Value.Split('|')));
        } while (text != previous);
        text = LinkRegex().Replace(text, m => m.Groups[2].Value);
        text = ExternalLinkRegex().Replace(text, "$1");
        text = TagRegex().Replace(text.Replace("'''", "").Replace("''", ""), "");
        return SpacesRegex().Replace(text, " ").Replace(" ,", ",").Replace(" .", ".").Trim();
    }

    private static string RenderTemplate(string[] parts)
    {
        var name = parts[0].Trim().ToLowerInvariant();
        string Arg(int i) => i < parts.Length ? parts[i].Trim() : "";
        return name switch
        {
            "date" when parts.Length >= 4 && int.TryParse(Arg(1), out var day) && int.TryParse(Arg(2), out var month) && month is >= 1 and <= 12 =>
                $"{(day == 1 ? "1er" : day)} {Fr.DateTimeFormat.GetMonthName(month)} {Arg(3)}",
            "date" => Arg(1),
            "citation" => $"« {Arg(1)} »",
            "circonscription fr" => $"{Arg(1)}e circonscription ({Arg(2)})",
            "nobr" or "nowrap" or "lang" => Arg(parts.Length - 1),
            "!" => "|",
            _ when OrdinalRegex().IsMatch(name) => name, // {{5e}}, {{1er}}
            _ => ""
        };
    }

    /// <summary>Première phrase (hors citations « … »), au plus 300 caractères.</summary>
    private static string FirstSentence(string text)
    {
        var depth = 0;
        for (var i = 0; i < text.Length - 2; i++)
        {
            if (text[i] == '«') depth++;
            else if (text[i] == '»') depth = Math.Max(0, depth - 1);
            else if (depth == 0 && text[i] == '.' && text[i + 1] == ' ' && char.IsUpper(text[i + 2])) return Cap(text[..(i + 1)]);
        }
        return Cap(text);
    }

    private static string Cap(string text) => text.Length <= 300 ? text : text[..299].TrimEnd() + "…";

    private static string? NullIfEmpty(string? s) => string.IsNullOrWhiteSpace(s) ? null : s;

    [GeneratedRegex(@"<ref[^>]*/>|<ref[^>]*>.*?</ref>", RegexOptions.Singleline | RegexOptions.IgnoreCase)] private static partial Regex RefRegex();
    [GeneratedRegex(@"^==\s*([^=].*?)\s*==\s*$")] private static partial Regex SectionRegex();
    [GeneratedRegex(@"\{\{TriNom\|([^|}]+)\|([^|}]+)")] private static partial Regex TriNomRegex();
    [GeneratedRegex(@"<br\s*/?>", RegexOptions.IgnoreCase)] private static partial Regex BreakRegex();
    [GeneratedRegex(@"\[\[(?:Fichier|File|Image):([^|\]]+)", RegexOptions.IgnoreCase)] private static partial Regex PhotoRegex();
    [GeneratedRegex(@"\[\[(?:Fichier|File|Image):[^\]]*\]\]", RegexOptions.IgnoreCase)] private static partial Regex ImageRegex();
    [GeneratedRegex(@"^\s*(?:[a-z-]+=""[^""]*""\s*)+\|(?!\|)")] private static partial Regex CellAttributesRegex();
    [GeneratedRegex(@"\{\{([^{}]*)\}\}")] private static partial Regex TemplateRegex();
    [GeneratedRegex(@"\[\[([^\]|]*\|)?([^\]]*)\]\]")] private static partial Regex LinkRegex();
    [GeneratedRegex(@"\[https?://\S+ ([^\]]+)\]")] private static partial Regex ExternalLinkRegex();
    [GeneratedRegex(@"<[^>]+>")] private static partial Regex TagRegex();
    [GeneratedRegex(@"\s+")] private static partial Regex SpacesRegex();
    [GeneratedRegex(@"^\d+(e|er|re)$")] private static partial Regex OrdinalRegex();
    [GeneratedRegex(@"\bcandidature\b", RegexOptions.IgnoreCase)] private static partial Regex CandidacyRegex();
    [GeneratedRegex(@"\b(annonce|déclare|officialise)\b", RegexOptions.IgnoreCase)] private static partial Regex AnnouncementRegex();
    [GeneratedRegex(@"\bcandidate?\b", RegexOptions.IgnoreCase)] private static partial Regex CandidateRegex();
}

/// <summary>
/// Veille des candidatures : relit la page Wikipédia qui les recense, et propose à la validation une fiche
/// pour chaque candidat déclaré absent de Politeïa. Une fiche écartée n'est jamais reproposée.
/// </summary>
public sealed class CandidacyWatchJob(
    IHttpClientFactory http,
    FeedValidatorCache validators,
    ICandidateRepository repo,
    IReviewStore reviews,
    IOptions<WatchOptions> options) : IntervalJob(TimeSpan.FromHours(Math.Max(1, options.Value.CandidaciesIntervalHours)))
{
    public override string Name => "candidacies";
    public override string Title => "Candidatures déclarées (Wikipédia)";

    public override async Task<string> RunAsync(CancellationToken ct)
    {
        var wikitext = await PollWatchJob.DownloadAsync(http, validators, options.Value.CandidaciesSourceUrl, ct);
        if (wikitext is null) return "Page inchangée depuis la dernière lecture.";

        var parsed = WikipediaCandidacyParser.Parse(wikitext);
        if (parsed.Count == 0)
            throw new InvalidOperationException("Tableau « Candidats déclarés » introuvable : la page a peut-être changé de structure.");

        var known = await repo.GetAllAsync();
        var names = known.Select(c => TextKey.Normalize(c.Name)).ToHashSet();
        var added = 0;
        foreach (var p in parsed.Where(p => !names.Contains(TextKey.Normalize(p.Name))))
        {
            var draft = WikipediaCandidacyParser.ToCandidate(p, known);
            var orientation = draft.Orientation == PoliticalOrientation.Other ? "Orientation à préciser" : Labels.Of(draft.Orientation);
            if (await reviews.UpsertAsync(new ReviewItem
            {
                Kind = ReviewKind.Candidacy,
                Key = "candidacy:" + draft.Id,
                Title = $"{p.Name} ({p.Party})",
                Detail = $"{orientation} · {(draft.PhotoUrl is null ? "sans photo" : "photo Wikimedia")} · {draft.Summary}",
                SourceUrl = WikipediaCandidacyParser.PageUrl,
                CandidateId = draft.Id,
                PayloadJson = JsonSerializer.Serialize(draft, ReviewStore.Json),
                Score = 1
            }, ct)) added++;
        }
        return $"{parsed.Count} candidatures déclarées lues ; {added} nouvelle(s) à valider.";
    }
}
