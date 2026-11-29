using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Politeia.Web.Models;
using Politeia.Web.Services.Watch;

namespace Politeia.Tests;

public class IssueFillerTests
{
    private static readonly ProgramPage[] Pages =
    [
        new("https://exemple.fr/programme", ["Nous créerons 50 000 places de crèche d'ici 2030 dans tous les départements.", "Texte d'introduction sans mesure, assez long pour compter."]),
        new("https://exemple.fr/programme/sante", ["Nous recruterons 20 000 médecins généralistes dans les déserts médicaux.", "Un autre paragraphe de la page santé, sans engagement."])
    ];

    private static readonly string[] Missing = ["Le système de santé", "L'éducation et la formation"];

    [Fact]
    public void Keeps_only_requested_issues_with_a_verbatim_quote_and_cites_the_right_page()
    {
        const string answer = """
            Voici : {"proposals":[
              {"theme":"le système de santé","title":"20 000 médecins généralistes","quote":"recruterons 20 000 médecins généralistes dans les déserts","page":1},
              {"theme":"L'éducation et la formation","title":"Invention","quote":"Nous doublerons le salaire des enseignants dès 2027","page":1},
              {"theme":"La sécurité","title":"Hors liste","quote":"Nous créerons 50 000 places de crèche d'ici 2030","page":1},
              {"theme":"L'éducation et la formation","title":"50 000 places de crèche","quote":"Nous créerons 50 000 places de crèche d'ici 2030","page":1}
            ]}
            """;

        var found = IssueFiller.Parse(answer, Missing, Pages);

        Assert.Equal(2, found.Count);
        var sante = found[0];
        Assert.Equal("Le système de santé", sante.Proposal.Theme); // casse de la liste rétablie
        Assert.Equal("https://exemple.fr/programme/sante", sante.SourceUrl); // page corrigée : la citation est sur la 2e
        Assert.Equal("https://exemple.fr/programme", found[1].SourceUrl);
    }

    [Fact]
    public void Caps_proposals_per_issue_and_drops_duplicate_titles()
    {
        var quote = "Nous créerons 50 000 places de crèche d'ici 2030";
        var answer = "{\"proposals\":[" + string.Join(",", Enumerable.Range(0, 4).Select(i =>
            $"{{\"theme\":\"L'éducation et la formation\",\"title\":\"Mesure {(i == 1 ? 0 : i)}\",\"quote\":\"{quote}\",\"page\":1}}")) + "]}";

        var found = IssueFiller.Parse(answer, Missing, Pages);

        Assert.Equal(IssueFiller.MaxPerIssue, found.Count);
        Assert.Equal(["Mesure 0", "Mesure 2"], found.Select(f => f.Proposal.Title));
    }

    [Fact]
    public void Prompt_lists_missing_issues_and_numbered_pages()
    {
        var prompt = IssueFiller.BuildPrompt("Alice Alpha", Missing, Pages);

        Assert.Contains("Enjeux sans proposition : Le système de santé ; L'éducation et la formation", prompt);
        Assert.Contains("=== Page 2 : https://exemple.fr/programme/sante", prompt);
    }

    [Fact]
    public void Fingerprint_changes_with_the_pages_or_the_missing_issues()
    {
        var a = IssueFiller.Fingerprint(Missing, Pages);
        Assert.Equal(a, IssueFiller.Fingerprint(Missing.Reverse(), Pages));
        Assert.NotEqual(a, IssueFiller.Fingerprint(Missing.Take(1), Pages));
        Assert.NotEqual(a, IssueFiller.Fingerprint(Missing, Pages.Take(1)));
    }
}

public class ProgramLinksTests
{
    [Fact]
    public void Follows_program_subpages_of_the_same_site_only()
    {
        const string html = """
            <a href="/programme/sante">Santé</a>
            <a href="https://www.exemple.fr/programme/ecole/">École</a>
            <a href="/nos-priorites">Priorités</a>
            <a href="/mentions-legales">Mentions</a>
            <a href="/faire-un-don">Don</a>
            <a href="/actualites/meeting">Actu</a>
            <a href="https://autre-site.fr/programme">Ailleurs</a>
            <a href="/programme/livret.pdf">PDF</a>
            <a href="#haut">Haut</a>
            <a href="mailto:contact@exemple.fr">Mail</a>
            <a href="/programme/sante#chapitre">Doublon</a>
            """;

        var links = ProgramLinks.Select(html, new Uri("https://exemple.fr/programme/"), 10);

        Assert.Equal(3, links.Count);
        Assert.Contains("https://exemple.fr/programme/sante", links);
        Assert.Contains("https://www.exemple.fr/programme/ecole", links);
        Assert.Contains("https://exemple.fr/nos-priorites", links);
        Assert.StartsWith("https://", links[0]);
        Assert.Contains("/programme/", links[0]); // sous-pages du programme en premier
    }

    [Fact]
    public void Respects_the_page_budget() =>
        Assert.Single(ProgramLinks.Select("""<a href="/programme/a">a</a><a href="/programme/b">b</a>""", new Uri("https://x.fr/programme/"), 1));
}

public class ProposalIntakeTests : IDisposable
{
    private readonly TestDb _db = new();
    private readonly TestNewsDb _news = new();

    private ProposalIntake Intake(ReviewStore store, bool auto) =>
        new(store, new ReferencePublisher(_db), Options.Create(new WatchOptions { AutoPublishProposals = auto }));

    private static Candidate Attal => new() { Id = "gabriel-attal", Name = "Gabriel Attal", Party = "Renaissance" };

    [Fact]
    public async Task Publishes_at_once_marked_as_automatic_and_never_brings_back_a_retracted_one()
    {
        await _db.SeedAsync(TestDb.LoadSeedData());
        var store = new ReviewStore(_news);
        var intake = Intake(store, auto: true);

        Assert.True(await intake.SubmitAsync(Attal, "L'immigration", null, "Mesure automatique", "Contexte.",
            "Une citation suffisamment longue pour passer", "https://attal.example/programme", default));
        Assert.False(await intake.SubmitAsync(Attal, "L'immigration", null, "Mesure automatique", null,
            "Une citation suffisamment longue pour passer", "https://attal.example/programme", default));

        await using (var db = _db.CreateDbContext())
        {
            var p = await db.Proposals.SingleAsync(p => p.Title == "Mesure automatique");
            Assert.True(p.AutoExtracted);
            Assert.Equal("Une citation suffisamment longue pour passer", p.Quote);
        }
        var item = Assert.Single(await store.GetAsync(ReviewStatus.Accepted));
        Assert.Empty(await store.GetAsync(ReviewStatus.Pending));

        // Retrait par un humain : supprimée tout de suite, et la tâche ne la republie pas.
        Assert.Equal(1, await new ReferencePublisher(_db).RetractAsync(item));
        await store.DecideAsync(item.Id, ReviewStatus.Dismissed);
        Assert.False(await intake.SubmitAsync(Attal, "L'immigration", null, "Mesure automatique", null,
            "Une citation suffisamment longue pour passer", "https://attal.example/programme", default));
        await using (var db = _db.CreateDbContext())
            Assert.False(await db.Proposals.AnyAsync(p => p.Title == "Mesure automatique"));
        await using (var db = _db.CreateDbContext())
            Assert.Equal(0, await ReferencePublisher.ApplyAcceptedAsync(db, _news));
    }

    [Fact]
    public async Task Queues_for_review_when_automatic_publication_is_off()
    {
        await _db.SeedAsync(TestDb.LoadSeedData());
        var store = new ReviewStore(_news);

        Assert.True(await Intake(store, auto: false).SubmitAsync(Attal, "L'immigration", "Asile", "Mesure à valider", null,
            "Une citation suffisamment longue pour passer", "https://attal.example/programme", default));

        Assert.Single(await store.GetAsync(ReviewStatus.Pending));
        await using var db = _db.CreateDbContext();
        Assert.False(await db.Proposals.AnyAsync(p => p.Title == "Mesure à valider"));
    }

    public void Dispose()
    {
        _db.Dispose();
        _news.Dispose();
    }
}
