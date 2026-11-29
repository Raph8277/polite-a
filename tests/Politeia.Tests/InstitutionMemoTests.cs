using Bunit;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;
using Politeia.Web.Components.Pages;
using Politeia.Web.Services;

namespace Politeia.Tests;

public class InstitutionMemoTests
{
    public static TheoryData<string> Chambers => ["assemblee", "senat"];

    [Theory]
    [MemberData(nameof(Chambers))]
    public void La_repartition_compte_tous_les_sieges(string id)
    {
        var c = InstitutionMemo.Institutions.Single(i => i.Id == id).Composition!;
        Assert.Equal(c.Total, c.Groups.Sum(g => g.Seats) + c.Unaffiliated + c.Vacant);
        Assert.Equal(c.Groups.Count, c.Groups.Select(g => g.Acronym).Distinct().Count());
    }

    [Fact]
    public void Majorite_absolue_sur_les_membres_en_exercice()
    {
        Assert.Equal(175, InstitutionMemo.Senate.Composition!.AbsoluteMajority);
        Assert.Equal(289, (InstitutionMemo.Assembly.Composition! with { Vacant = 0 }).AbsoluteMajority);
    }

    [Fact]
    public void Conseil_constitutionnel_neuf_membres_renouveles_par_tiers()
    {
        var members = InstitutionMemo.Council.Members!;
        Assert.Equal(9, members.Count);
        Assert.Single(members, m => m.Role == "Président");
        Assert.All(members, m => Assert.Equal(9, m.Until - m.From));
        // Chaque autorité de nomination désigne un membre par renouvellement.
        Assert.All(members.GroupBy(m => m.From), g => Assert.Equal(3, g.Select(m => m.AppointedBy.Replace("la présidente", "le président")).Distinct().Count()));
    }

    [Fact]
    public void Lexique_sans_doublon() =>
        Assert.Equal(InstitutionMemo.Glossary.Count, InstitutionMemo.Glossary.Select(t => t.Term).Distinct().Count());

    [Fact]
    public void Plito_commente_le_memo() => Assert.NotNull(PlitoScript.For("memo?onglet=senat"));

    [Theory]
    [InlineData(null, "Palais Bourbon")]
    [InlineData("senat", "Palais du Luxembourg")]
    [InlineData("conseil-constitutionnel", "Richard Ferrand")]
    [InlineData("loi", "Le cycle de vie d'une loi")] // ancien onglet, devenu un parcours du guide
    [InlineData("lexique", "Sous-amendement")]
    public async Task L_onglet_demande_dans_l_adresse_s_ouvre(string? onglet, string expected)
    {
        await using var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        ctx.Services.AddMudServices();
        ctx.Render<MudPopoverProvider>();
        if (onglet is not null)
            ctx.Services.GetRequiredService<Microsoft.AspNetCore.Components.NavigationManager>().NavigateTo($"memo?onglet={onglet}");

        var page = ctx.Render<Memo>();

        Assert.Contains(expected, page.Markup);
    }
}
