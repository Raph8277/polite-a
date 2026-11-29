using Politeia.Web.Services;

namespace Politeia.Tests;

public class PlitoScriptTests
{
    [Theory]
    [InlineData("", "/actualites")]
    [InlineData("/", "/actualites")]
    [InlineData("tableau-de-bord", "/actualites")]
    [InlineData("candidats", "/enjeux")]
    [InlineData("candidat/jean-dupont", "/comparer")]
    [InlineData("enjeux?theme=Sant%C3%A9#detail", "/second-tour")]
    [InlineData("par-theme", "/second-tour")]
    [InlineData("comparer?candidats=a,b", "/")]
    [InlineData("memo", "/")]
    public void Chaque_page_mene_a_l_etape_suivante(string path, string next) =>
        Assert.Equal(next, PlitoScript.For(path)?.NextHref);

    [Theory]
    [InlineData("memo", true)]
    [InlineData("memo?parcours=loi", true)]
    [InlineData("", false)]
    [InlineData("enjeux", false)]
    public void Le_guide_civique_a_son_propre_Plito(string path, bool own) => Assert.Equal(own, PlitoScript.HasOwnPlito(path));

    [Fact]
    public void Page_inconnue_sans_replique() => Assert.Null(PlitoScript.For("not-found"));

    [Fact]
    public void Le_parcours_boucle_sans_impasse()
    {
        // Depuis l'accueil, suivre les boutons de Plito doit revenir au point de départ.
        var visited = new List<string>();
        var href = "/";
        while (!visited.Contains(href))
        {
            visited.Add(href);
            href = PlitoScript.For(href)?.NextHref ?? throw new Xunit.Sdk.XunitException($"Impasse sur {href}");
        }
        Assert.Equal("/", href);
        Assert.Equal(["/", "/actualites", "/candidats", "/enjeux", "/second-tour", "/comparer"], visited);
    }

    [Fact]
    public void Chaque_pose_a_son_image()
    {
        var root = Path.Combine(SourceDir(), "..", "..", "src", "Politeia.Web", "wwwroot");
        foreach (var pose in Enum.GetValues<PlitoPose>())
            Assert.True(File.Exists(Path.Combine(root, PlitoScript.ImageOf(pose))), $"Image manquante pour {pose}");
    }

    // Dossier de ce fichier source : indépendant du dossier de sortie (--artifacts-path).
    private static string SourceDir([System.Runtime.CompilerServices.CallerFilePath] string path = "") => Path.GetDirectoryName(path)!;
}
