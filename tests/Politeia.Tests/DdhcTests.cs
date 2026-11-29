using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;
using Politeia.Web.Components.Pages;
using Politeia.Web.Components.Shared;
using Politeia.Web.Services;

namespace Politeia.Tests;

public class DdhcTests
{
    [Fact]
    public void Les_17_articles_sont_numerotes_dans_l_ordre()
    {
        Assert.Equal(Enumerable.Range(1, 17), Ddhc.Articles.Select(a => a.Number));
        Assert.All(Ddhc.Articles, a => Assert.False(string.IsNullOrWhiteSpace(a.Text)));
        Assert.Equal("Article premier", Ddhc.Article(1).Label);
        Assert.StartsWith("Les hommes naissent et demeurent libres et égaux en droits", Ddhc.Article(1).Text);
    }

    [Fact]
    public void Chaque_situation_propose_la_bonne_reponse_parmi_des_articles_distincts() =>
        Assert.All(Ddhc.Situations, s =>
        {
            Assert.Contains(s.Answer, s.Choices);
            Assert.Equal(s.Choices.Count, s.Choices.Distinct().Count());
            Assert.All(s.Choices, n => Assert.InRange(n, 1, 17));
        });

    private static BunitContext Context()
    {
        var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        ctx.Services.AddMudServices();
        ctx.Render<MudPopoverProvider>();
        return ctx;
    }

    [Fact]
    public async Task Le_parcours_affiche_les_cartes_et_le_jeu()
    {
        await using var ctx = Context();
        ctx.Services.GetRequiredService<NavigationManager>().NavigateTo("memo?parcours=ddhc");
        var page = ctx.Render<Memo>();

        Assert.Contains("Été 1789 : tout change", page.Markup);
        Assert.Equal(17, page.FindAll("button.ddhc-card").Count);
        Assert.Contains("Le jeu des situations", page.Markup);
    }

    [Fact]
    public async Task Retourner_une_carte_compte_l_article_decouvert()
    {
        await using var ctx = Context();
        var view = ctx.Render<DdhcArticles>();

        view.FindAll("button.ddhc-card")[8].Click();

        Assert.Contains("flipped", view.FindAll("button.ddhc-card")[8].ClassName);
        Assert.Contains("1</b> / 17 découverts", view.Markup);
    }

    [Fact]
    public async Task Le_jeu_compte_les_bonnes_reponses_jusqu_au_score_final()
    {
        await using var ctx = Context();
        var view = ctx.Render<DdhcArticles>();

        foreach (var s in Ddhc.Situations)
        {
            var index = s.Choices.ToList().IndexOf(s.Answer);
            view.FindAll("button.sgame-choice")[index].Click();
            Assert.Contains("Bravo !", view.Markup);
            view.FindAll("button").First(b => b.TextContent.Contains("Question suivante") || b.TextContent.Contains("Voir mon score")).Click();
        }

        Assert.Contains($"{Ddhc.Situations.Count} / {Ddhc.Situations.Count}", view.Find(".sgame-score").TextContent);
    }
}
