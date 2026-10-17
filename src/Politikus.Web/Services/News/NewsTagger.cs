using System.Globalization;
using Politikus.Web.Models;

namespace Politikus.Web.Services.News;

/// <summary>
/// Repère les candidats cités dans un texte. Comparaison insensible à la casse et aux accents,
/// sur des mots entiers. Un nom de famille ambigu (« Philippe », « Bertrand »…) n'est retenu
/// qu'avec le prénom.
/// </summary>
public sealed class NewsTagger
{
    private static readonly CompareInfo Compare = CultureInfo.GetCultureInfo("fr-FR").CompareInfo;
    private const CompareOptions Options = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;

    private readonly List<(string CandidateId, string[] Terms)> _terms;
    private readonly string[] _keywords;

    public NewsTagger(IEnumerable<Candidate> candidates, IEnumerable<string> ambiguousLastNames, IEnumerable<string> keywords)
    {
        var ambiguous = new HashSet<string>(ambiguousLastNames, StringComparer.Create(CultureInfo.GetCultureInfo("fr-FR"), Options));
        _terms = candidates.Select(c =>
        {
            var i = c.Name.IndexOf(' ');
            var lastName = i < 0 ? c.Name : c.Name[(i + 1)..];
            var terms = ambiguous.Contains(lastName) ? new[] { c.Name } : new[] { c.Name, lastName };
            return (c.Id, terms);
        }).ToList();
        _keywords = keywords.ToArray();
    }

    public List<string> CandidatesIn(string text) =>
        _terms.Where(t => t.Terms.Any(term => ContainsWord(text, term))).Select(t => t.CandidateId).ToList();

    /// <summary>Un article est retenu s'il cite un candidat ou un mot-clé de campagne.</summary>
    public bool IsRelevant(string text, IReadOnlyCollection<string> candidateIds) =>
        candidateIds.Count > 0 || _keywords.Any(k => ContainsWord(text, k));

    public static bool ContainsWord(string text, string term)
    {
        var start = 0;
        while (start < text.Length)
        {
            var i = Compare.IndexOf(text, term, start, Options);
            if (i < 0) return false;
            var end = i + term.Length;
            var before = i == 0 || !char.IsLetterOrDigit(text[i - 1]);
            var after = end >= text.Length || !char.IsLetterOrDigit(text[end]);
            if (before && after) return true;
            start = i + 1;
        }
        return false;
    }
}
