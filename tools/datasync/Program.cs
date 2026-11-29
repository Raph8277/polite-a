// Synchronise Data/polls.json et Data/runoffs.json avec Wikipédia, avec les parseurs de la veille,
// et signale les candidatures déclarées absentes de candidates.json (ou retirées).
//
//   dotnet run --project tools/datasync -- [--write] [--since 2026-10-15] [--polls fichier.wiki] [--candidacies fichier.wiki]
//
// Sans --write, l'outil affiche seulement ce qu'il ajouterait. Les sondages déjà présents ne sont jamais dupliqués
// ni modifiés : vérifiez les nouveaux chiffres sur la publication de l'institut avant de valider le commit.
using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using Politeia.Web.Models;
using Politeia.Web.Services;
using Politeia.Web.Services.Watch;

const double MaxUntrackedPoints = 5;
var write = args.Contains("--write");
var since = Arg("--since") is { } s ? DateOnly.Parse(s, CultureInfo.InvariantCulture) : new DateOnly(2026, 1, 1);
var data = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, Arg("--data") ?? FindData()));
var fr = CultureInfo.GetCultureInfo("fr-FR");

using var http = new HttpClient();
http.DefaultRequestHeaders.UserAgent.ParseAdd("PoliteiaBot/1.0 (+data sync)");
var pollsWiki = await ReadAsync(Arg("--polls"), new WatchOptions().PollsSourceUrl);
var candWiki = await ReadAsync(Arg("--candidacies"), new WatchOptions().CandidaciesSourceUrl);

var candidates = Load(f => CandidateSeeder.Parse(f), "candidates.json");
var polls = Load(f => CandidateSeeder.ParsePolls(f), "polls.json");
var runoffs = Load(f => CandidateSeeder.ParseRunoffs(f), "runoffs.json");
var names = candidates.ToDictionary(c => c.Id, c => c.Name);
var parsed = WikipediaPollParser.Parse(pollsWiki, candidates);

Console.WriteLine($"== Premier tour (terrain achevé depuis le {since:dd/MM/yyyy})");
var addedPolls = new List<Poll>();
var untracked = new Dictionary<string, List<string>>();
foreach (var poll in parsed.FirstRound.Where(p => p.End >= since).OrderBy(p => p.End))
{
    var labels = PollMatcher.ScenarioLabels(poll, names);
    for (var i = 0; i < poll.Scenarios.Count; i++)
    {
        var sc = poll.Scenarios[i];
        foreach (var (name, value) in sc.Others.Where(o => !o.Value.StartsWith('<')))
            (untracked.TryGetValue(name, out var l) ? l : untracked[name] = []).Add($"{poll.Pollster} {poll.End:dd/MM} {value}");
        if (sc.Results.Count < 3 || PollMatcher.IsKnown(poll, sc, polls.Concat(addedPolls))) continue;
        // Scénario où des personnalités non candidates (Hollande, Lagarde…) pèsent lourd : il fausserait la moyenne des candidats.
        var untrackedShare = 100 - sc.Results.Values.Sum();
        if (untrackedShare > MaxUntrackedPoints)
        {
            Console.WriteLine($"  écarté : {poll.Pollster} {poll.End:dd/MM} · {labels[i]} ({untrackedShare:0.#} points pour des personnalités non suivies)");
            continue;
        }
        var p = new Poll
        {
            Pollster = poll.Pollster, FieldworkStart = poll.Start, FieldworkEnd = poll.End, SampleSize = poll.SampleSize,
            Scenario = labels[i], SourceUrl = poll.SourceUrl,
            Results = sc.Results.OrderByDescending(r => r.Value).Select(r => new PollResult { CandidateId = r.Key, Percent = r.Value }).ToList()
        };
        addedPolls.Add(p);
        Console.WriteLine($"+ {p.Label} (n={p.SampleSize}) : " +
                          string.Join(", ", p.Results.Select(r => $"{PollMatcher.LastName(names[r.CandidateId])} {r.Percent.ToString("0.#", fr)}")) +
                          $"  [{Math.Round(p.Results.Sum(r => r.Percent), 1)} % suivis]");
        Console.WriteLine($"  {p.SourceUrl}");
    }
}

Console.WriteLine($"\n== Second tour (terrain achevé depuis le 01/01/2026)");
var addedRunoffs = new List<RunoffPoll>();
foreach (var r in parsed.Runoffs.Where(r => r.FieldworkEnd >= new DateOnly(2026, 1, 1)).OrderBy(r => r.FieldworkEnd))
{
    if (PollMatcher.IsKnown(r, runoffs.Concat(addedRunoffs))) continue;
    addedRunoffs.Add(r);
    Console.WriteLine($"+ {r.Pollster} {r.FieldworkEnd:dd/MM/yyyy} : {names[r.CandidateA]} {r.PercentA} / {names[r.CandidateB]} {r.PercentB}  {r.SourceUrl}");
}

Console.WriteLine("\n== Personnalités testées mais absentes de candidates.json");
foreach (var (name, seen) in untracked.OrderByDescending(u => u.Value.Count))
    Console.WriteLine($"? {name} : {seen.Count} scénario(s), ex. {seen[^1]}");

Console.WriteLine("\n== Candidatures (Wikipédia)");
var known = candidates.Select(c => TextKey.Normalize(c.Name)).ToHashSet();
foreach (var c in WikipediaCandidacyParser.Parse(candWiki).Where(c => !known.Contains(TextKey.Normalize(c.Name))))
    Console.WriteLine($"+ déclaré, absent : {c.Name} ({c.Party}) — {c.Announcement}");
var withdrawn = WikipediaCandidacyParser.Parse(candWiki, WikipediaCandidacyParser.Withdrawn).Select(c => c.Name)
    .Concat(WikipediaCandidacyParser.ListedNames(candWiki, WikipediaCandidacyParser.Withdrawn))
    .Select(TextKey.Normalize).ToHashSet();
foreach (var c in candidates.Where(c => c.Status != CandidacyStatus.Withdrawn && withdrawn.Contains(TextKey.Normalize(c.Name))))
    Console.WriteLine($"- retiré selon Wikipédia : {c.Name}");
var declared = WikipediaCandidacyParser.Parse(candWiki).Select(c => TextKey.Normalize(c.Name)).ToHashSet();
foreach (var c in candidates.Where(c => c.Status == CandidacyStatus.Declared && !declared.Contains(TextKey.Normalize(c.Name))))
    Console.WriteLine($"! suivi comme déclaré mais absent du tableau des déclarés : {c.Name}");

Console.WriteLine($"\n{addedPolls.Count} scénario(s) de 1er tour et {addedRunoffs.Count} sondage(s) de 2nd tour à ajouter.");
if (write && (addedPolls.Count > 0 || addedRunoffs.Count > 0))
{
    Save("polls.json", polls.Concat(addedPolls).OrderByDescending(p => p.FieldworkEnd).Select(p => new
    {
        pollster = p.Pollster, fieldworkStart = p.FieldworkStart, fieldworkEnd = p.FieldworkEnd, sampleSize = p.SampleSize,
        scenario = p.Scenario, sourceUrl = p.SourceUrl,
        results = p.Results.Select(r => new { candidateId = r.CandidateId, percent = r.Percent })
    }));
    Save("runoffs.json", runoffs.Concat(addedRunoffs).OrderByDescending(r => r.FieldworkEnd).Select(r => new
    {
        pollster = r.Pollster, fieldworkStart = r.FieldworkStart, fieldworkEnd = r.FieldworkEnd, sampleSize = r.SampleSize,
        sourceUrl = r.SourceUrl, candidateA = r.CandidateA, percentA = r.PercentA, candidateB = r.CandidateB, percentB = r.PercentB
    }));
    Console.WriteLine("Fichiers mis à jour.");
}
return;

string? Arg(string name) => Array.IndexOf(args, name) is var i and >= 0 && i + 1 < args.Length ? args[i + 1] : null;

static string FindData()
{
    for (var dir = new DirectoryInfo(Directory.GetCurrentDirectory()); dir is not null; dir = dir.Parent)
    {
        var candidate = Path.Combine(dir.FullName, "src", "Politeia.Web", "Data");
        if (Directory.Exists(candidate)) return candidate;
    }
    throw new DirectoryNotFoundException("Dossier src/Politeia.Web/Data introuvable : lancez l'outil depuis le dépôt ou passez --data.");
}

async Task<string> ReadAsync(string? file, string url) => file is not null ? await File.ReadAllTextAsync(file) : await http.GetStringAsync(url);

List<T> Load<T>(Func<Stream, List<T>> parse, string file)
{
    using var f = File.OpenRead(Path.Combine(data, file));
    return parse(f);
}

void Save(string file, object value) =>
    File.WriteAllText(Path.Combine(data, file), JsonSerializer.Serialize(value, new JsonSerializerOptions
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    }) + "\n", new System.Text.UTF8Encoding(false));
