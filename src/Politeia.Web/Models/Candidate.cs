namespace Politeia.Web.Models;

public enum CandidacyStatus
{
    Declared,
    Potential,

    /// <summary>Candidature retirée : la fiche reste consultable, mais sort des classements et des listes.</summary>
    Withdrawn
}

public enum PoliticalOrientation
{
    FarLeft,
    Left,
    Center,
    Right,
    FarRight,
    Other
}

public sealed class Proposal
{
    public int Id { get; set; }
    public string CandidateId { get; set; } = "";
    /// <summary>Enjeu de l'enquête (voir Data/issues.json) auquel répond la proposition.</summary>
    public required string Theme { get; init; }

    /// <summary>Sous-thème facultatif (ex. « SMIC », « Temps de travail », « Énergie »).</summary>
    public string? Topic { get; init; }

    public required string Title { get; init; }
    public string? Description { get; init; }

    /// <summary>Page officielle (site du candidat ou du parti) où figure la proposition.</summary>
    public required string SourceUrl { get; init; }

    /// <summary>Extrait exact de la source qui justifie la proposition (renseigné pour les ajouts automatiques).</summary>
    public string? Quote { get; init; }

    /// <summary>Repérée et publiée automatiquement (IA + citation vérifiée), sans relecture humaine.</summary>
    public bool AutoExtracted { get; init; }
}

public sealed class Candidate
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string Party { get; init; }
    public CandidacyStatus Status { get; init; }
    public PoliticalOrientation Orientation { get; init; }
    public string? Summary { get; init; }

    /// <summary>Site officiel du candidat ou de son programme.</summary>
    public string? ProgramUrl { get; init; }

    public string? PhotoUrl { get; init; }

    /// <summary>Page décrivant l'auteur et la licence de la photo.</summary>
    public string? PhotoCreditUrl { get; init; }

    /// <summary>Groupe de proximité partisane de l'enquête sur les enjeux correspondant à ce candidat.</summary>
    public string? Electorate { get; init; }

    /// <summary>False tant que la fiche n'a pas été relue et sourcée.</summary>
    public bool Verified { get; init; }

    public List<Proposal> Proposals { get; init; } = [];
}
