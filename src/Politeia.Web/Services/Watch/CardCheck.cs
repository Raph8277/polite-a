using System.Net;
using System.Net.Sockets;
using Microsoft.Extensions.Options;
using Politeia.Web.Models;
using static Politeia.Web.Services.Watch.WikipediaCandidacyParser;

namespace Politeia.Web.Services.Watch;

/// <summary>Écart entre une fiche et ses sources ; <see cref="Value"/> distingue deux écarts de même nature.</summary>
public sealed record CardIssue(string CandidateId, string Code, string Title, string Detail, string? SourceUrl, string Value);

/// <summary>Lien d'une fiche à contrôler (programme, photo, sources des propositions).</summary>
public sealed record CardLink(string CandidateId, string CandidateName, string Url, string Role);

/// <summary>Résultat du contrôle d'un lien : seules les erreurs franches (404, site injoignable) sont signalées.</summary>
public sealed record LinkState(bool Broken, bool Inconclusive, string? Reason)
{
    public static readonly LinkState Ok = new(false, false, null);
}

public static class CardCheck
{
    /// <summary>Compare statut et parti de chaque fiche à la page Wikipédia des candidatures.</summary>
    public static IEnumerable<CardIssue> CompareWithWikipedia(IEnumerable<Candidate> candidates, string wikitext)
    {
        var declared = Parse(wikitext, Declared).ToDictionary(p => TextKey.Normalize(p.Name), p => p);
        if (declared.Count == 0)
            throw new InvalidOperationException("Tableau « Candidats déclarés » introuvable : la page a peut-être changé de structure.");
        var potential = Parse(wikitext, Potential).ToDictionary(p => TextKey.Normalize(p.Name), p => p);
        var withdrawn = ListedNames(wikitext, Withdrawn).Select(TextKey.Normalize).ToHashSet();
        var declined = ListedNames(wikitext, Declined).Select(TextKey.Normalize).ToHashSet();

        foreach (var c in candidates)
        {
            var key = TextKey.Normalize(c.Name);
            if (withdrawn.Contains(key))
            {
                if (c.Status == CandidacyStatus.Withdrawn) continue; // fiche déjà à jour
                yield return new(c.Id, "status", $"{c.Name} : candidature retirée",
                    "Wikipédia classe cette personne parmi les candidatures retirées.", PageUrl, Withdrawn);
            }
            else if (declined.Contains(key))
                yield return new(c.Id, "status", $"{c.Name} : a renoncé",
                    "Wikipédia classe cette personne parmi les pressentis ayant décliné.", PageUrl, Declined);
            else if (declared.TryGetValue(key, out var d))
            {
                if (c.Status != CandidacyStatus.Declared)
                    yield return new(c.Id, "status", $"{c.Name} : désormais déclaré",
                        "Wikipédia classe cette personne parmi les candidats déclarés ; la fiche indique « Potentiel ».", PageUrl, Declared);
                if (PartyIssue(c, d) is { } issue) yield return issue;
            }
            else if (potential.TryGetValue(key, out var p))
            {
                if (c.Status == CandidacyStatus.Declared)
                    yield return new(c.Id, "status", $"{c.Name} : classé parmi les pressentis",
                        "Wikipédia ne compte plus cette personne parmi les candidats déclarés (sources jugées anciennes, déclaration retirée…). " +
                        "Vérifier la déclaration avant de passer la fiche en « Potentiel ».", PageUrl, Potential);
                if (PartyIssue(c, p) is { } issue) yield return issue;
            }
            else
                yield return new(c.Id, "status", $"{c.Name} : absent de Wikipédia",
                    "Ni déclaré, ni pressenti, ni retiré sur la page des candidatures.", PageUrl, "absent");
        }
    }

    /// <summary>Partis différents (« Renaissance / Agir » et « Renaissance » sont considérés identiques).</summary>
    private static CardIssue? PartyIssue(Candidate c, ParsedCandidacy wiki)
    {
        var (ours, theirs) = (TextKey.Normalize(MainParty(c.Party)), TextKey.Normalize(MainParty(wiki.Party)));
        if (ours == theirs || ours.Contains(theirs) || theirs.Contains(ours) || (NoParty(ours) && NoParty(theirs))) return null;
        return new(c.Id, "party", $"{c.Name} : parti différent",
            $"Fiche : « {c.Party} » ; Wikipédia : « {wiki.Party} ».", PageUrl, wiki.Party);
    }

    /// <summary>
    /// Liens à contrôler, une entrée par fiche et par document : l'ancre (« #page=16 ») est ignorée,
    /// le serveur ne la reçoit pas.
    /// </summary>
    public static IEnumerable<CardLink> Links(IEnumerable<Candidate> candidates)
    {
        foreach (var c in candidates)
        {
            var roles = new List<(string Url, string Role)>();
            if (c.ProgramUrl is not null) roles.Add((WithoutFragment(c.ProgramUrl), "programme"));
            if (c.PhotoUrl is not null) roles.Add((WithoutFragment(c.PhotoUrl), "photo"));
            roles.AddRange(c.Proposals.GroupBy(p => WithoutFragment(p.SourceUrl))
                .Select(g => (g.Key, g.Count() == 1 ? "source d'une proposition" : $"source de {g.Count()} propositions")));
            foreach (var g in roles.GroupBy(r => r.Url))
                yield return new(c.Id, c.Name, g.Key, string.Join(", ", g.Select(r => r.Role)));
        }
    }

    private static string WithoutFragment(string url) => url.Split('#')[0];

    /// <summary>« Sans parti (revue L'Audace !) », « Sans étiquette », « Indépendant »… (forme normalisée).</summary>
    private static bool NoParty(string normalized) =>
        normalized.StartsWith("sans-parti") || normalized.StartsWith("sans-etiquette") || normalized.StartsWith("independant");

    /// <summary>
    /// HEAD, puis GET si le serveur refuse HEAD. 404 et 410 sont des liens morts ; 401, 403, 429, 5xx et délais
    /// dépassés restent non concluants (protections anti-robots, pannes passagères).
    /// </summary>
    public static async Task<LinkState> ProbeAsync(HttpClient client, string url, CancellationToken ct)
    {
        try
        {
            var code = await StatusAsync(client, HttpMethod.Head, url, ct);
            if (code >= 400 && code is not (404 or 410)) code = await StatusAsync(client, HttpMethod.Get, url, ct);
            return code switch
            {
                < 400 => LinkState.Ok,
                404 or 410 => new(true, false, $"page introuvable ({code})"),
                _ => new(false, true, $"réponse {code}")
            };
        }
        catch (HttpRequestException ex) when (ex.InnerException is SocketException)
        {
            return new(true, false, "site injoignable");
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !ct.IsCancellationRequested)
        {
            return new(false, true, ex.Message);
        }
    }

    private static async Task<int> StatusAsync(HttpClient client, HttpMethod method, string url, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(method, url);
        using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        return (int)response.StatusCode;
    }
}

/// <summary>
/// Contrôle quotidien des fiches publiées : statut et parti comparés à Wikipédia, liens (programme, photo,
/// sources des propositions) qui ne répondent plus. Un écart disparu est classé automatiquement.
/// </summary>
public sealed class CardCheckJob(
    IHttpClientFactory http,
    ICandidateRepository repo,
    IReviewStore reviews,
    IOptions<WatchOptions> options) : IntervalJob(TimeSpan.FromHours(Math.Max(1, options.Value.CardsCheckIntervalHours)))
{
    public override string Name => "cards";
    public override string Title => "Contrôle des fiches";

    public override async Task<string> RunAsync(CancellationToken ct)
    {
        var candidates = await repo.GetAllAsync();
        var client = http.CreateClient("watch");
        // Lecture complète (pas de requête conditionnelle) : les fiches peuvent avoir changé, pas la page.
        var issues = CardCheck.CompareWithWikipedia(candidates, await client.GetStringAsync(options.Value.CandidaciesSourceUrl, ct)).ToList();

        var links = CardCheck.Links(candidates).ToList();
        var inconclusive = new List<string>();
        foreach (var group in links.GroupBy(l => l.Url))
        {
            var state = await CardCheck.ProbeAsync(client, group.Key, ct);
            if (state.Inconclusive) inconclusive.Add($"{new Uri(group.Key).Host} ({state.Reason})");
            if (state.Broken)
                issues.AddRange(group.Select(l => new CardIssue(l.CandidateId, "link", $"{l.CandidateName} : {l.Role} introuvable",
                    $"{char.ToUpper(state.Reason![0])}{state.Reason[1..]} : {l.Url}", l.Url, l.Url)));
            await Task.Delay(TimeSpan.FromMilliseconds(250), ct); // ménage les sites interrogés
        }

        // Un écart marqué « Corrigé » mais toujours constaté revient à valider ; un écart écarté ne revient pas.
        var corrected = (await reviews.GetAsync(ReviewStatus.Accepted, 1000, ct))
            .Where(r => r.Kind == ReviewKind.Card).ToDictionary(r => r.Key, r => r.Id);
        var keys = new HashSet<string>();
        int added = 0, reopened = 0;
        foreach (var i in issues)
        {
            var key = $"card:{i.CandidateId}:{i.Code}:{TextKey.ShortHash(i.Value)}";
            keys.Add(key);
            if (corrected.TryGetValue(key, out var id))
            {
                await reviews.DecideAsync(id, ReviewStatus.Pending, ct);
                reopened++;
            }
            if (await reviews.UpsertAsync(new ReviewItem
            {
                Kind = ReviewKind.Card, Key = key, Title = i.Title, Detail = i.Detail,
                SourceUrl = i.SourceUrl, CandidateId = i.CandidateId, Score = 1
            }, ct)) added++;
        }

        var resolved = 0;
        foreach (var stale in (await reviews.GetAsync(ReviewStatus.Pending, 1000, ct)).Where(r => r.Kind == ReviewKind.Card && !keys.Contains(r.Key)))
        {
            await reviews.DecideAsync(stale.Id, ReviewStatus.Accepted, ct);
            resolved++;
        }

        return $"{candidates.Count} fiches et {links.Select(l => l.Url).Distinct().Count()} liens contrôlés ; " +
               $"{issues.Count} écart(s), dont {added} nouveau(x) et {reopened} toujours présent(s) malgré « Corrigé » ; {resolved} résolu(s)" +
               (inconclusive.Count > 0
                   ? $" ; {inconclusive.Count} lien(s) non concluant(s), à vérifier dans un navigateur : {string.Join(", ", inconclusive.Distinct())}."
                   : ".");
    }
}
