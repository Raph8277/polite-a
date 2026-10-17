namespace Politikus.Web.Models;

/// <summary>Un article de presse lié à la campagne, issu d'un flux RSS ou Atom.</summary>
public sealed class NewsItem
{
    public int Id { get; set; }

    /// <summary>Lien vers l'article chez l'éditeur (clé de dédoublonnage).</summary>
    public required string Url { get; set; }

    public required string Title { get; set; }

    /// <summary>Chapô en texte brut, tronqué.</summary>
    public string? Summary { get; set; }

    /// <summary>Nom du média (ex. « Le Monde »).</summary>
    public required string Source { get; set; }

    public DateTime PublishedUtc { get; set; }
    public DateTime FetchedUtc { get; set; }

    /// <summary>Candidats mentionnés dans le titre ou le chapô.</summary>
    public List<string> CandidateIds { get; set; } = [];
}
