using System.Globalization;
using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Politeia.Web.Models;
using Politeia.Web.Services.News;

namespace Politeia.Web.Services.Watch;

/// <summary>Rapproche un sondage détecté de ceux déjà publiés (mêmes institut, fin de terrain et chiffres).</summary>
public static class PollMatcher
{
    /// <summary>« Ifop-Fiducial » et « Ifop », « Toluna Harris Interactive » et « Harris Interactive »…</summary>
    public static bool SamePollster(string a, string b)
    {
        var x = TextKey.Normalize(a).Split('-').Where(t => t.Length >= 3).ToHashSet();
        return TextKey.Normalize(b).Split('-').Any(x.Contains);
    }

    public static bool IsKnown(ParsedPoll poll, ParsedScenario scenario, IEnumerable<Poll> known) =>
        known.Any(k => k.FieldworkEnd == poll.End && SamePollster(k.Pollster, poll.Pollster) && (SameResults(k.Results, scenario.Results) || SameScenario(k.Results, scenario.Results)));

    public static bool IsKnown(Poll poll, IEnumerable<Poll> known) =>
        known.Any(k => k.FieldworkEnd == poll.FieldworkEnd && SamePollster(k.Pollster, poll.Pollster)
            && SameResults(k.Results, poll.Results.ToDictionary(r => r.CandidateId, r => r.Percent)));

    public static bool IsKnown(RunoffPoll r, IEnumerable<RunoffPoll> known) =>
        known.Any(k => k.FieldworkEnd == r.FieldworkEnd && SamePollster(k.Pollster, r.Pollster) &&
            ((k.CandidateA == r.CandidateA && k.CandidateB == r.CandidateB && Math.Abs(k.PercentA - r.PercentA) <= 0.5) ||
             (k.CandidateA == r.CandidateB && k.CandidateB == r.CandidateA && Math.Abs(k.PercentA - r.PercentB) <= 0.5)));

    private static bool SameResults(IEnumerable<PollResult> known, IReadOnlyDictionary<string, double> results)
    {
        var common = known.Where(r => results.ContainsKey(r.CandidateId)).ToList();
        return common.Count >= 3 && common.All(r => Math.Abs(r.Percent - results[r.CandidateId]) <= 0.5);
    }

    /// <summary>
    /// Même scénario malgré une coquille : Wikipédia recopie parfois mal un chiffre (d'un point au plus), alors que le nôtre
    /// a été corrigé d'après la notice. Mêmes candidats (hors scores de 1 % ou moins, souvent omis), deux écarts au plus.
    /// </summary>
    private static bool SameScenario(IEnumerable<PollResult> known, IReadOnlyDictionary<string, double> results)
    {
        var ours = known.ToDictionary(r => r.CandidateId, r => r.Percent);
        if (!ours.Where(r => r.Value > 1).Select(r => r.Key).All(results.ContainsKey)
            || !results.Where(r => r.Value > 1).Select(r => r.Key).All(ours.ContainsKey)) return false;
        var gaps = ours.Keys.Where(results.ContainsKey).Select(id => Math.Abs(ours[id] - results[id])).Where(g => g > 0.5).ToList();
        return gaps.Count <= 2 && gaps.All(g => g <= 1);
    }

    /// <summary>
    /// Nomme les scénarios d'un même sondage par ce qui les distingue (« Avec Attal, Philippe »),
    /// à défaut « Scénario 2 », ou « Scénario unique ».
    /// </summary>
    public static List<string> ScenarioLabels(ParsedPoll poll, IReadOnlyDictionary<string, string> namesById)
    {
        if (poll.Scenarios.Count == 1) return ["Scénario unique"];
        var tested = poll.Scenarios.Select(s => s.Results.Keys.Select(id => LastName(namesById.GetValueOrDefault(id, id)))
            .Concat(s.Others.Keys.Select(LastName)).ToHashSet()).ToList();
        var everywhere = tested.Skip(1).Aggregate(new HashSet<string>(tested[0]), (acc, s) => { acc.IntersectWith(s); return acc; });
        return tested.Select((names, i) =>
        {
            var specific = names.Except(everywhere).Order(StringComparer.Create(CultureInfo.GetCultureInfo("fr-FR"), false)).ToList();
            return specific.Count > 0 ? "Avec " + string.Join(", ", specific) : $"Scénario {i + 1}";
        }).ToList();
    }

    public static string LastName(string name)
    {
        var i = name.IndexOf(' ');
        return i < 0 ? name : name[(i + 1)..];
    }
}

/// <summary>
/// Veille des sondages : relit la page Wikipédia qui les recense, et propose à la validation ceux qui ne
/// sont pas encore publiés. Les personnalités testées mais absentes de Politeïa sont signalées.
/// </summary>
public sealed class PollWatchJob(
    IHttpClientFactory http,
    FeedValidatorCache validators,
    ICandidateRepository repo,
    IReviewStore reviews,
    IOptions<WatchOptions> options) : IntervalJob(TimeSpan.FromHours(Math.Max(1, options.Value.PollsIntervalHours)))
{
    private static readonly CultureInfo Fr = CultureInfo.GetCultureInfo("fr-FR");

    public override string Name => "polls";
    public override string Title => "Sondages (Wikipédia)";

    public override async Task<string> RunAsync(CancellationToken ct)
    {
        var o = options.Value;
        var wikitext = await DownloadAsync(o.PollsSourceUrl, ct);
        if (wikitext is null) return "Page inchangée depuis la dernière lecture.";

        var candidates = await repo.GetAllAsync();
        var names = candidates.ToDictionary(c => c.Id, c => c.Name);
        var parsed = WikipediaPollParser.Parse(wikitext, candidates);
        var since = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-o.PollsLookbackDays));
        var ignored = o.RadarIgnoredNames.Select(TextKey.Normalize).ToHashSet();
        int polls = 0, runoffs = 0;

        var knownPolls = await repo.GetPollsAsync();
        foreach (var poll in parsed.FirstRound.Where(p => p.End >= since))
        {
            var labels = PollMatcher.ScenarioLabels(poll, names);
            var fresh = poll.Scenarios.Select((s, i) => (Scenario: s, Label: labels[i]))
                .Where(x => x.Scenario.Results.Count >= 3 && !PollMatcher.IsKnown(poll, x.Scenario, knownPolls))
                .ToList();
            if (fresh.Count > 0)
            {
                var payload = fresh.Select(x => new Poll
                {
                    Pollster = poll.Pollster, FieldworkStart = poll.Start, FieldworkEnd = poll.End, SampleSize = poll.SampleSize,
                    Scenario = x.Label, SourceUrl = poll.SourceUrl,
                    Results = x.Scenario.Results.Select(r => new PollResult { CandidateId = r.Key, Percent = r.Value }).ToList()
                }).ToList();
                var detail = string.Join("\n", fresh.Select(x =>
                    $"{x.Label} : " + string.Join(", ", x.Scenario.Results.OrderByDescending(r => r.Value)
                        .Select(r => $"{PollMatcher.LastName(names[r.Key])} {Pct(r.Value)}")) +
                    (x.Scenario.Others.Count > 0 ? " · non suivis : " + string.Join(", ", x.Scenario.Others.Select(p => $"{PollMatcher.LastName(p.Key)} {p.Value}")) : "")));
                if (await reviews.UpsertAsync(new ReviewItem
                {
                    Kind = ReviewKind.Poll,
                    Key = $"poll:{TextKey.Normalize(poll.Pollster)}:{poll.End:yyyyMMdd}:{TextKey.ShortHash(poll.SourceUrl)}",
                    Title = $"{poll.Pollster} · terrain du {poll.Start:dd/MM} au {poll.End:dd/MM/yyyy} · {fresh.Count} scénario(s)",
                    Detail = detail + (poll.SampleSize > 0 ? $"\nÉchantillon : {poll.SampleSize.ToString("N0", Fr)} personnes." : ""),
                    SourceUrl = poll.SourceUrl,
                    PayloadJson = JsonSerializer.Serialize(payload, ReviewStore.Json),
                    Score = fresh.Count
                }, ct)) polls++;
            }

            // Personnalités testées par les instituts mais absentes de Politeïa (ex. candidat récemment déclaré).
            foreach (var (name, value) in poll.Scenarios.SelectMany(s => s.Others).Where(p => !p.Value.StartsWith('<'))
                         .DistinctBy(p => p.Key).Where(p => !ignored.Contains(TextKey.Normalize(p.Key))))
            {
                await reviews.AddCandidateSignalAsync(name,
                    [new Evidence($"Testé par {poll.Pollster} : {value}", poll.SourceUrl, poll.Pollster, poll.End.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc))], ct);
            }
        }

        var knownRunoffs = await repo.GetRunoffsAsync();
        foreach (var r in parsed.Runoffs.Where(r => r.FieldworkEnd >= since && !PollMatcher.IsKnown(r, knownRunoffs)))
        {
            var (a, b) = (names[r.CandidateA], names[r.CandidateB]);
            if (await reviews.UpsertAsync(new ReviewItem
            {
                Kind = ReviewKind.Runoff,
                Key = $"runoff:{r.CandidateA}:{r.CandidateB}:{TextKey.Normalize(r.Pollster)}:{r.FieldworkEnd:yyyyMMdd}:{r.PercentA:0.#}",
                Title = $"Second tour {PollMatcher.LastName(a)} – {PollMatcher.LastName(b)} · {r.Pollster}",
                Detail = $"{a} {Pct(r.PercentA)} / {b} {Pct(r.PercentB)} · terrain du {r.FieldworkStart:dd/MM} au {r.FieldworkEnd:dd/MM/yyyy}" +
                         (r.SampleSize > 0 ? $" · {r.SampleSize.ToString("N0", Fr)} personnes" : ""),
                SourceUrl = r.SourceUrl,
                PayloadJson = JsonSerializer.Serialize(r, ReviewStore.Json),
                Score = 1
            }, ct)) runoffs++;
        }

        return $"{parsed.FirstRound.Count} sondages de 1er tour et {parsed.Runoffs.Count} de 2nd tour lus ; " +
               $"{polls + runoffs} nouveau(x) à valider.";
    }

    private static string Pct(double v) => v.ToString("0.#", Fr) + " %";

    private Task<string?> DownloadAsync(string url, CancellationToken ct) => DownloadAsync(http, validators, url, ct);

    /// <summary>Télécharge la page ; null si elle n'a pas changé (requête conditionnelle).</summary>
    internal static async Task<string?> DownloadAsync(IHttpClientFactory http, FeedValidatorCache validators, string url, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        if (validators.Entries.TryGetValue(url, out var v) && v.ETag is not null)
            request.Headers.TryAddWithoutValidation("If-None-Match", v.ETag);
        using var response = await http.CreateClient("watch").SendAsync(request, ct);
        if (response.StatusCode == HttpStatusCode.NotModified) return null;
        response.EnsureSuccessStatusCode();
        validators.Entries[url] = (response.Headers.ETag?.ToString(), response.Content.Headers.LastModified);
        return await response.Content.ReadAsStringAsync(ct);
    }
}
