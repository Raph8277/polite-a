using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;
using Politeia.Web.Components.Pages;
using Politeia.Web.Components.Shared;
using Politeia.Web.Services;

namespace Politeia.Tests;

public class GuideExtrasTests
{
    private static BunitContext Context()
    {
        var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        ctx.Services.AddMudServices();
        ctx.Render<MudPopoverProvider>();
        return ctx;
    }

    [Fact]
    public void Chaque_parcours_est_dans_une_seule_famille() =>
        Assert.Equal(CivicGuide.Journeys.Count, CivicGuide.Categories.SelectMany(c => c.Journeys).Distinct().Count());

    [Theory]
    [InlineData("Le Premier ministre engage un 49.3 sur le budget", "49-3")]
    [InlineData("L'Assemblée vote une motion de censure", "censure")]
    [InlineData("Faut-il une nouvelle dissolution ?", "dissolution")]
    [InlineData("Ouverture des inscriptions sur les listes électorales", "voter")]
    [InlineData("La CNCCFP valide les comptes de campagne", "campagne")]
    [InlineData("Saisine du Conseil constitutionnel", "constitution")]
    public void Un_article_renvoie_vers_le_bon_parcours(string text, string expected) =>
        Assert.Equal(expected, CivicGuide.Explain(text)?.Id);

    [Fact]
    public void Un_article_sans_mot_cle_ne_renvoie_nulle_part() =>
        Assert.Null(CivicGuide.Explain("Météo : un week-end ensoleillé"));

    [Fact]
    public void Les_mandats_de_la_frise_se_suivent_sans_trou()
    {
        foreach (var list in new[] { FifthRepublic.Presidents, FifthRepublic.PrimeMinisters })
        {
            for (var i = 1; i < list.Count; i++)
                Assert.Equal(list[i - 1].To, list[i].From);
            Assert.Null(list[^1].To);
        }
        Assert.All(FifthRepublic.Events, e => Assert.Contains(FifthRepublic.Kinds, k => k.Kind == e.Kind));
        Assert.Equal(6, FifthRepublic.Events.Count(e => e.Kind == FifthRepublic.Dissolution));
    }

    [Fact]
    public void Le_grand_quiz_pioche_des_questions_de_parcours_differents()
    {
        var quiz = Memo.DrawGrandQuiz(new Random(42));
        Assert.Equal(10, quiz.Count);
        Assert.Equal(10, quiz.Select(q => q.Text).Distinct().Count());
        Assert.All(quiz, q => Assert.InRange(q.Answer, 0, q.Choices.Count - 1));
    }

    [Fact]
    public void Le_lexique_repere_la_premiere_occurrence_de_chaque_terme()
    {
        var parts = GlossaryText.Split("Un amendement, puis un autre amendement, avant la CMP.");
        var terms = parts.Where(p => p.Term is not null).Select(p => p.Text).ToList();
        Assert.Equal(["amendement", "CMP"], terms);
        Assert.Equal("Un amendement, puis un autre amendement, avant la CMP.", string.Concat(parts.Select(p => p.Text)));
    }

    [Theory]
    [InlineData("president", "Élysée")]
    [InlineData("gouvernement", "Hôtel de Matignon")]
    [InlineData("frise", "Charles de Gaulle")]
    [InlineData("grand-quiz", "Question 1 / 10")]
    public async Task Les_nouvelles_fiches_s_ouvrent(string onglet, string expected)
    {
        await using var ctx = Context();
        ctx.Services.GetRequiredService<NavigationManager>().NavigateTo($"memo?onglet={onglet}");
        var page = ctx.Render<Memo>();
        Assert.Contains(expected, page.Markup);
    }

    [Fact]
    public async Task La_frise_affiche_le_detail_d_un_president()
    {
        await using var ctx = Context();
        var view = ctx.Render<VeTimeline>();
        view.FindAll(".vet-presidents button.vet-block")[0].Click();
        Assert.Contains("Du 8 janvier 1959 au 28 avril 1969", view.Markup);
    }
}
