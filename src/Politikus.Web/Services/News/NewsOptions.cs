namespace Politikus.Web.Services.News;

public sealed class FeedSource
{
    public string Name { get; set; } = "";
    public string Url { get; set; } = "";
}

/// <summary>Section « News » de appsettings.json.</summary>
public sealed class NewsOptions
{
    public bool Enabled { get; set; } = true;
    public int IntervalMinutes { get; set; } = 30;
    public int RetentionDays { get; set; } = 60;
    public int MaxItemsPerFeed { get; set; } = 50;

    /// <summary>Noms de famille trop courants pour être cherchés seuls (on exige alors le nom complet).</summary>
    public List<string> AmbiguousLastNames { get; set; } = [];

    /// <summary>Mots-clés qui suffisent à retenir un article même sans candidat cité.</summary>
    public List<string> Keywords { get; set; } = [];

    public List<FeedSource> Feeds { get; set; } = [];

    public TimeSpan Interval => TimeSpan.FromMinutes(Math.Max(5, IntervalMinutes));
}
