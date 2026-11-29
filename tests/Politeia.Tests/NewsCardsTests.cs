using Politeia.Web.Components.Shared;

namespace Politeia.Tests;

public class NewsCardsTests
{
    [Fact]
    public void Les_medias_suivis_ont_chacun_leur_couleur()
    {
        string[] media = ["Le Monde", "franceinfo", "Le Figaro", "Libération", "20 Minutes", "LCP"];
        Assert.Equal(media.Length, media.Select(NewsCards.ColorOf).Distinct().Count());
    }

    [Fact]
    public void Un_media_inconnu_garde_toujours_la_meme_couleur() =>
        Assert.Equal(NewsCards.ColorOf("La Gazette"), NewsCards.ColorOf("La Gazette"));

    [Theory]
    [InlineData("Le Monde", "LM")]
    [InlineData("franceinfo", "FR")]
    [InlineData("20 Minutes", "2M")]
    [InlineData("L'Opinion", "LO")]
    [InlineData("X", "X")]
    public void Les_initiales_du_media(string source, string expected) => Assert.Equal(expected, NewsCards.Initials(source));
}
