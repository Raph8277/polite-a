using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Politikus.Web.Models;
using Politikus.Web.Services.News;
using Politikus.Web.Services.Watch;

namespace Politikus.Tests;

public class WikipediaPollParserTests
{
    private static readonly Candidate[] Candidates =
    [
        new() { Id = "nathalie-arthaud", Name = "Nathalie Arthaud", Party = "LO" },
        new() { Id = "gabriel-attal", Name = "Gabriel Attal", Party = "RE" },
        new() { Id = "marine-le-pen", Name = "Marine Le Pen", Party = "RN" }
    ];

    private const string Wikitext = """
        == First round ==
        === October 2026 ===
        {| class="wikitable sortable"
        |-
        ! rowspan="2"| Polling<br />firm
        ! rowspan="2"|Fieldwork<br />date
        ! rowspan="2"| Sample<br />size
        ! {{vert header|mw=35px|stp=1|[[Nathalie Arthaud]]}}
        ! {{vert header|mw=35px|stp=1|[[Gabriel Attal]]}}
        ! {{vert header|mw=35px|stp=1|[[David Lisnard]]}}
        ! {{vert header|mw=35px|stp=1|[[Marine Le Pen]]}}
        |-
        ! style="background:{{party color|Lutte Ouvrière}};"|
        ! style="background:{{party color|Renaissance}};"|
        ! style="background:{{party color|LR}};"|
        ! style="background:{{party color|RN}};"|
        |-
        | rowspan="2" style="background:#80fcd4;" ;"|[https://example.org/ow.pdf OpinionWay]
        | rowspan="2" {{Opdrts|24|7|October|2026|year}}
        | rowspan="2"|1,043
        |<0.5%
        |12%
        |4%
        | style="background:#C1CCE1;" |'''35%'''
        |-
        |1%
        |–
        |–
        |'''37%'''
        |-
        |{{Opdrts||11|October|2026|year}}
        | colspan="19" |[[Raphaël Glucksmann|Glucksmann]] wins the primary.
        |-
        | [https://example.org/ifop Ifop-Fiducial]
        | {{Opdrts|28|Sep|2|Oct|2026|year}}
        | 1,000
        |1% || 10% || 3% || 36%<ref>Note</ref>
        |}
        == Second round ==
        ===Attal vs. Le Pen===
        {| class="wikitable sortable"
        |-
        ! rowspan="3" | Polling<br />firm
        ! rowspan="3" |Fieldwork<br />date
        ! rowspan="3" | Sample<br />size
        ![[File:Attal.jpg|80x80px]]
        ![[File:Le Pen.jpg|80x80px]]
        |-
        | style="background:GreenYellow;"|[https://example.org/harris Harris Interactive]
        | {{Opdrts|5|8|October|2026|year}}
        | 2,004
        |44%
        |style="background:#C1CCE1;" |'''56%'''
        |}
        ==== Attal vs. Bardella ====
        {| class="wikitable"
        |-
        | [https://example.org/elabe Elabe]
        | {{Opdrts|1|2|October|2026|year}}
        | 1,500
        |40%
        |60%
        |}
        == Scenario polling ==
        {| class="wikitable"
        |-
        | [https://example.org/other Other]
        | {{Opdrts|1|2|October|2026|year}}
        | 1,500
        |40%
        |60%
        |}
        """;

    [Fact]
    public void Parses_first_round_scenarios_with_rowspan_inline_cells_and_untracked_people()
    {
        var parsed = WikipediaPollParser.Parse(Wikitext, Candidates);

        Assert.Equal(2, parsed.FirstRound.Count);
        var ow = parsed.FirstRound[0];
        Assert.Equal("OpinionWay", ow.Pollster);
        Assert.Equal("https://example.org/ow.pdf", ow.SourceUrl);
        Assert.Equal((new DateOnly(2026, 9, 24), new DateOnly(2026, 10, 7)), (ow.Start, ow.End));
        Assert.Equal(1043, ow.SampleSize);
        Assert.Equal(2, ow.Scenarios.Count); // la ligne d'événement est ignorée

        var s1 = ow.Scenarios[0];
        Assert.Equal(new Dictionary<string, double> { ["gabriel-attal"] = 12, ["marine-le-pen"] = 35 }, s1.Results);
        Assert.Equal("< 0,5 %", s1.Others["Nathalie Arthaud"]);
        Assert.Equal("4 %", s1.Others["David Lisnard"]);
        Assert.Equal(new Dictionary<string, double> { ["nathalie-arthaud"] = 1, ["marine-le-pen"] = 37 }, ow.Scenarios[1].Results);

        var ifop = parsed.FirstRound[1];
        Assert.Equal((new DateOnly(2026, 9, 28), new DateOnly(2026, 10, 2)), (ifop.Start, ifop.End));
        Assert.Equal(36, ifop.Scenarios.Single().Results["marine-le-pen"]); // note <ref> ignorée
        Assert.Equal("3 %", ifop.Scenarios.Single().Others["David Lisnard"]);
    }

    [Fact]
    public void Parses_runoffs_of_tracked_candidates_only()
    {
        var r = Assert.Single(WikipediaPollParser.Parse(Wikitext, Candidates).Runoffs);
        Assert.Equal(("gabriel-attal", 44.0, "marine-le-pen", 56.0), (r.CandidateA, r.PercentA, r.CandidateB, r.PercentB));
        Assert.Equal(("Harris Interactive", 2004, new DateOnly(2026, 10, 8)), (r.Pollster, r.SampleSize, r.FieldworkEnd));
    }

    [Theory]
    [InlineData("{{Opdrts|13|14|Oct|2026|year}}", "2026-10-13", "2026-10-14")]
    [InlineData("{{Opdrts|31|2|Sep|2026|year}}", "2026-08-31", "2026-09-02")]
    [InlineData("{{Opdrts||11|October|2026|year}}", "2026-10-11", "2026-10-11")]
    [InlineData("{{Opdrts|28|3|Jan|2027|year}}", "2026-12-28", "2027-01-03")]
    [InlineData("{{Opdrts|28|Dec|3|Jan|2027|year}}", "2026-12-28", "2027-01-03")]
    public void Parses_fieldwork_dates(string template, string start, string end) =>
        Assert.Equal((DateOnly.Parse(start), DateOnly.Parse(end)), WikipediaPollParser.ParseDates(template));
}

public class PollMatcherTests
{
    [Theory]
    [InlineData("Ifop-Fiducial", "Ifop", true)]
    [InlineData("Harris Interactive", "Toluna Harris Interactive", true)]
    [InlineData("Elabe", "Ifop", false)]
    public void Matches_pollster_names(string a, string b, bool same) => Assert.Equal(same, PollMatcher.SamePollster(a, b));

    private static Poll Known(params (string Id, double Pct)[] results) => new()
    {
        Pollster = "Ifop", FieldworkEnd = new DateOnly(2026, 10, 14), Scenario = "S", SourceUrl = "https://x",
        Results = results.Select(r => new PollResult { CandidateId = r.Id, Percent = r.Pct }).ToList()
    };

    [Fact]
    public void Recognises_an_already_published_scenario()
    {
        var known = new[] { Known(("a", 35), ("b", 15), ("c", 12)) };
        ParsedPoll Parsed(params (string, double)[] r) => new("Ifop-Fiducial", new(2026, 10, 12), new(2026, 10, 14), 1000, "https://y",
            [new ParsedScenario(r.ToDictionary(x => x.Item1, x => x.Item2), new Dictionary<string, string>())]);

        var same = Parsed(("a", 35), ("b", 15.5), ("c", 12));
        var other = Parsed(("a", 35), ("b", 17), ("c", 12));
        Assert.True(PollMatcher.IsKnown(same, same.Scenarios[0], known));
        Assert.False(PollMatcher.IsKnown(other, other.Scenarios[0], known));
    }

    [Fact]
    public void Names_scenarios_by_what_distinguishes_them()
    {
        var names = new Dictionary<string, string> { ["a"] = "Gabriel Attal", ["p"] = "Édouard Philippe", ["l"] = "Marine Le Pen" };
        var none = new Dictionary<string, string>();
        var poll = new ParsedPoll("Ifop", default, default, 0, "",
        [
            new ParsedScenario(new Dictionary<string, double> { ["a"] = 10, ["l"] = 35 }, none),
            new ParsedScenario(new Dictionary<string, double> { ["p"] = 15, ["l"] = 35 }, none),
            new ParsedScenario(new Dictionary<string, double> { ["l"] = 36 }, none)
        ]);
        Assert.Equal(["Avec Attal", "Avec Philippe", "Scénario 3"], PollMatcher.ScenarioLabels(poll, names));
    }
}

public class CandidateRadarTests
{
    [Theory]
    [InlineData("David Lisnard se déclare candidat à la présidentielle.", new[] { "David Lisnard" })]
    [InlineData("Selon Gabriel Attal, la primaire n'aura pas lieu.", new[] { "Gabriel Attal" })]
    [InlineData("Marine Le Pen et Dominique de Villepin, candidats ?", new[] { "Marine Le Pen", "Dominique de Villepin" })]
    [InlineData("Le Monde révèle un sondage sur Bruno Retailleau.", new string[0])] // pas de candidature évoquée
    [InlineData("Présidentielle : le maire de Cannes candidat.", new string[0])] // pas de nom
    public void Finds_names_in_titles_about_a_candidacy(string title, string[] expected) =>
        Assert.Equal(expected, CandidateRadar.NamesNearCandidacy(title));

    [Fact]
    public void Uses_the_summary_as_a_signal_but_ignores_bylines_in_it()
    {
        // Cas réels (LCP) : le nom est dans le titre, le mot « candidat » et la signature dans le chapô.
        Assert.Equal(["David Lisnard"], CandidateRadar.NamesNearCandidacy(
            "Présidentielle 2027: derrière le phénomène des réseaux sociaux, qui est David Lisnard?",
            "Le maire de Cannes s'est déclaré candidat. Par Anne-Charlotte Dusseaulx"));
        Assert.Empty(CandidateRadar.NamesNearCandidacy(
            "Que disent les sondages ? Soizic BONVARLET répond", "La candidature de Raphaël Glucksmann…"));
    }
}

public class ReviewStoreTests : IDisposable
{
    private readonly TestNewsDb _db = new();

    private static ReviewItem Item(string key, string title = "T") => new() { Kind = ReviewKind.Runoff, Key = key, Title = title };

    [Fact]
    public async Task Upserts_pending_items_and_never_resurrects_dismissed_ones()
    {
        var store = new ReviewStore(_db);
        var changes = 0;
        store.Changed += () => changes++;

        Assert.True(await store.UpsertAsync(Item("k1")));
        Assert.False(await store.UpsertAsync(Item("k1", "Titre mis à jour")));
        var pending = Assert.Single(await store.GetAsync(ReviewStatus.Pending));
        Assert.Equal("Titre mis à jour", pending.Title);

        await store.DecideAsync(pending.Id, ReviewStatus.Dismissed);
        Assert.False(await store.UpsertAsync(Item("k1", "Encore")));
        Assert.Empty(await store.GetAsync(ReviewStatus.Pending));
        Assert.Equal("Titre mis à jour", Assert.Single(await store.GetAsync(ReviewStatus.Dismissed)).Title);
        Assert.Equal(3, changes);
    }

    [Fact]
    public async Task Merges_candidate_evidence_by_url()
    {
        var store = new ReviewStore(_db);
        var d = new DateTime(2026, 10, 16, 0, 0, 0, DateTimeKind.Utc);
        Assert.True(await store.AddCandidateSignalAsync("David Lisnard", [new("A", "https://a", "Le Monde", d), new("B", "https://b", "Libération", d)]));
        Assert.False(await store.AddCandidateSignalAsync("David LISNARD", [new("B", "https://b", "Libération", d), new("S", "https://s", "Ifop", d.AddDays(1))]));

        var item = Assert.Single(await store.GetAsync(ReviewStatus.Pending));
        Assert.Equal(3, item.Score);
        Assert.Equal("candidate:david-lisnard", item.Key);
        var evidence = JsonSerializer.Deserialize<List<Evidence>>(item.PayloadJson!, ReviewStore.Json)!;
        Assert.Equal("https://s", evidence[0].Url); // le plus récent d'abord
    }

    [Fact]
    public async Task Adds_new_tables_to_an_existing_database()
    {
        await using (var db = _db.CreateDbContext())
        {
            await db.Database.ExecuteSqlRawAsync("DROP TABLE ReviewItems");
            await db.EnsureSchemaAsync();
            await db.EnsureSchemaAsync(); // idempotent
        }
        Assert.True(await new ReviewStore(_db).UpsertAsync(Item("k")));
    }

    public void Dispose() => _db.Dispose();
}

public class ReferencePublisherTests : IDisposable
{
    private readonly TestDb _db = new();
    private readonly TestNewsDb _news = new();

    [Fact]
    public async Task Publishes_accepted_polls_and_proposals_once()
    {
        await _db.SeedAsync(TestDb.LoadSeedData(), TestDb.LoadPolls());
        var store = new ReviewStore(_news);
        var poll = new Poll
        {
            Pollster = "Elabe", FieldworkStart = new(2026, 10, 15), FieldworkEnd = new(2026, 10, 16), SampleSize = 1500,
            Scenario = "Scénario unique", SourceUrl = "https://elabe.example",
            Results = [new() { CandidateId = "marine-le-pen", Percent = 34 }, new() { CandidateId = "gabriel-attal", Percent = 12 },
                       new() { CandidateId = "jean-luc-melenchon", Percent = 14 }, new() { CandidateId = "inconnu", Percent = 3 }]
        };
        var proposal = new Proposal { CandidateId = "gabriel-attal", Theme = "Le pouvoir d'achat", Title = "Nouvelle mesure test", SourceUrl = "https://attal.example" };
        await store.UpsertAsync(new ReviewItem { Kind = ReviewKind.Poll, Key = "p", Title = "p", PayloadJson = JsonSerializer.Serialize(new[] { poll }, ReviewStore.Json) });
        await store.UpsertAsync(new ReviewItem { Kind = ReviewKind.Proposal, Key = "q", Title = "q", PayloadJson = JsonSerializer.Serialize(proposal, ReviewStore.Json) });
        foreach (var item in await store.GetAsync(ReviewStatus.Pending)) await store.DecideAsync(item.Id, ReviewStatus.Accepted);

        await using var db = _db.CreateDbContext();
        var pollsBefore = await db.Polls.CountAsync();
        Assert.Equal(2, await ReferencePublisher.ApplyAcceptedAsync(db, _news));
        Assert.Equal(0, await ReferencePublisher.ApplyAcceptedAsync(db, _news)); // déjà présents : pas de doublon

        var published = await db.Polls.Include(p => p.Results).SingleAsync(p => p.Pollster == "Elabe");
        Assert.Equal(pollsBefore + 1, await db.Polls.CountAsync());
        Assert.DoesNotContain(published.Results, r => r.CandidateId == "inconnu"); // candidat non suivi retiré
        Assert.True(await db.Proposals.AnyAsync(p => p.CandidateId == "gabriel-attal" && p.Title == "Nouvelle mesure test"));
    }

    public void Dispose()
    {
        _db.Dispose();
        _news.Dispose();
    }
}

public class ProgramWatchTests
{
    [Fact]
    public void Extracts_passages_and_ignores_scripts_menus_and_short_lines()
    {
        const string html = """
            <html><head><title>Programme</title><script>var x = "Une très longue chaîne de script qui ne doit pas apparaître";</script></head>
            <body><nav><a href="/">Accueil du site et menu principal de navigation</a></nav>
            <h1>Projet</h1>
            <p>Nous porterons le SMIC à 1&nbsp;600 euros nets dès la première année du quinquennat.</p>
            <ul><li>Retraite à 62 ans pour toutes les personnes ayant commencé à travailler tôt.</li></ul>
            <footer>Mentions légales, politique de confidentialité et gestion des cookies</footer></body></html>
            """;
        Assert.Equal(
            ["Nous porterons le SMIC à 1 600 euros nets dès la première année du quinquennat.",
             "Retraite à 62 ans pour toutes les personnes ayant commencé à travailler tôt."],
            ProgramText.Extract(html));
    }

    [Fact]
    public void Keeps_only_suggestions_quoted_verbatim_from_added_passages()
    {
        string[] added = ["Nous porterons le SMIC à 1 600 euros nets dès la première année du quinquennat."];
        const string answer = """
            Voici : ```json
            {"proposals":[
              {"theme":"le pouvoir d'achat","title":"SMIC à 1 600 € nets","description":"d","quote":"porterons le SMIC à 1 600 euros nets"},
              {"theme":"Le pouvoir d'achat","title":"Inventée","quote":"baisserons la TVA sur tous les produits"},
              {"theme":"Thème inconnu","title":"Hors liste","quote":"porterons le SMIC à 1 600 euros nets"}
            ]}
            ```
            """;
        var s = Assert.Single(ProposalSuggester.Parse(answer, ["Le pouvoir d'achat", "La santé"], added));
        Assert.Equal(("Le pouvoir d'achat", "SMIC à 1 600 € nets"), (s.Theme, s.Title)); // enjeu recopié depuis la liste
    }
}

public class DailyBriefTests : IDisposable
{
    private readonly TestNewsDb _db = new();

    private sealed class ClaudeHandler(string text) : HttpMessageHandler
    {
        public HttpRequestMessage? Request { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Request = request;
            var body = JsonSerializer.Serialize(new { content = new[] { new { type = "text", text } } });
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body) });
        }
    }

    private static NewsItem N(int i) => new()
    {
        Url = $"https://m.example/{i}", Title = $"Titre {i}", Source = i % 2 == 0 ? "Le Monde" : "Libération",
        PublishedUtc = DateTime.UtcNow.AddHours(-i), FetchedUtc = DateTime.UtcNow
    };

    [Fact]
    public void Drops_points_without_valid_sources()
    {
        var items = new[] { N(1), N(2) };
        var points = DailyBriefService.ParseResponse(
            """{"points":[{"text":"Fait A","sources":[1,1,2]},{"text":"Fait B","sources":[7]},{"text":" ","sources":[1]}]}""", items);
        var p = Assert.Single(points);
        Assert.Equal(["https://m.example/1", "https://m.example/2"], p.Sources.Select(s => s.Url));
    }

    [Fact]
    public async Task Generates_and_stores_the_daily_brief_once_per_day()
    {
        var news = new NewsStore(_db);
        await news.AddNewAsync(Enumerable.Range(1, 4).Select(N));
        var handler = new ClaudeHandler("""{"points":[{"text":"Fait marquant","sources":[2]}]}""");
        var claude = new ClaudeClient(new HttpClient(handler), Options.Create(new AnthropicOptions { ApiKey = "test-key", Model = "m" }));
        var service = new DailyBriefService(_db, news, claude);
        var day = new DateOnly(2026, 10, 17);

        Assert.StartsWith("Point du 17/10 rédigé", await service.GenerateAsync(day, force: false, CancellationToken.None));
        Assert.Equal("test-key", handler.Request!.Headers.GetValues("x-api-key").Single());
        Assert.StartsWith("Point du 17/10 déjà rédigé", await service.GenerateAsync(day, force: false, CancellationToken.None));

        var brief = (await service.GetLatestAsync())!;
        Assert.Equal(4, brief.ArticleCount);
        Assert.Equal("https://m.example/2", DailyBriefService.Points(brief).Single().Sources.Single().Url);
    }

    [Fact]
    public async Task Is_disabled_without_api_key()
    {
        var claude = new ClaudeClient(new HttpClient(), Options.Create(new AnthropicOptions()));
        var service = new DailyBriefService(_db, new NewsStore(_db), claude);
        Assert.StartsWith("Désactivé", await service.GenerateAsync(new DateOnly(2026, 10, 17), false, CancellationToken.None));
    }

    [Fact]
    public void Schedules_the_brief_at_the_configured_paris_hour()
    {
        var job = new BriefJob(null!, Options.Create(new WatchOptions { BriefHour = 19 }));
        var now = new DateTime(2026, 10, 17, 10, 0, 0, DateTimeKind.Utc); // 12 h à Paris (UTC+2)
        var slot = new DateTime(2026, 10, 17, 17, 0, 0, DateTimeKind.Utc); // 19 h à Paris

        Assert.Equal(slot, job.NextRunUtc(null, now));
        Assert.Equal(slot, job.NextRunUtc(slot.AddDays(-1), now));
        Assert.Equal(slot.AddDays(1), job.NextRunUtc(slot.AddMinutes(5), now));
    }

    public void Dispose() => _db.Dispose();
}
