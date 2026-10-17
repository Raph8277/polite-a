using System.Net;
using System.Xml.Linq;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Politikus.Web.Models;
using Politikus.Web.Services;
using Politikus.Web.Services.News;

namespace Politikus.Tests;

public class FeedReaderTests
{
    private const string Rss = """
        <?xml version="1.0" encoding="UTF-8"?>
        <rss version="2.0"><channel><title>Test</title>
          <item>
            <title><![CDATA[Présidentielle 2027 : <b>Gabriel Attal</b> en meeting]]></title>
            <link>https://media.example/articles/1</link>
            <description><![CDATA[<p>Le candidat &amp; ses soutiens… <img src="x.jpg"/></p>]]></description>
            <pubDate>Fri, 16 Oct 2026 18:30:00 +0200</pubDate>
          </item>
          <item>
            <title>Sans lien explicite</title>
            <guid isPermaLink="true">https://media.example/articles/2</guid>
            <pubDate>Fri, 16 Oct 2026 08:00:00 GMT</pubDate>
          </item>
          <item><title>Lien invalide</title><link>javascript:alert(1)</link></item>
          <item><title></title><link>https://media.example/vide</link></item>
        </channel></rss>
        """;

    private const string Atom = """
        <feed xmlns="http://www.w3.org/2005/Atom">
          <entry>
            <title>Marine Le Pen présente son projet</title>
            <link rel="alternate" href="https://atom.example/a"/>
            <summary>Résumé</summary>
            <published>2026-10-15T09:15:00Z</published>
          </entry>
        </feed>
        """;

    [Fact]
    public void Parses_rss_items_cleaning_html_and_dates()
    {
        var entries = FeedReader.Parse(XDocument.Parse(Rss)).ToList();

        Assert.Equal(2, entries.Count); // lien invalide et titre vide ignorés
        Assert.Equal("Présidentielle 2027 : Gabriel Attal en meeting", entries[0].Title);
        Assert.Equal("Le candidat & ses soutiens…", entries[0].Summary);
        Assert.Equal(new DateTime(2026, 10, 16, 16, 30, 0, DateTimeKind.Utc), entries[0].PublishedUtc);
        Assert.Equal("https://media.example/articles/2", entries[1].Url); // repli sur le guid
        Assert.Equal(new DateTime(2026, 10, 16, 8, 0, 0, DateTimeKind.Utc), entries[1].PublishedUtc);
    }

    [Fact]
    public void Parses_atom_entries()
    {
        var e = FeedReader.Parse(XDocument.Parse(Atom)).Single();
        Assert.Equal("https://atom.example/a", e.Url);
        Assert.Equal(new DateTime(2026, 10, 15, 9, 15, 0, DateTimeKind.Utc), e.PublishedUtc);
    }

    [Fact]
    public void Truncates_long_summaries_on_a_word_boundary()
    {
        var text = string.Join(' ', Enumerable.Repeat("mot", 200));
        var t = FeedReader.Truncate(text, 50)!;
        Assert.True(t.Length <= 51);
        Assert.EndsWith("…", t);
        Assert.DoesNotContain("mo…", t);
    }
}

public class NewsTaggerTests
{
    private static readonly NewsTagger Tagger = new(
        [
            new Candidate { Id = "philippe", Name = "Édouard Philippe", Party = "P" },
            new Candidate { Id = "lepen", Name = "Marine Le Pen", Party = "P" },
            new Candidate { Id = "melenchon", Name = "Jean-Luc Mélenchon", Party = "P" },
            new Candidate { Id = "attal", Name = "Gabriel Attal", Party = "P" }
        ],
        ["Philippe"], ["présidentielle"]);

    [Theory]
    [InlineData("Édouard Philippe lance sa campagne", new[] { "philippe" })]
    [InlineData("Le prince Philippe en visite", new string[0])] // nom ambigu sans prénom
    [InlineData("Le Pen et Mélenchon face à face", new[] { "lepen", "melenchon" })]
    [InlineData("MELENCHON sans accent ni casse", new[] { "melenchon" })]
    [InlineData("Attalisme : un néologisme", new string[0])] // mot entier uniquement
    [InlineData("Gabriel Attal, Marine Le Pen", new[] { "lepen", "attal" })]
    public void Detects_candidates(string text, string[] expected) =>
        Assert.Equal(expected.Order(), Tagger.CandidatesIn(text).Order());

    [Fact]
    public void Keeps_campaign_articles_without_candidates_and_drops_the_rest()
    {
        Assert.True(Tagger.IsRelevant("Sondage : la présidentielle se resserre", []));
        Assert.False(Tagger.IsRelevant("Budget : le Sénat adopte le texte", []));
    }
}

/// <summary>Base d'actualités SQLite en mémoire.</summary>
public sealed class TestNewsDb : IDbContextFactory<NewsDbContext>, IDisposable
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly DbContextOptions<NewsDbContext> _options;

    public TestNewsDb()
    {
        _connection.Open();
        _options = new DbContextOptionsBuilder<NewsDbContext>().UseSqlite(_connection).Options;
        using var db = CreateDbContext();
        db.Database.EnsureCreated();
    }

    public NewsDbContext CreateDbContext() => new(_options);
    public void Dispose() => _connection.Dispose();
}

public class NewsStoreTests : IDisposable
{
    private readonly TestNewsDb _db = new();

    private static NewsItem N(string url, DateTime published, params string[] candidates) => new()
    {
        Url = url, Title = $"Titre {url}", Source = "Média", PublishedUtc = published, FetchedUtc = published,
        CandidateIds = candidates.ToList()
    };

    [Fact]
    public async Task Adds_only_new_urls_and_returns_latest_first()
    {
        var store = new NewsStore(_db);
        var d = new DateTime(2026, 10, 16, 12, 0, 0, DateTimeKind.Utc);

        Assert.Equal(2, await store.AddNewAsync([N("a", d), N("b", d.AddHours(1)), N("a", d)]));
        Assert.Equal(1, await store.AddNewAsync([N("b", d), N("c", d.AddHours(2))]));

        Assert.Equal(["c", "b", "a"], (await store.GetLatestAsync(10)).Select(i => i.Url));
    }

    [Fact]
    public async Task Filters_by_candidate_and_prunes_old_items()
    {
        var store = new NewsStore(_db);
        var d = new DateTime(2026, 10, 16, 12, 0, 0, DateTimeKind.Utc);
        await store.AddNewAsync([N("a", d, "attal", "lepen"), N("b", d, "lepen"), N("old", d.AddDays(-90), "attal")]);

        Assert.Equal(["a", "old"], (await store.GetLatestAsync(10, candidateId: "attal")).Select(i => i.Url));
        Assert.Equal(1, await store.PruneAsync(d.AddDays(-60)));
        Assert.Equal(["a"], (await store.GetLatestAsync(10, candidateId: "attal")).Select(i => i.Url));
    }

    public void Dispose() => _db.Dispose();
}

public class NewsUpdaterTests : IDisposable
{
    private readonly TestNewsDb _db = new();

    private sealed class FakeHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public List<HttpRequestMessage> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Requests.Add(request);
            return Task.FromResult(respond(request));
        }
    }

    private sealed class FakeRepo : ICandidateRepository
    {
        private static readonly Candidate[] All = [new() { Id = "attal", Name = "Gabriel Attal", Party = "P" }];
        public Task<IReadOnlyList<Candidate>> GetAllAsync() => Task.FromResult<IReadOnlyList<Candidate>>(All);
        public Task<IReadOnlyList<string>> GetThemesAsync() => Task.FromResult<IReadOnlyList<string>>([]);
        public Task<Candidate?> GetByIdAsync(string id) => Task.FromResult(All.FirstOrDefault(c => c.Id == id));
        public Task<IReadOnlyList<Poll>> GetPollsAsync() => Task.FromResult<IReadOnlyList<Poll>>([]);
        public Task<IReadOnlyList<RunoffPoll>> GetRunoffsAsync() => Task.FromResult<IReadOnlyList<RunoffPoll>>([]);
    }

    private static string Rss(params string[] titles) =>
        "<rss><channel>" + string.Concat(titles.Select((t, i) =>
            $"<item><title>{t}</title><link>https://ok.example/{i}</link><pubDate>Fri, 16 Oct 2026 10:00:00 GMT</pubDate></item>")) +
        "</channel></rss>";

    [Fact]
    public async Task Runs_all_feeds_keeps_campaign_news_and_survives_a_failing_feed()
    {
        var body = Rss("Gabriel Attal en meeting", "La présidentielle s'accélère", "Météo : soleil");
        var handler = new FakeHandler(req =>
        {
            if (req.RequestUri!.Host == "down.example") return new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);
            if (req.Headers.IfNoneMatch.Count > 0) return new HttpResponseMessage(HttpStatusCode.NotModified);
            var ok = new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body) };
            ok.Headers.ETag = new System.Net.Http.Headers.EntityTagHeaderValue("\"v1\"");
            return ok;
        });
        var options = Options.Create(new NewsOptions
        {
            Keywords = ["présidentielle"],
            Feeds = [new() { Name = "OK", Url = "https://ok.example/rss" }, new() { Name = "Panne", Url = "https://down.example/rss" }]
        });
        var status = new NewsStatus();
        var store = new NewsStore(_db);
        var updater = new NewsUpdater(new FeedReader(new HttpClient(handler), new FeedValidatorCache()),
            store, new FakeRepo(), status, options, NullLogger<NewsUpdater>.Instance);
        var notified = new List<int>();
        status.Updated += notified.Add;

        Assert.Equal(2, await updater.RunOnceAsync(CancellationToken.None)); // « Météo » écarté

        var items = await store.GetLatestAsync(10);
        Assert.Contains(items, i => i.CandidateIds.SequenceEqual(["attal"]));
        Assert.NotNull(status.Feeds["Panne"].LastError);
        Assert.Null(status.Feeds["OK"].LastError);
        Assert.Equal(2, notified[^1]);
        Assert.NotNull(status.LastRunUtc);

        // Second passage : requête conditionnelle (ETag) → 304, aucun doublon.
        var firstReader = updater;
        Assert.Equal(0, await firstReader.RunOnceAsync(CancellationToken.None));
        Assert.True(status.Feeds["OK"].NotModified);
        Assert.Equal(2, (await store.GetLatestAsync(10)).Count);
    }

    public void Dispose() => _db.Dispose();
}
