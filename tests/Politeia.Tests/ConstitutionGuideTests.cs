using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;
using Politeia.Web.Components.Pages;
using Politeia.Web.Components.Shared;
using Politeia.Web.Services;

namespace Politeia.Tests;

public class ConstitutionGuideTests
{
    [Fact]
    public void Les_titres_sont_complets_et_uniques()
    {
        Assert.Equal(17, ConstitutionGuide.Titles.Count); // I à XVI, plus XI bis
        Assert.Equal(ConstitutionGuide.Titles.Count, ConstitutionGuide.Titles.Select(t => t.Number).Distinct().Count());
        Assert.All(ConstitutionGuide.Titles, t =>
        {
            Assert.NotEmpty(t.Key);
            Assert.Contains(t.Family, ConstitutionGuide.Families);
        });
        Assert.Equal("XVI", ConstitutionGuide.Titles[^1].Number);
    }

    [Fact]
    public void Le_jeu_qui_fait_quoi_est_coherent() =>
        Assert.All(ConstitutionGuide.WhoDoesWhat, r =>
        {
            Assert.InRange(r.Answer, 0, r.Choices.Count - 1);
            Assert.Equal(r.Choices.Count, r.Choices.Select(c => c.Label).Distinct().Count());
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
    public async Task Le_parcours_affiche_l_edifice()
    {
        await using var ctx = Context();
        ctx.Services.GetRequiredService<NavigationManager>().NavigateTo("memo?parcours=constitution");
        var page = ctx.Render<Memo>();

        Assert.Contains("1958 : la IVe République à bout de souffle", page.Markup);
        Assert.Equal(17, page.FindAll("button.cst-block").Count);
        Assert.Contains("Qui fait quoi ?", page.Markup);
    }

    [Fact]
    public async Task Ouvrir_un_titre_affiche_ses_articles_et_le_compte()
    {
        await using var ctx = Context();
        var view = ctx.Render<ConstitutionExplorer>();

        view.FindAll("button.cst-block")[1].Click();

        Assert.Contains("Élu pour cinq ans au suffrage universel direct", view.Markup);
        Assert.Contains("1</b> / 17 titres explorés", view.Markup);

        // Un second clic referme le titre, qui reste compté comme exploré.
        view.FindAll("button.cst-block")[1].Click();
        Assert.DoesNotContain("Élu pour cinq ans", view.Markup);
        Assert.Contains("1</b> / 17 titres explorés", view.Markup);
    }
}
