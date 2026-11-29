namespace Politeia.Web.Models;

public enum ReviewKind
{
    /// <summary>Personnalité citée comme candidate (presse, sondages) mais absente de Politeïa.</summary>
    Candidate,
    /// <summary>Sondage de premier tour non encore publié.</summary>
    Poll,
    /// <summary>Sondage de second tour non encore publié.</summary>
    Runoff,
    /// <summary>Page programme officielle modifiée.</summary>
    Program,
    /// <summary>Proposition repérée dans un programme modifié (suggestion de l'IA, citation vérifiée).</summary>
    Proposal,
    /// <summary>Candidature déclarée recensée par Wikipédia, avec une fiche prête à publier (non vérifiée).</summary>
    Candidacy,
    /// <summary>Écart entre une fiche publiée et ses sources (statut, parti, lien qui ne répond plus).</summary>
    Card
}

public enum ReviewStatus
{
    Pending,
    Accepted,
    Dismissed
}

/// <summary>
/// Détection automatique en attente de validation humaine. Rien n'est publié sans validation ;
/// une détection écartée n'est jamais reproposée (clé unique).
/// </summary>
public sealed class ReviewItem
{
    public int Id { get; set; }
    public ReviewKind Kind { get; set; }

    /// <summary>Clé de dédoublonnage (ex. « runoff:attal:le-pen:ifop:20261014:47 »).</summary>
    public required string Key { get; set; }

    public required string Title { get; set; }
    public string? Detail { get; set; }
    public string? SourceUrl { get; set; }
    public string? CandidateId { get; set; }

    /// <summary>Données publiables (sondages, proposition) ou indices (candidats repérés), en JSON.</summary>
    public string? PayloadJson { get; set; }

    /// <summary>Force du signal (nombre d'indices, de scénarios…), pour trier.</summary>
    public int Score { get; set; }

    public ReviewStatus Status { get; set; }
    public DateTime DetectedUtc { get; set; }
    public DateTime UpdatedUtc { get; set; }
    public DateTime? DecidedUtc { get; set; }

    public bool IsPublishable => Kind is ReviewKind.Poll or ReviewKind.Runoff or ReviewKind.Proposal or ReviewKind.Candidacy;
}

/// <summary>Un indice ayant conduit à une détection (article, sondage…).</summary>
public sealed record Evidence(string Title, string Url, string Source, DateTime DateUtc);

/// <summary>Dernier état connu d'une page programme, pour en détecter les modifications.</summary>
public sealed class ProgramSnapshot
{
    public required string CandidateId { get; set; }
    public required string Url { get; set; }
    public string? Hash { get; set; }

    /// <summary>Texte normalisé (un passage par ligne), pour calculer les passages ajoutés.</summary>
    public string? Text { get; set; }

    public string? ETag { get; set; }
    public DateTime? LastModifiedUtc { get; set; }
    public DateTime CheckedUtc { get; set; }
    public DateTime? ChangedUtc { get; set; }
    public string? LastError { get; set; }
}

/// <summary>
/// Dernière tentative de remplissage des enjeux d'un candidat : on ne réinterroge l'IA que si le programme
/// ou la liste des enjeux sans proposition a changé.
/// </summary>
public sealed class IssueFillAttempt
{
    public required string CandidateId { get; set; }

    /// <summary>Empreinte du texte lu et des enjeux manquants lors de la tentative.</summary>
    public required string Fingerprint { get; set; }

    public DateTime AttemptedUtc { get; set; }
    public int PagesRead { get; set; }
    public int Added { get; set; }
}

/// <summary>« Le point du jour » : résumé du fil généré par IA, chaque point renvoyant à ses articles.</summary>
public sealed class DailyBrief
{
    public int Id { get; set; }
    public DateOnly Day { get; set; }
    public required string PointsJson { get; set; }
    public int ArticleCount { get; set; }
    public required string Model { get; set; }
    public DateTime CreatedUtc { get; set; }
}

public sealed record BriefSource(string Title, string Url, string Source);

public sealed record BriefPoint(string Text, IReadOnlyList<BriefSource> Sources);

/// <summary>Dernière exécution d'une tâche de veille (survit aux redémarrages).</summary>
public sealed class JobState
{
    public required string Name { get; set; }
    public DateTime? LastRunUtc { get; set; }
    public string? LastResult { get; set; }
    public string? LastError { get; set; }
}
