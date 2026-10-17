using Politikus.Web.Models;

namespace Politikus.Web.Services;

/// <summary>Un point de l'évolution d'un duel : score du candidat « challenger » (A) dans un sondage.</summary>
public sealed record RunoffPoint(DateOnly Date, string Pollster, double PercentA, double PercentB, string SourceUrl, int SampleSize);

/// <summary>Synthèse d'un duel de second tour sur l'ensemble des sondages qui l'ont testé.</summary>
public sealed record RunoffDuel(
    Candidate A,
    Candidate B,
    double AverageA,
    double AverageB,
    int RecentPollCount,
    DateOnly LatestFieldwork,
    IReadOnlyList<RunoffPoint> History)
{
    /// <summary>Candidat en tête dans la moyenne récente (null en cas d'égalité parfaite).</summary>
    public Candidate? Leader => AverageA > AverageB ? A : AverageB > AverageA ? B : null;

    /// <summary>Écart en points entre les deux candidats.</summary>
    public double Gap => Math.Abs(AverageA - AverageB);

    /// <summary>
    /// Vrai si l'écart reste compatible avec la marge d'erreur : chaque score varie d'environ ±3 points,
    /// donc l'écart peut varier de ±6 points.
    /// </summary>
    public bool WithinMargin => Gap <= 2 * RunoffAnalysis.MarginOfErrorPoints;
}

public static class RunoffAnalysis
{
    /// <summary>Marge d'erreur indicative d'un score (±3 points pour ~1 000 à 2 000 interrogés).</summary>
    public const double MarginOfErrorPoints = 3;

    /// <summary>Fenêtre de la moyenne récente, à partir du sondage le plus récent du duel.</summary>
    public const int WindowDays = 31;

    public static IReadOnlyList<RunoffDuel> Duels(IEnumerable<RunoffPoll> polls, IEnumerable<Candidate> candidates)
    {
        var byId = candidates.ToDictionary(c => c.Id);
        return polls
            .Where(p => byId.ContainsKey(p.CandidateA) && byId.ContainsKey(p.CandidateB))
            .GroupBy(p => (p.CandidateA, p.CandidateB))
            .Select(g =>
            {
                var latest = g.Max(p => p.FieldworkEnd);
                var recent = g.Where(p => p.FieldworkEnd >= latest.AddDays(-WindowDays)).ToList();
                var history = g.OrderBy(p => p.FieldworkEnd).ThenBy(p => p.Pollster)
                    .Select(p => new RunoffPoint(p.FieldworkEnd, p.Pollster, p.PercentA, p.PercentB, p.SourceUrl, p.SampleSize))
                    .ToList();
                return new RunoffDuel(byId[g.Key.CandidateA], byId[g.Key.CandidateB],
                    recent.Average(p => p.PercentA), recent.Average(p => p.PercentB), recent.Count, latest, history);
            })
            .ToList();
    }

    /// <summary>
    /// Ordonne les duels selon le classement du premier tour : d'abord les duels dont les deux
    /// candidats sont les mieux placés (les plus plausibles), à partir du classement de référence.
    /// </summary>
    public static IReadOnlyList<RunoffDuel> OrderByPlausibility(IEnumerable<RunoffDuel> duels, IReadOnlyList<RankedCandidate> ranking)
    {
        var intention = ranking.ToDictionary(r => r.Candidate.Id, r => r.Intention ?? 0);
        return duels
            .OrderByDescending(d => intention.GetValueOrDefault(d.A.Id) + intention.GetValueOrDefault(d.B.Id))
            .ThenByDescending(d => d.LatestFieldwork)
            .ToList();
    }
}
