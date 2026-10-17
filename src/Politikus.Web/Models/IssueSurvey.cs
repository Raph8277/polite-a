namespace Politikus.Web.Models;

/// <summary>Un enjeu de l'enquête, avec son score pour chaque groupe (dans l'ordre de <see cref="IssueSurvey.Groups"/>).</summary>
public sealed class Issue
{
    public required string Name { get; init; }
    public required int[] Values { get; init; }

    /// <summary>% de l'ensemble des électeurs citant l'enjeu.</summary>
    public int Total => Values[0];
}

/// <summary>Enquête « quels enjeux compteront le plus pour votre vote ? ».</summary>
public sealed class IssueSurvey
{
    public const string AllVoters = "Ensemble des électeurs";

    public required string Pollster { get; init; }
    public DateOnly FieldworkStart { get; init; }
    public DateOnly FieldworkEnd { get; init; }
    public int SampleSize { get; init; }
    public required string Question { get; init; }
    public required string SourceUrl { get; init; }

    /// <summary>Le premier groupe est l'ensemble des électeurs, les suivants les proximités partisanes.</summary>
    public required List<string> Groups { get; init; }

    /// <summary>Groupes dont l'effectif est faible : résultats à interpréter avec précaution.</summary>
    public List<string> LowSampleGroups { get; init; } = [];

    /// <summary>Enjeux, du plus au moins cité par l'ensemble des électeurs.</summary>
    public required List<Issue> Issues { get; init; }

    public int? PercentFor(Issue issue, string group)
    {
        var i = Groups.IndexOf(group);
        return i < 0 ? null : issue.Values[i];
    }

    /// <summary>Enjeux triés par importance pour un groupe donné.</summary>
    public IEnumerable<(Issue Issue, int Percent)> RankFor(string group) =>
        Issues.Select(i => (i, PercentFor(i, group) ?? 0)).OrderByDescending(x => x.Item2);
}
