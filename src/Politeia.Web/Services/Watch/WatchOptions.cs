namespace Politeia.Web.Services.Watch;

/// <summary>Section « Watch » de appsettings.json : tâches de veille et page /veille.</summary>
public sealed class WatchOptions
{
    public bool Enabled { get; set; } = true;

    /// <summary>Clé exigée pour ouvrir /veille hors environnement de développement (vide = page fermée).</summary>
    public string AdminKey { get; set; } = "";

    public int RadarIntervalMinutes { get; set; } = 60;
    public int PollsIntervalHours { get; set; } = 6;
    public int ProgramsIntervalHours { get; set; } = 24;

    /// <summary>Heure de Paris à laquelle « Le point du jour » est rédigé.</summary>
    public int BriefHour { get; set; } = 19;

    /// <summary>Page Wikipédia (wikitext brut) recensant les sondages.</summary>
    public string PollsSourceUrl { get; set; } =
        "https://en.wikipedia.org/w/index.php?title=Opinion_polling_for_the_2027_French_presidential_election&action=raw";

    /// <summary>Seuls les sondages dont le terrain s'est achevé depuis ce nombre de jours sont proposés.</summary>
    public int PollsLookbackDays { get; set; } = 30;

    /// <summary>Nombre minimal d'articles évoquant une candidature pour signaler une personnalité.</summary>
    public int RadarMinArticles { get; set; } = 2;
    public int RadarLookbackDays { get; set; } = 14;

    /// <summary>Personnalités souvent citées près du mot « candidat » sans l'être (président sortant…).</summary>
    public List<string> RadarIgnoredNames { get; set; } = [];

    /// <summary>Volume minimal de texte ajouté pour signaler une page programme modifiée.</summary>
    public int ProgramMinChangedChars { get; set; } = 200;

    public int CandidaciesIntervalHours { get; set; } = 12;

    /// <summary>
    /// Publie sans validation les propositions repérées par l'IA dont la citation figure mot pour mot sur la
    /// page officielle (marquées « ajoutée automatiquement », retirables dans /veille). False : file de validation.
    /// </summary>
    public bool AutoPublishProposals { get; set; } = true;

    /// <summary>Remplissage des enjeux sans proposition, d'après les pages programmes officielles.</summary>
    public int IssuesFillIntervalHours { get; set; } = 24;

    /// <summary>Pages lues au plus par candidat (page programme et ses sous-pages du même site).</summary>
    public int IssuesFillMaxPages { get; set; } = 12;

    /// <summary>Contrôle des fiches publiées (statut et parti sur Wikipédia, liens) : quotidien par défaut.</summary>
    public int CardsCheckIntervalHours { get; set; } = 24;

    /// <summary>Page Wikipédia (wikitext brut) recensant les candidatures déclarées.</summary>
    public string CandidaciesSourceUrl { get; set; } =
        "https://fr.wikipedia.org/w/index.php?title=Candidatures_%C3%A0_l%27%C3%A9lection_pr%C3%A9sidentielle_fran%C3%A7aise_de_2027&action=raw";
}

/// <summary>Section « Anthropic » : accès à l'API Claude (facultatif ; sans clé, les fonctions IA sont désactivées).</summary>
public sealed class AnthropicOptions
{
    public string ApiKey { get; set; } = "";
    public string Model { get; set; } = "claude-sonnet-5-5";
}
