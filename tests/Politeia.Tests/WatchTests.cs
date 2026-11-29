using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Politeia.Web.Models;
using Politeia.Web.Services;
using Politeia.Web.Services.News;
using Politeia.Web.Services.Watch;

namespace Politeia.Tests;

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
    public void Recognises_a_published_scenario_despite_a_one_point_typo()
    {
        var known = new[] { Known(("a", 34), ("b", 19), ("c", 2.5), ("d", 1.5), ("e", 0)) };
        ParsedPoll Parsed(params (string, double)[] r) => new("Ifop", new(2026, 10, 12), new(2026, 10, 14), 1000, "https://y",
            [new ParsedScenario(r.ToDictionary(x => x.Item1, x => x.Item2), new Dictionary<string, string>())]);

        var typo = Parsed(("a", 34), ("b", 19), ("c", 2.5), ("d", 2.5));
        var otherCandidate = Parsed(("a", 34), ("b", 18), ("c", 2.5), ("f", 9));
        Assert.True(PollMatcher.IsKnown(typo, typo.Scenarios[0], known));
        Assert.False(PollMatcher.IsKnown(otherCandidate, otherCandidate.Scenarios[0], known));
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

public class WikipediaCandidacyParserTests
{
    // Extrait réel (novembre 2026) de « Candidatures à l'élection présidentielle française de 2027 », abrégé.
    private const string Wikitext = """
        == Candidats déclarés ==
        {| class="wikitable sortable sticky-header" width="100%" style="text-align:center"
        ! colspan="3" width="30%" scope="col" | Candidat (nom et âge)<br>Parti politique
        ! width="25%" scope="col" | Fonction(s) politique(s) lors de la campagne
        |-
        ! {{TriNom|Delphine|Batho}}<br>({{Âge|23|3|1973|18|04|2027}})<br>[[Génération écologie]]
        | [[Fichier:Delphine_Batho_(cropped-2).png|80px|Delphine Batho]]
        | {{Infobox Parti politique français/couleurs|GE}} |
        |
        * Présidente de [[Génération écologie]] <small>(depuis 2018)</small>
        * [[Député français|Députée]] de la {{Circonscription fr|2|Deux-Sèvres}} <small>(depuis 2013)</small>
        |[[Fichier:Delphine Batho - L'espérance (2027).svg|sans_cadre|150x150px]]<br>''L'espérance''
        |
        * [[Député français|Députée]] de la {{Circonscription fr|2|Deux-Sèvres}} <small>(2007-2012)</small>
        ----
        Le {{date|25 novembre 2025}}, elle annonce sa candidature à la présidentielle de 2027 « pour reconstruire une écologie capable de gouverner »<ref>{{Lien web |titre=Delphine Batho : « Je suis candidate » |url=https://example.org}}</ref>. Elle précise ensuite son projet.
        |-
        !{{TriNom|Bernard|Cazeneuve}}<br>({{Âge|2|6|1963|18|04|2027}})<br>[[La Convention]]
        |[[Fichier:Bernard Cazeneuve, (42399145362) (cropped).jpg|80px|Bernard Cazeneuve]]
        | {{Infobox Parti politique français/couleurs|DVG}} |
        |''Aucune''
        |''Tenir la promesse de la France''
        |
        * [[Premier ministre français|Premier ministre]] <small>(2016-2017)</small>
        ----
        Le {{Date|16 juillet 2026}}, il annonce sa candidature sans passer par la primaire mais par {{Citation|un contrat qui [l]e lie aux Français}}.
        |-
        !{{TriNom|Selma|Labib|nolink=oui}}<br>({{Âge|25|08|1995|18|04|2027}})<br>[[Nouveau Parti anticapitaliste|NPA – Révolutionnaires]]
        |[[Fichier:Silver - replace this image female.svg|80px]]
        |{{Infobox Parti politique français/couleurs|NPA}}|
        |
        * Porte-parole du [[Nouveau Parti anticapitaliste|NPA – Révolutionnaires]]
        |[[Fichier:Logo-Selma Labib-2027.png|sans_cadre|187x187px]]
        |Le NPA-R annonce sa candidature le {{date|17|06|2026}}.
        |-
        ! {{TriNom|Marine|Le Pen}}<br>({{Âge|5|8|1968|18|04|2027}})<br>[[Rassemblement national]]{{note|groupe=alpha|texte=Candidature soutenue par :
        * l'[[Union des droites pour la République]]}}
        | [[Fichier:Marine Le Pen (2022).jpg|80px]]
        |}

        == Candidats pressentis ==
        {| class="wikitable"
        |-
        ![[Jean-Noël Barrot]]
        |}
        """;

    [Fact]
    public void Reads_the_declared_candidates_table_only()
    {
        var parsed = WikipediaCandidacyParser.Parse(Wikitext);
        Assert.Equal(["Delphine Batho", "Bernard Cazeneuve", "Selma Labib", "Marine Le Pen"], parsed.Select(p => p.Name));

        var batho = parsed[0];
        Assert.Equal("Génération écologie", batho.Party);
        Assert.Equal("Présidente de Génération écologie (depuis 2018)", batho.Function);
        Assert.Equal("Le 25 novembre 2025, elle annonce sa candidature à la présidentielle de 2027 « pour reconstruire une écologie capable de gouverner ».",
            batho.Announcement); // référence retirée, première phrase seulement
        Assert.Equal("Delphine_Batho_(cropped-2).png", batho.PhotoFile);

        var cazeneuve = parsed[1];
        Assert.Null(cazeneuve.Function); // « Aucune » : pas de fonction en cours
        Assert.Equal("Le 16 juillet 2026, il annonce sa candidature sans passer par la primaire mais par « un contrat qui [l]e lie aux Français ».",
            cazeneuve.Announcement);

        var labib = parsed[2];
        Assert.Equal("NPA – Révolutionnaires", labib.Party);
        Assert.Null(labib.PhotoFile); // image de remplacement ignorée
        Assert.Equal("Le NPA-R annonce sa candidature le 17 juin 2026.", labib.Announcement);

        Assert.Equal("Rassemblement national", parsed[3].Party); // note de soutien ignorée
    }

    [Fact]
    public void Builds_an_unverified_card_with_the_orientation_of_a_known_party()
    {
        var known = new[] { new Candidate { Id = "x", Name = "X", Party = "Rassemblement national", Orientation = PoliticalOrientation.FarRight } };
        var parsed = WikipediaCandidacyParser.Parse(Wikitext);

        var lePen = WikipediaCandidacyParser.ToCandidate(parsed[3], known);
        Assert.Equal("marine-le-pen", lePen.Id);
        Assert.Equal(PoliticalOrientation.FarRight, lePen.Orientation);
        Assert.False(lePen.Verified);
        Assert.Equal(CandidacyStatus.Declared, lePen.Status);
        Assert.Equal("https://fr.wikipedia.org/wiki/Special:FilePath/Marine_Le_Pen_%282022%29.jpg?width=330", lePen.PhotoUrl);
        Assert.Equal("https://fr.wikipedia.org/wiki/Fichier:Marine_Le_Pen_%282022%29.jpg", lePen.PhotoCreditUrl);

        var batho = WikipediaCandidacyParser.ToCandidate(parsed[0], known);
        Assert.Equal(PoliticalOrientation.Other, batho.Orientation); // parti inconnu : à préciser
        Assert.StartsWith("Présidente de Génération écologie (depuis 2018). Le 25 novembre 2025", batho.Summary);
        Assert.Null(WikipediaCandidacyParser.ToCandidate(parsed[2], known).PhotoUrl);
    }

    [Fact]
    public void Prefers_the_announcement_to_past_candidacies()
    {
        var p = Assert.Single(WikipediaCandidacyParser.Parse("""
            == Candidats déclarés ==
            {|
            |-
            ! {{TriNom|François|Asselineau}}<br>({{Âge|14|09|1957|18|04|2027}})<br>[[Union populaire républicaine (2007)|Union populaire républicaine]]
            | [[Fichier:François ASSELINEAU.jpg|80px|François Asselineau]]
            | {{Infobox Parti politique français/couleurs|UPR}} |
            |
            * Président de l'[[Union populaire républicaine (2007)|Union populaire républicaine]] <small>(depuis 2007)</small>
            |''La France retrouvée''
            |
            Il annonce vouloir se présenter de nouveau en 2027 le {{date|01|09|2023}}.
            ----
            Candidat à l'élection présidentielle en [[Élection présidentielle française de 2017|2017]] <small>({{9e}} - 0,92 %)</small>.
            |}
            """));
        Assert.Equal("Union populaire républicaine", p.Party);
        Assert.Equal("Il annonce vouloir se présenter de nouveau en 2027 le 1er septembre 2023.", p.Announcement);
    }

    [Fact]
    public void Finds_nothing_when_the_section_is_missing() =>
        Assert.Empty(WikipediaCandidacyParser.Parse("== Autre section ==\n{|\n|-\n! {{TriNom|A|B}}\n|}"));
}

public class CardCheckTests
{
    // Structure réelle de la page (novembre 2026) : en-têtes TriNom ou lien simple, pressentis, retraits en liste.
    private const string Wikitext = """
        == Candidats déclarés ==
        {|
        |-
        ! {{TriNom|Marine|Le Pen}}<br>({{Âge|5|8|1968|18|04|2027}})<br>[[Rassemblement national]]
        | [[Fichier:Marine Le Pen (2022).jpg|80px]]
        |-
        ![[Raphaël Glucksmann]]<br>({{Âge|15|10|1979|18|04|2027}})<br>[[Place publique (parti politique)|Place publique]]{{note|groupe=alpha|texte=Candidature soutenue par :
        * le [[Parti socialiste (France)|PS]]}}
        |[[Fichier:Glucksmann.jpg|120x120px|Raphaël Glucksmann]]
        |}

        == Candidats pressentis ==
        {|
        |-
        ![[Bernard Cazeneuve]]{{,}}{{,}}<br>({{Âge|2|6|1963|18|04|2027}})<br>[[La Convention]]
        |[[Fichier:Bernard Cazeneuve.jpg|80px|Bernard Cazeneuve]]
        |}

        == Élection primaire ==
        == Candidatures retirées ==
        * [[Clémentine Autain]] ([[L'Après]]), députée de la {{Circonscription fr|11|Seine-Saint-Denis}}.

        == Candidats pressentis ayant décliné ==
        === Centre ===
        * [[François Bayrou]] ([[Mouvement démocrate (France)|MoDem]])
        == Notes et références ==
        """;

    private static Candidate C(string name, string party, CandidacyStatus status = CandidacyStatus.Declared) =>
        new() { Id = TextKey.Normalize(name), Name = name, Party = party, Status = status };

    [Fact]
    public void Reads_both_header_formats_and_the_other_sections()
    {
        Assert.Equal(["Marine Le Pen", "Raphaël Glucksmann"], WikipediaCandidacyParser.Parse(Wikitext).Select(p => p.Name));
        Assert.Equal("Place publique", WikipediaCandidacyParser.Parse(Wikitext)[1].Party);
        var cazeneuve = Assert.Single(WikipediaCandidacyParser.Parse(Wikitext, WikipediaCandidacyParser.Potential));
        Assert.Equal(("Bernard Cazeneuve", "La Convention"), (cazeneuve.Name, cazeneuve.Party));
        Assert.Equal(["Clémentine Autain"], WikipediaCandidacyParser.ListedNames(Wikitext, WikipediaCandidacyParser.Withdrawn));
        Assert.Equal(["François Bayrou"], WikipediaCandidacyParser.ListedNames(Wikitext, WikipediaCandidacyParser.Declined));
    }

    [Fact]
    public void Flags_status_and_party_differences_with_wikipedia()
    {
        var issues = CardCheck.CompareWithWikipedia([
            C("Marine Le Pen", "Rassemblement national"),           // conforme
            C("Raphaël Glucksmann", "Nouvelle Donne"),              // parti différent
            C("Bernard Cazeneuve", "La Convention"),                // déclaré ici, pressenti là-bas
            C("Clémentine Autain", "L'Après"),                      // retirée
            C("François Bayrou", "MoDem", CandidacyStatus.Potential), // a décliné
            C("Inconnu Total", "Aucun")
        ], Wikitext).ToList();

        Assert.Equal([
            ("raphael-glucksmann", "party"), ("bernard-cazeneuve", "status"), ("clementine-autain", "status"),
            ("francois-bayrou", "status"), ("inconnu-total", "status")
        ], issues.Select(i => (i.CandidateId, i.Code)));
        Assert.Equal("Fiche : « Nouvelle Donne » ; Wikipédia : « Place publique ».", issues[0].Detail);
        Assert.Equal("Bernard Cazeneuve : classé parmi les pressentis", issues[1].Title);
    }

    [Fact]
    public void Treats_the_various_no_party_labels_as_the_same()
    {
        const string page = """
            == Candidats déclarés ==
            {|
            |-
            ![[Natacha Polony]]<br>({{Âge|15|04|1975|18|04|2027}})<br>[[Indépendant (politique)|Sans étiquette]]
            |}
            """;
        Assert.Empty(CardCheck.CompareWithWikipedia([C("Natacha Polony", "Sans parti (revue L'Audace !)")], page));
    }

    [Fact]
    public async Task Daily_job_reopens_issues_marked_corrected_and_resolves_fixed_ones()
    {
        using var db = new TestDb();
        using var news = new TestNewsDb();
        var store = new ReviewStore(news);
        var http = new StubHttpFactory(new StatusHandler(_ => HttpStatusCode.OK, Wikitext));
        var job = new CardCheckJob(http, new CandidateRepository(db), store, Options.Create(new WatchOptions()));

        await db.SeedAsync([C("Bernard Cazeneuve", "La Convention")]); // déclaré ici, pressenti sur Wikipédia
        await job.RunAsync(CancellationToken.None);
        var issue = Assert.Single(await store.GetAsync(ReviewStatus.Pending));
        Assert.Equal(ReviewKind.Card, issue.Kind);

        await store.DecideAsync(issue.Id, ReviewStatus.Accepted); // « Corrigé »… sans corriger la fiche
        await job.RunAsync(CancellationToken.None);
        Assert.Equal(issue.Id, Assert.Single(await store.GetAsync(ReviewStatus.Pending)).Id);

        await db.SeedAsync([C("Bernard Cazeneuve", "La Convention", CandidacyStatus.Potential)]); // fiche corrigée
        Assert.EndsWith("1 résolu(s).", await job.RunAsync(CancellationToken.None));
        Assert.Empty(await store.GetAsync(ReviewStatus.Pending));
    }

    private sealed class StubHttpFactory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
    }

    [Fact]
    public void Refuses_to_compare_when_the_declared_table_is_missing() =>
        Assert.Throws<InvalidOperationException>(() => CardCheck.CompareWithWikipedia([C("A B", "P")], "== Autre ==").ToList());

    [Fact]
    public void Lists_each_link_once_per_card()
    {
        var c = new Candidate
        {
            Id = "a", Name = "A", Party = "P", ProgramUrl = "https://a.example/programme", PhotoUrl = "https://img.example/a.jpg",
            Proposals = [
                new() { Theme = "T", Title = "1", SourceUrl = "https://a.example/programme" },
                new() { Theme = "T", Title = "2", SourceUrl = "https://a.example/pdf" },
                new() { Theme = "T", Title = "3", SourceUrl = "https://a.example/pdf#page=3" }, // même document
                new() { Theme = "T", Title = "4", SourceUrl = "https://a.example/pdf#page=9" }]
        };
        Assert.Equal([
            ("https://a.example/programme", "programme, source d'une proposition"),
            ("https://img.example/a.jpg", "photo"),
            ("https://a.example/pdf", "source de 3 propositions")
        ], CardCheck.Links([c]).Select(l => (l.Url, l.Role)));
    }

    /// <summary>Répond par un code donné ; renvoie <paramref name="body"/> pour la page Wikipédia.</summary>
    private sealed class StatusHandler(Func<HttpRequestMessage, HttpStatusCode> status, string body = "") : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct) =>
            Task.FromResult(new HttpResponseMessage(status(request)) { Content = new StringContent(body) });
    }

    [Theory]
    [InlineData(HttpStatusCode.OK, HttpStatusCode.OK, false, false)]
    [InlineData(HttpStatusCode.MethodNotAllowed, HttpStatusCode.OK, false, false)] // HEAD refusé, GET accepté
    [InlineData(HttpStatusCode.NotFound, HttpStatusCode.OK, true, false)]          // 404 : mort, sans second essai
    [InlineData(HttpStatusCode.Gone, HttpStatusCode.Gone, true, false)]
    [InlineData(HttpStatusCode.Forbidden, HttpStatusCode.Forbidden, false, true)]  // anti-robots : non concluant
    [InlineData(HttpStatusCode.ServiceUnavailable, HttpStatusCode.ServiceUnavailable, false, true)]
    public async Task Classifies_links(HttpStatusCode head, HttpStatusCode get, bool broken, bool inconclusive)
    {
        using var client = new HttpClient(new StatusHandler(r => r.Method == HttpMethod.Head ? head : get));
        var state = await CardCheck.ProbeAsync(client, "https://site.example/page", CancellationToken.None);
        Assert.Equal((broken, inconclusive), (state.Broken, state.Inconclusive));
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
            Pollster = "Institut Exemple", FieldworkStart = new(2026, 12, 1), FieldworkEnd = new(2026, 12, 2), SampleSize = 1500,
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

        var published = await db.Polls.Include(p => p.Results).SingleAsync(p => p.Pollster == "Institut Exemple");
        Assert.Equal(pollsBefore + 1, await db.Polls.CountAsync());
        Assert.DoesNotContain(published.Results, r => r.CandidateId == "inconnu"); // candidat non suivi retiré
        Assert.True(await db.Proposals.AnyAsync(p => p.CandidateId == "gabriel-attal" && p.Title == "Nouvelle mesure test"));
    }

    [Fact]
    public async Task Publishes_an_accepted_candidacy_before_the_polls_that_test_it()
    {
        await _db.SeedAsync(TestDb.LoadSeedData());
        var store = new ReviewStore(_news);
        var candidate = new Candidate { Id = "jeanne-exemple", Name = "Jeanne Exemple", Party = "Parti exemple", Status = CandidacyStatus.Declared };
        var poll = new Poll
        {
            Pollster = "Institut Exemple", FieldworkStart = new(2026, 12, 1), FieldworkEnd = new(2026, 12, 2), SampleSize = 1000,
            Scenario = "Avec Exemple", SourceUrl = "https://ifop.example",
            Results = [new() { CandidateId = "marine-le-pen", Percent = 33 }, new() { CandidateId = "jean-luc-melenchon", Percent = 12 },
                       new() { CandidateId = "jeanne-exemple", Percent = 6 }]
        };
        // Sondage validé avant le candidat : il doit quand même garder le résultat de la candidate.
        await store.UpsertAsync(new ReviewItem { Kind = ReviewKind.Poll, Key = "p", Title = "p", PayloadJson = JsonSerializer.Serialize(new[] { poll }, ReviewStore.Json) });
        await store.UpsertAsync(new ReviewItem { Kind = ReviewKind.Candidacy, Key = "candidacy:jeanne-exemple", Title = "c", PayloadJson = JsonSerializer.Serialize(candidate, ReviewStore.Json) });
        foreach (var item in (await store.GetAsync(ReviewStatus.Pending)).OrderBy(i => i.Kind)) await store.DecideAsync(item.Id, ReviewStatus.Accepted);

        await using var db = _db.CreateDbContext();
        Assert.Equal(2, await ReferencePublisher.ApplyAcceptedAsync(db, _news));
        Assert.Equal(0, await ReferencePublisher.ApplyAcceptedAsync(db, _news));

        var exemple = await db.Candidates.SingleAsync(c => c.Id == "jeanne-exemple");
        Assert.False(exemple.Verified);
        var published = await db.Polls.Include(p => p.Results).SingleAsync(p => p.Pollster == "Institut Exemple" && p.Scenario == "Avec Exemple");
        Assert.Contains(published.Results, r => r.CandidateId == "jeanne-exemple");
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
