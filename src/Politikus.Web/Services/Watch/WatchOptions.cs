namespace Politikus.Web.Services.Watch;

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
}

/// <summary>Section « Anthropic » : accès à l'API Claude (facultatif ; sans clé, les fonctions IA sont désactivées).</summary>
public sealed class AnthropicOptions
{
    public string ApiKey { get; set; } = "";
    public string Model { get; set; } = "claude-sonnet-5-5";
}
