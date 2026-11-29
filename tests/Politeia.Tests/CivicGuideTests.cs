using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;
using Politeia.Web.Components.Pages;
using Politeia.Web.Components.Shared;
using Politeia.Web.Services;

namespace Politeia.Tests;

public class CivicGuideTests
{
    public static TheoryData<string> JourneyIds => [.. CivicGuide.Journeys.Select(j => j.Id)];

    [Fact]
    public void Les_parcours_attendus_sont_presents()
    {
        Assert.Equal(CivicGuide.Journeys.Count, CivicGuide.Journeys.Select(j => j.Id).Distinct().Count());
        foreach (var id in new[] { "ddhc", "constitution", "loi", "presidentielle", "legislatives", "dissolution", "senatoriales", "censure", "49-3", "ordonnances", "referendum" })
            Assert.NotNull(CivicGuide.Find(id));
    }

    [Theory]
    [MemberData(nameof(JourneyIds))]
    public void Chaque_parcours_est_coherent(string id)
    {
        var j = CivicGuide.Find(id)!;
        Assert.True(j.Steps.Count >= 4, "au moins 4 étapes");
        Assert.True(j.Quiz.Count >= 3, "au moins 3 questions");
        Assert.All(j.Steps, s => Assert.InRange(s.Station, 0, j.Stations.Count - 1));
        Assert.All(j.Steps, s => Assert.False(string.IsNullOrWhiteSpace(s.Plito)));
        // La carte part de la première station et finit à la dernière.
        Assert.Equal(0, j.Steps[0].Station);
        Assert.Equal(j.Stations.Count - 1, j.Steps.Max(s => s.Station));
        Assert.All(j.Quiz, q =>
        {
            Assert.InRange(q.Answer, 0, q.Choices.Count - 1);
            Assert.Equal(q.Choices.Count, q.Choices.Distinct().Count());
        });
    }

    [Fact]
    public void Le_parcours_suivant_boucle() =>
        Assert.Equal(CivicGuide.Journeys[0], CivicGuide.Next(CivicGuide.Journeys[^1]));

    [Fact]
    public void La_progression_enregistree_ignore_les_parcours_inconnus() =>
        Assert.Equal(new Dictionary<string, string> { ["loi"] = "4/4", ["dissolution"] = "2/4" },
            Memo.Parse("loi=3/4;inconnu=1/1;dissolution=2/4;loi=4/4;mal-forme"));

    private static BunitContext Context()
    {
        var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        ctx.Services.AddMudServices();
        ctx.Render<MudPopoverProvider>();
        return ctx;
    }

    [Theory]
    [InlineData("parcours=dissolution", "Une décision du président seul")]
    [InlineData("parcours=senatoriales", "Un renouvellement par moitié")]
    [InlineData("onglet=loi", "L'initiative")]
    public async Task Le_parcours_demande_dans_l_adresse_s_ouvre(string query, string expected)
    {
        await using var ctx = Context();
        ctx.Services.GetRequiredService<NavigationManager>().NavigateTo($"memo?{query}");

        var page = ctx.Render<Memo>();

        Assert.Contains(expected, page.Markup);
    }

    [Fact]
    public async Task L_accueil_du_guide_liste_tous_les_parcours()
    {
        await using var ctx = Context();

        var page = ctx.Render<Memo>();

        Assert.Equal(CivicGuide.Journeys.Count, page.FindAll("a.guide-card[href*=\"parcours=\"]").Count);
        Assert.Equal(Memo.TabIds.Length, page.FindAll("a.guide-card[href*=\"onglet=\"]").Count);
        Assert.Contains($"0 / {CivicGuide.Journeys.Count} parcours terminés", page.Markup);
    }

    [Fact]
    public async Task On_avance_jusqu_au_quiz_et_le_score_est_remonte()
    {
        await using var ctx = Context();
        (int Score, int Total)? result = null;
        var journey = CivicGuide.Dissolution;
        var view = ctx.Render<GuideJourneyView>(p => p
            .Add(x => x.Journey, journey)
            .Add(x => x.OnCompleted, r => result = r));

        for (var i = 1; i < journey.Steps.Count; i++)
            view.FindAll("button").First(b => b.TextContent.Contains("Suivant")).Click();
        Assert.Contains(journey.Steps[^1].Title, view.Markup);
        view.FindAll("button").First(b => b.TextContent.Contains("Au quiz")).Click();

        // Bonne réponse à toutes les questions sauf la dernière.
        for (var q = 0; q < journey.Quiz.Count; q++)
        {
            var question = journey.Quiz[q];
            var choice = q < journey.Quiz.Count - 1 ? question.Answer : (question.Answer + 1) % question.Choices.Count;
            view.FindAll(".quiz-item")[q].QuerySelectorAll(".quiz-choice")[choice].Click();
        }

        Assert.Equal((journey.Quiz.Count - 1, journey.Quiz.Count), result);
        Assert.Contains("Bravo !", view.Markup);
        Assert.Contains("Pas tout à fait.", view.Markup);
        Assert.Contains(CivicGuide.Next(journey).Title, view.Markup); // lien vers le parcours suivant
    }
}
