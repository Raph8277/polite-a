using Politeia.Web.Models;

namespace Politeia.Web.Services;

/// <param name="Intention">Moyenne des intentions de vote dans les scénarios récents où le candidat est testé ; null s'il n'est testé dans aucun.</param>
/// <param name="ScenarioCount">Nombre de scénarios pris en compte dans la moyenne.</param>
public sealed record RankedCandidate(Candidate Candidate, double? Intention, int ScenarioCount);

/// <summary>
/// Classement de référence des candidats, utilisé sur toutes les pages : intention de vote moyenne
/// dans les sondages récents (décroissante), puis les candidats non testés par ordre alphabétique.
/// </summary>
public static class CandidateRanking
{
    /// <summary>Fenêtre prise en compte, à partir de la date de fin de terrain du sondage le plus récent.</summary>
    public const int WindowDays = 14;

    public static IReadOnlyList<Poll> RecentPolls(IEnumerable<Poll> polls)
    {
        var list = polls.ToList();
        if (list.Count == 0) return [];
        var latest = list.Max(p => p.FieldworkEnd);
        return list.Where(p => p.FieldworkEnd >= latest.AddDays(-WindowDays)).ToList();
    }

    public static IReadOnlyList<RankedCandidate> Rank(IEnumerable<Candidate> candidates, IEnumerable<Poll> polls)
    {
        var results = RecentPolls(polls).SelectMany(p => p.Results).ToLookup(r => r.CandidateId);
        return candidates
            .Where(c => c.Status != CandidacyStatus.Withdrawn)
            .Select(c =>
            {
                var values = results[c.Id].Select(r => r.Percent).ToList();
                return new RankedCandidate(c, values.Count > 0 ? values.Average() : null, values.Count);
            })
            .OrderByDescending(r => r.Intention ?? -1)
            .ThenBy(r => r.Candidate.Name, StringComparer.Create(System.Globalization.CultureInfo.GetCultureInfo("fr-FR"), true))
            .ToList();
    }

    public static async Task<IReadOnlyList<RankedCandidate>> GetRankedAsync(this ICandidateRepository repo) =>
        Rank(await repo.GetAllAsync(), await repo.GetPollsAsync());
}
