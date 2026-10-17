namespace Politikus.Web.Models;

/// <summary>Un sondage de second tour opposant deux candidats (pourcentages des suffrages exprimés).</summary>
public sealed class RunoffPoll
{
    public int Id { get; set; }
    public required string Pollster { get; init; }
    public DateOnly FieldworkStart { get; init; }
    public DateOnly FieldworkEnd { get; init; }
    public int SampleSize { get; init; }
    public required string SourceUrl { get; init; }

    public required string CandidateA { get; init; }
    public double PercentA { get; init; }
    public required string CandidateB { get; init; }
    public double PercentB { get; init; }
}
