namespace Politikus.Web.Models;

public sealed class PollResult
{
    public int Id { get; set; }
    public int PollId { get; set; }
    public required string CandidateId { get; init; }

    /// <summary>Intentions de vote au premier tour, en %.</summary>
    public double Percent { get; init; }
}

/// <summary>Un scénario testé par un institut (les candidats absents du scénario n'y ont pas de résultat).</summary>
public sealed class Poll
{
    public int Id { get; set; }
    public required string Pollster { get; init; }
    public DateOnly FieldworkStart { get; init; }
    public DateOnly FieldworkEnd { get; init; }
    public int SampleSize { get; init; }
    public required string Scenario { get; init; }
    public required string SourceUrl { get; init; }
    public List<PollResult> Results { get; init; } = [];

    public string Label => $"{Pollster} {FieldworkStart:dd/MM}–{FieldworkEnd:dd/MM/yyyy} · {Scenario}";
}
