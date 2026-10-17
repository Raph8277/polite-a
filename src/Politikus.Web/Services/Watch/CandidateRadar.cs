using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;
using Politikus.Web.Models;
using Politikus.Web.Services.News;

namespace Politikus.Web.Services.Watch;

/// <summary>
/// Repère, dans les phrases d'articles qui évoquent une candidature, les noms propres (« Prénom Nom »)
/// qui ne sont pas des candidats suivis. Heuristique volontairement simple : le seuil d'articles et la
/// validation humaine écartent le bruit, et un nom écarté n'est plus jamais reproposé.
/// </summary>
public static partial class CandidateRadar
{
    /// <summary>Mots capitalisés qui ne peuvent pas faire partie d'un nom de personne.</summary>
    private static readonly HashSet<string> Stop = new(StringComparer.OrdinalIgnoreCase)
    {
        "Le", "La", "Les", "L", "Un", "Une", "Des", "Du", "De", "D", "Au", "Aux", "Selon", "Pour", "Par", "Avec", "Sans",
        "Après", "Avant", "Chez", "Dans", "Face", "Contre", "Entre", "Mais", "Et", "Ou", "Si", "Quand", "Comment",
        "Pourquoi", "Qui", "Que", "Quoi", "Ce", "Cette", "Ces", "Son", "Sa", "Ses", "Leur", "Il", "Elle", "Ils", "Elles",
        "On", "Nous", "Vous", "Je", "Monsieur", "Madame", "M", "Mme", "Ex", "Président", "Présidente", "Ministre",
        "Premier", "Première", "Maire", "Député", "Députée", "Sénateur", "Sénatrice", "Patron", "Patronne",
        "Sénat", "Assemblée", "Élysée", "Matignon", "Gouvernement", "État", "Conseil", "Constitutionnel",
        "France", "Français", "Française", "Paris", "Europe", "Européen", "République", "Républicains", "Parti",
        "Socialiste", "Communiste", "Rassemblement", "National", "Renaissance", "Horizons", "Insoumise", "Insoumis",
        "Écologistes", "Union", "Gauche", "Droite", "Front", "Populaire", "Reconquête", "Modem", "Place", "Publique",
        "Présidentielle", "Primaire", "Législatives", "Municipales", "Européennes", "Sondage", "Exclusif", "Info",
        "Vidéo", "Direct", "Live", "Nouveau", "Nouvelle", "Lundi", "Mardi", "Mercredi", "Jeudi", "Vendredi", "Samedi",
        "Dimanche", "Janvier", "Février", "Mars", "Avril", "Mai", "Juin", "Juillet", "Août", "Septembre", "Octobre",
        "Novembre", "Décembre", "Saint", "Sainte"
    };

    private static readonly HashSet<string> Particles = new(StringComparer.Ordinal) { "de", "du", "des", "Le", "La", "d'" };

    /// <summary>
    /// Noms (« Prénom Nom ») du titre d'un article qui évoque une candidature (dans le titre ou le chapô).
    /// Les noms ne sont pas cherchés dans le chapô : on y trouve les signatures des journalistes.
    /// </summary>
    public static IEnumerable<string> NamesNearCandidacy(string title, string? summary = null)
    {
        if (!CandidacyRegex().IsMatch(title) && (summary is null || !CandidacyRegex().IsMatch(summary))) return [];
        return SentenceRegex().Split(title).SelectMany(ProperNames).Distinct();
    }

    /// <summary>Suites de 2 ou 3 mots capitalisés (particules « de », « Le »… admises à l'intérieur).</summary>
    public static IEnumerable<string> ProperNames(string sentence)
    {
        var run = new List<string>();
        foreach (Match m in WordRegex().Matches(sentence + " ."))
        {
            var w = m.Value;
            if (run.Count > 0 && Particles.Contains(w)) { run.Add(w); continue; } // « Marine Le Pen », « Dominique de Villepin »
            var capitalized = char.IsUpper(w[0]) || (w.StartsWith("d'") && w.Length > 2 && char.IsUpper(w[2]));
            var allCaps = w.Length > 1 && w.All(c => !char.IsLetter(c) || char.IsUpper(c)); // sigles, signatures (« BONVARLET »)
            if (capitalized && !allCaps && !Stop.Contains(w)) { run.Add(w); continue; }

            // Tout autre mot (minuscule, ponctuation, mot vide comme « Selon ») termine la suite.
            foreach (var name in Flush(run)) yield return name;
            run.Clear();
        }
    }

    private static IEnumerable<string> Flush(List<string> run)
    {
        while (run.Count > 0 && Particles.Contains(run[^1])) run.RemoveAt(run.Count - 1);
        var words = run.Count(w => !Particles.Contains(w));
        if (words is >= 2 and <= 3 && run[0].Length >= 2 && !Particles.Contains(run[0]))
            yield return string.Join(' ', run);
    }

    [GeneratedRegex(@"(?<=[.!?…;:])\s+|\s+[–—-]\s+")] private static partial Regex SentenceRegex();
    [GeneratedRegex(@"\b(candidat|candidate|candidats|candidature|se déclare|se lance|se présente|briguer|primaire)\b", RegexOptions.IgnoreCase)]
    private static partial Regex CandidacyRegex();
    [GeneratedRegex(@"[\p{L}][\p{L}'’\-]*|[^\s\p{L}]")] private static partial Regex WordRegex();
}

/// <summary>Idée 1 : signale les personnalités souvent citées comme candidates mais absentes de Politikus.</summary>
public sealed class RadarJob(
    INewsStore news,
    ICandidateRepository repo,
    IReviewStore reviews,
    IOptions<WatchOptions> options) : IntervalJob(TimeSpan.FromMinutes(Math.Max(5, options.Value.RadarIntervalMinutes)))
{
    public override string Name => "radar";
    public override string Title => "Candidats repérés dans le fil";

    public override async Task<string> RunAsync(CancellationToken ct)
    {
        var o = options.Value;
        var since = DateTime.UtcNow.AddDays(-o.RadarLookbackDays);
        var items = (await news.GetLatestAsync(2000, ct: ct)).Where(i => i.PublishedUtc >= since).ToList();

        // Exclus : candidats suivis (nom complet ou nom de famille seul) et personnalités ignorées.
        var excluded = (await repo.GetAllAsync())
            .SelectMany(c => new[] { c.Name, PollMatcher.LastName(c.Name) })
            .Concat(o.RadarIgnoredNames).Select(TextKey.Normalize).ToHashSet();

        var found = new Dictionary<string, (List<string> Forms, List<Evidence> Evidence)>();
        foreach (var item in items)
        {
            foreach (var name in CandidateRadar.NamesNearCandidacy(item.Title, item.Summary))
            {
                var key = TextKey.Normalize(name);
                if (excluded.Contains(key) || excluded.Contains(TextKey.Normalize(PollMatcher.LastName(name)))) continue;
                if (!found.TryGetValue(key, out var entry)) found[key] = entry = ([], []);
                entry.Forms.Add(name);
                entry.Evidence.Add(new Evidence(item.Title, item.Url, item.Source, item.PublishedUtc));
            }
        }

        var signaled = 0;
        foreach (var (_, (forms, evidence)) in found.Where(f => f.Value.Evidence.Count >= o.RadarMinArticles))
        {
            var name = forms.GroupBy(f => f).OrderByDescending(g => g.Count()).First().Key;
            if (await reviews.AddCandidateSignalAsync(name, evidence, ct)) signaled++;
        }
        return $"{items.Count} articles analysés ; {signaled} nouvelle(s) personnalité(s) signalée(s).";
    }
}
