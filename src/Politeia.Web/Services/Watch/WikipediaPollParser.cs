using System.Globalization;
using System.Text.RegularExpressions;
using Politeia.Web.Models;

namespace Politeia.Web.Services.Watch;

/// <summary>Un scénario de premier tour : résultats des candidats suivis, et autres personnalités testées.</summary>
public sealed record ParsedScenario(IReadOnlyDictionary<string, double> Results, IReadOnlyDictionary<string, string> Others);

public sealed record ParsedPoll(string Pollster, DateOnly Start, DateOnly End, int SampleSize, string SourceUrl,
    IReadOnlyList<ParsedScenario> Scenarios);

public sealed record ParsedPolls(IReadOnlyList<ParsedPoll> FirstRound, IReadOnlyList<RunoffPoll> Runoffs);

/// <summary>
/// Lit le wikitext de la page Wikipédia des sondages de la présidentielle 2027 : tableaux de premier tour
/// (une colonne par personnalité, un scénario par ligne, institut fusionné sur plusieurs lignes) et
/// tableaux de second tour (une section « A vs. B » par duel).
/// </summary>
public static partial class WikipediaPollParser
{
    public static ParsedPolls Parse(string wikitext, IEnumerable<Candidate> candidates)
    {
        var lines = wikitext.Replace("\r", "").Split('\n');
        var names = new NameResolver(candidates);
        var first = FindSection(lines, "First round");
        var second = FindSection(lines, "Second round");
        return new ParsedPolls(
            first is { } f ? ParseFirstRound(lines[f.Start..f.End], names) : [],
            second is { } s ? ParseRunoffs(lines[s.Start..s.End], names) : []);
    }

    // ---- Premier tour ------------------------------------------------------------------------

    private static List<ParsedPoll> ParseFirstRound(string[] lines, NameResolver names)
    {
        var polls = new List<ParsedPoll>();
        foreach (var table in Tables(lines))
        {
            var header = table.FirstOrDefault(r => r.Any(c => c.IsHeader));
            if (header is null || header.Count < 4) continue;
            var columns = header.Skip(3).Select(c => ColumnName(c.Value)).ToList();

            (string Pollster, string Url, DateOnly Start, DateOnly End, int Sample, List<ParsedScenario> Scenarios)? current = null;
            var remaining = 0;
            foreach (var row in table.Where(r => r.Count > 0 && r.All(c => !c.IsHeader)))
            {
                if (row.Any(c => c.Attributes.Contains("colspan"))) continue; // ligne d'événement (« X se déclare »)

                IEnumerable<Cell> values;
                var link = LinkRegex().Match(row[0].Value);
                if (link.Success && row.Count > 3 && ParseDates(row[1].Raw) is { } dates)
                {
                    if (current is { } done && done.Scenarios.Count > 0)
                        polls.Add(new ParsedPoll(done.Pollster, done.Start, done.End, done.Sample, done.Url, done.Scenarios));
                    current = (link.Groups[2].Value.Trim(), link.Groups[1].Value, dates.Start, dates.End, Digits(row[2].Value), []);
                    remaining = row.Take(3).Max(c => c.RowSpan);
                    values = row.Skip(3);
                }
                else if (current is not null && remaining > 0) values = row;
                else continue;

                remaining--;
                var scenario = Scenario(columns, values.ToList(), names);
                if (scenario.Results.Count > 0) current!.Value.Scenarios.Add(scenario);
            }
            if (current is { } last && last.Scenarios.Count > 0)
                polls.Add(new ParsedPoll(last.Pollster, last.Start, last.End, last.Sample, last.Url, last.Scenarios));
        }
        return polls;
    }

    private static ParsedScenario Scenario(List<string> columns, List<Cell> values, NameResolver names)
    {
        var results = new Dictionary<string, double>();
        var others = new Dictionary<string, string>();
        for (var i = 0; i < Math.Min(columns.Count, values.Count); i++)
        {
            if (columns[i].Length == 0 || columns[i].StartsWith("Abs", StringComparison.OrdinalIgnoreCase)) continue; // colonne « Abstention »
            if (Percent(values[i].Value) is not { } p) continue;
            var id = names.ByFullName(columns[i]);
            if (id is not null && !p.Below) results[id] = p.Value;
            else others[columns[i]] = (p.Below ? "< " : "") + p.Value.ToString("0.#", CultureInfo.GetCultureInfo("fr-FR")) + " %";
        }
        return new ParsedScenario(results, others);
    }

    // ---- Second tour -------------------------------------------------------------------------

    private static List<RunoffPoll> ParseRunoffs(string[] lines, NameResolver names)
    {
        var polls = new List<RunoffPoll>();
        for (var i = 0; i < lines.Length; i++)
        {
            var heading = DuelHeadingRegex().Match(lines[i]);
            if (!heading.Success) continue;
            var end = Array.FindIndex(lines, i + 1, l => l.StartsWith('='));
            var section = lines[(i + 1)..(end < 0 ? lines.Length : end)];
            var byHeading = (names.ByLastName(heading.Groups[1].Value), names.ByLastName(heading.Groups[2].Value));

            foreach (var table in Tables(section))
            {
                // Ordre des colonnes lu dans l'en-tête quand c'est possible, sinon celui du titre de section.
                var header = table.FirstOrDefault(r => r.Any(c => c.IsHeader));
                var fromHeader = header?.Skip(3).Take(2).Select(c => names.ByFullName(ColumnName(c.Value)) ?? names.ByLastName(ColumnName(c.Value))).ToList();
                var (a, b) = fromHeader is [{ } ha, { } hb] ? (ha, hb) : byHeading;
                if (a is null || b is null) continue;

                foreach (var row in table.Where(r => r.Count >= 5 && r.All(c => !c.IsHeader)))
                {
                    var link = LinkRegex().Match(row[0].Value);
                    if (!link.Success || ParseDates(row[1].Raw) is not { } dates) continue;
                    if (Percent(row[3].Value) is not { Below: false } pa || Percent(row[4].Value) is not { Below: false } pb) continue;
                    polls.Add(new RunoffPoll
                    {
                        Pollster = link.Groups[2].Value.Trim(), SourceUrl = link.Groups[1].Value,
                        FieldworkStart = dates.Start, FieldworkEnd = dates.End, SampleSize = Digits(row[2].Value),
                        CandidateA = a, PercentA = pa.Value, CandidateB = b, PercentB = pb.Value
                    });
                }
            }
        }
        return polls;
    }

    // ---- Wikitext ----------------------------------------------------------------------------

    private sealed record Cell(string Raw, string Attributes, string Value, bool IsHeader)
    {
        public int RowSpan => RowSpanRegex().Match(Raw) is { Success: true } m ? int.Parse(m.Groups[1].Value) : 1;
    }

    /// <summary>Bornes [début, fin[ d'une section de niveau 2 (« == Titre == »).</summary>
    private static (int Start, int End)? FindSection(string[] lines, string title)
    {
        var start = Array.FindIndex(lines, l => Level2Regex().Match(l) is { Success: true } m && m.Groups[1].Value == title);
        if (start < 0) return null;
        var end = Array.FindIndex(lines, start + 1, l => Level2Regex().IsMatch(l));
        return (start + 1, end < 0 ? lines.Length : end);
    }

    /// <summary>Tableaux « {| … |} » découpés en lignes (« |- ») puis en cellules.</summary>
    private static IEnumerable<List<List<Cell>>> Tables(string[] lines)
    {
        List<List<Cell>>? table = null;
        List<Cell>? row = null;
        foreach (var raw in lines)
        {
            var line = raw.TrimEnd();
            if (line.StartsWith("{|")) { table = []; row = []; continue; }
            if (table is null) continue;
            if (line.StartsWith("|}"))
            {
                if (row!.Count > 0) table.Add(row);
                yield return table;
                table = null;
                continue;
            }
            if (line.StartsWith("|-")) { if (row!.Count > 0) table.Add(row); row = []; continue; }
            if (line.StartsWith("|+")) continue;
            if (line.StartsWith('!') || line.StartsWith('|'))
            {
                var header = line[0] == '!';
                foreach (var part in SplitTopLevel(line[1..], header ? "!!" : "||"))
                    row!.Add(ToCell(part, header));
            }
            else if (row!.Count > 0 && line.Length > 0)
            {
                var last = row[^1];
                row[^1] = last with { Raw = last.Raw + "\n" + line, Value = last.Value + " " + line };
            }
        }
    }

    private static Cell ToCell(string text, bool header)
    {
        var pipe = SplitTopLevel(text, "|");
        var (attributes, value) = pipe.Count > 1 ? (pipe[0], string.Join("|", pipe.Skip(1))) : ("", text);
        // « rowspan="3" {{Opdrts|…}} » : attributs sans « | » séparateur, collés à la valeur.
        var leading = LeadingAttributesRegex().Match(value);
        if (leading.Success) { attributes += " " + leading.Value; value = value[leading.Length..]; }
        return new Cell(text, attributes, value.Trim(), header);
    }

    /// <summary>Découpe sur un séparateur hors liens [[…]], [ … ] et modèles {{…}}.</summary>
    private static List<string> SplitTopLevel(string text, string separator)
    {
        var parts = new List<string>();
        int depth = 0, start = 0;
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (c is '[' or '{') depth++;
            else if (c is ']' or '}') depth = Math.Max(0, depth - 1);
            else if (depth == 0 && string.CompareOrdinal(text, i, separator, 0, separator.Length) == 0)
            {
                parts.Add(text[start..i]);
                i += separator.Length - 1;
                start = i + 1;
            }
        }
        parts.Add(text[start..]);
        return parts;
    }

    private static string ColumnName(string header)
    {
        // Dernier lien vers un article (les images « [[File:…]] » sont ignorées).
        var link = WikiLinkRegex().Matches(header).LastOrDefault(m => !m.Groups[1].Value.Contains(':'));
        return link is not null ? link.Groups[1].Value.Trim() : MarkupRegex().Replace(header, " ").Trim();
    }

    private static (bool Below, double Value)? Percent(string value)
    {
        var clean = MarkupRegex().Replace(RefRegex().Replace(value, ""), "").Replace("'''", "").Replace("''", "").Trim();
        var m = PercentRegex().Match(clean);
        if (!m.Success) return null;
        return (m.Groups[1].Success, double.Parse(m.Groups[2].Value.Replace(',', '.'), CultureInfo.InvariantCulture));
    }

    private static int Digits(string value) =>
        int.TryParse(new string(value.Where(char.IsAsciiDigit).ToArray()), out var n) ? n : 0;

    private static readonly Dictionary<string, int> Months = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Jan"] = 1, ["January"] = 1, ["Feb"] = 2, ["February"] = 2, ["Mar"] = 3, ["March"] = 3,
        ["Apr"] = 4, ["April"] = 4, ["May"] = 5, ["Jun"] = 6, ["June"] = 6, ["Jul"] = 7, ["July"] = 7,
        ["Aug"] = 8, ["August"] = 8, ["Sep"] = 9, ["Sept"] = 9, ["September"] = 9, ["Oct"] = 10, ["October"] = 10,
        ["Nov"] = 11, ["November"] = 11, ["Dec"] = 12, ["December"] = 12
    };

    /// <summary>
    /// Modèle {{Opdrts|13|14|Oct|2026|year}} : « 13–14 oct. 2026 ». Le mois de début est omis quand c'est
    /// le même, ou le précédent si le jour de début dépasse celui de fin ({{Opdrts|24|7|October|2026}}).
    /// </summary>
    public static (DateOnly Start, DateOnly End)? ParseDates(string text)
    {
        var m = OpdrtsRegex().Match(text);
        if (!m.Success) return null;
        var parts = m.Groups[1].Value.Split('|').Select(p => p.Trim()).Where(p => p.Length > 0 && p != "year").ToList();
        var year = parts.Where(p => p.Length == 4 && p.All(char.IsAsciiDigit)).Select(int.Parse).LastOrDefault();
        var days = parts.Where(p => p.Length <= 2 && p.All(char.IsAsciiDigit)).Select(int.Parse).ToList();
        var months = parts.Where(Months.ContainsKey).Select(p => Months[p]).ToList();
        if (year == 0 || days.Count == 0 || months.Count == 0) return null;

        var (endMonth, endDay, startDay) = (months[^1], days[^1], days[0]);
        var startMonth = months.Count > 1 ? months[0] : startDay > endDay ? endMonth - 1 : endMonth;
        var startYear = year;
        if (startMonth < 1) { startMonth = 12; startYear--; }
        else if (startMonth > endMonth) startYear--;
        try
        {
            return (new DateOnly(startYear, startMonth, startDay), new DateOnly(year, endMonth, endDay));
        }
        catch (ArgumentOutOfRangeException)
        {
            return null;
        }
    }

    /// <summary>Retrouve un candidat suivi par son nom complet ou son seul nom de famille.</summary>
    private sealed class NameResolver(IEnumerable<Candidate> candidates)
    {
        private readonly List<(string Id, string Full, string Last)> _all = candidates.Select(c =>
        {
            var i = c.Name.IndexOf(' ');
            return (c.Id, TextKey.Normalize(c.Name), TextKey.Normalize(i < 0 ? c.Name : c.Name[(i + 1)..]));
        }).ToList();

        public string? ByFullName(string name) =>
            _all.FirstOrDefault(c => c.Full == TextKey.Normalize(name)).Id;

        public string? ByLastName(string name)
        {
            var key = TextKey.Normalize(name);
            var matches = _all.Where(c => c.Last == key || c.Full == key).ToList();
            return matches.Count == 1 ? matches[0].Id : null;
        }
    }

    [GeneratedRegex(@"^==\s*([^=].*?)\s*==\s*$")] private static partial Regex Level2Regex();
    [GeneratedRegex(@"^={3,4}\s*(.+?)\s+vs\.?\s+(.+?)\s*={3,4}\s*$")] private static partial Regex DuelHeadingRegex();
    [GeneratedRegex(@"\[(https?://\S+)\s+([^\]]+)\]")] private static partial Regex LinkRegex();
    [GeneratedRegex(@"\{\{\s*Opdrts\s*\|([^}]*)\}\}", RegexOptions.IgnoreCase)] private static partial Regex OpdrtsRegex();
    [GeneratedRegex(@"rowspan\s*=\s*""?(\d+)", RegexOptions.IgnoreCase)] private static partial Regex RowSpanRegex();
    [GeneratedRegex(@"^\s*(?:[\w-]+\s*=\s*""[^""]*""\s*;?""?\s*)+")] private static partial Regex LeadingAttributesRegex();
    [GeneratedRegex(@"\[\[([^\]|]+)(?:\|[^\]]*)?\]\]")] private static partial Regex WikiLinkRegex();
    [GeneratedRegex(@"<ref[^>]*/>|<ref[^>]*>.*?</ref>|\{\{efn[^}]*\}\}", RegexOptions.Singleline)] private static partial Regex RefRegex();
    [GeneratedRegex(@"<[^>]+>|\{\{[^}]*\}\}")] private static partial Regex MarkupRegex();
    [GeneratedRegex(@"^(<)?\s*(\d+(?:[.,]\d+)?)\s*%")] private static partial Regex PercentRegex();
}
