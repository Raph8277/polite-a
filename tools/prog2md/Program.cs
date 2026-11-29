// Convertit le texte extrait (PdfPig, "=== PAGE n") du programme des Écologistes en Markdown + JSON des mesures.
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

var (input, mdOut, jsonOut, sourceUrl) = (args[0], args[1], args[2], args[3]);
var raw = File.ReadAllText(input).Replace("\r", "");
var pages = new SortedDictionary<int, List<string>>();
foreach (Match m in Regex.Matches(raw, @"=== PAGE (\d+)\n(.*?)(?=\n=== PAGE |\z)", RegexOptions.Singleline))
{
    var lines = m.Groups[2].Value.Split('\n').Select(l => l.TrimEnd()).ToList();
    if (lines.Count > 0 && lines[0].Trim() == m.Groups[1].Value) lines.RemoveAt(0); // numéro de page
    pages[int.Parse(m.Groups[1].Value)] = lines;
}

// ---- Sommaire (pages 11-12) ------------------------------------------------------------------
var parts = new List<(string Roman, string Title)>();
var chapters = new List<Chapter>();
string? pending = null;
foreach (var l0 in pages[11].Concat(pages[12]))
{
    var l = Regex.Replace(l0, @"\s+", " ").Trim();
    if (l == "" || l.StartsWith("Sommaire") || l.StartsWith("Avant-propos")) continue;
    var p = Regex.Match(l, @"^(I|II|III|IV|V|VI|VII|VIII)\. (.+)$");
    if (p.Success) { parts.Add((p.Groups[1].Value, p.Groups[2].Value)); pending = null; continue; }
    if (pending is not null) { l = pending + " " + l; pending = null; }
    var c = Regex.Match(l, @"^(\d+) +(.+?) +(\d+)$");
    if (!c.Success) { pending = l; continue; }
    // numérotation séquentielle : le sommaire imprime deux fois « 45 »
    chapters.Add(new Chapter(chapters.Count + 1, c.Groups[2].Value.Trim(), int.Parse(c.Groups[3].Value), parts.Count));
}
Console.WriteLine($"{parts.Count} parties, {chapters.Count} chapitres");

// ---- Pages de titre des parties ----------------------------------------------------------------
var lastPage = pages.Keys.Max();
var partStarts = new Dictionary<int, int>();
foreach (var (num, lines) in pages)
{
    if (num < 13) continue;
    var found = lines.Select(l => Regex.Match(l.Trim(), @"^PARTIE ([IVX]+)\.$")).Where(m => m.Success)
        .Select(m => parts.FindIndex(p => p.Roman == m.Groups[1].Value) + 1).ToList();
    if (found.Count > 0) partStarts.TryAdd(found.Max(), num); // les titres répètent les parties précédentes
}

// ---- Rendu -----------------------------------------------------------------------------------
var md = new StringBuilder();
var measures = new List<Measure>();
md.AppendLine("# Pour une prospérité écologique — Le nouveau programme des Écologistes");
md.AppendLine();
md.AppendLine("> Programme adopté par Les Écologistes en juillet 2026, plateforme de Marine Tondelier pour la présidentielle 2027.  ");
md.AppendLine($"> Source officielle : [PDF, 208 pages]({sourceUrl}). Conversion automatique depuis le PDF :");
md.AppendLine("> en cas de doute, le PDF fait foi. Les mentions « p. » renvoient aux pages du PDF.");
md.AppendLine();
md.AppendLine("## Sommaire");
md.AppendLine();
md.AppendLine("- [Avant-propos](#avant-propos)");
for (var i = 0; i < parts.Count; i++)
{
    md.AppendLine($"- **Partie {parts[i].Roman}. {parts[i].Title}**");
    foreach (var ch in chapters.Where(c => c.Part == i + 1))
        md.AppendLine($"  - [{ch.Number}. {ch.Title}](#{Anchor($"{ch.Number}. {ch.Title}")})");
}
md.AppendLine();

md.AppendLine("## Avant-propos");
md.AppendLine();
Prose(Enumerable.Range(2, 9).SelectMany(p => pages[p]).SkipWhile(l => l.Trim() == "Avant-propos").ToList(), md);

for (var pi = 1; pi <= parts.Count; pi++)
{
    md.AppendLine($"## Partie {parts[pi - 1].Roman}. {parts[pi - 1].Title}");
    md.AppendLine();
    var partChapters = chapters.Where(c => c.Part == pi).ToList();
    if (partStarts.TryGetValue(pi, out var titlePage))
    {
        var partIntro = Enumerable.Range(titlePage + 1, Math.Max(0, partChapters[0].Page - titlePage - 1))
            .Where(pages.ContainsKey).SelectMany(p => pages[p]).ToList();
        Prose(partIntro, md);
    }

    foreach (var ch in partChapters)
    {
        var next = chapters.FirstOrDefault(c => c.Number == ch.Number + 1);
        var end = next is null ? lastPage : next.Page - 1;
        if (partStarts.TryGetValue(pi + 1, out var nextPart) && nextPart <= end) end = nextPart - 1;

        md.AppendLine($"### {ch.Number}. {ch.Title}");
        md.AppendLine();
        md.AppendLine($"*p. {ch.Page}*");
        md.AppendLine();

        var titleKey = Norm(ch.Title);
        var body = new List<(string Line, int Page)>();
        for (var p = ch.Page; p <= end; p++)
        {
            if (!pages.TryGetValue(p, out var lines)) continue;
            var ls = lines.Where(l => !IsRunningHeader(l, ch.Number, titleKey)).ToList();
            if (p == ch.Page)
            {
                // Numéro du chapitre puis titre sur plusieurs lignes.
                var k = 0;
                while (k < ls.Count && ls[k].Trim().Length == 0) k++;
                if (k < ls.Count && ls[k].Trim() == ch.Number.ToString()) k++;
                var acc = "";
                while (k < ls.Count && Norm(acc) != titleKey && titleKey.StartsWith(Norm(acc + ls[k]))) { acc += ls[k]; k++; }
                ls = ls.Skip(k).ToList();
            }
            body.AddRange(ls.Select(l => (l, p)));
        }

        // Introduction, puis mesures numérotées. Certaines mesures en encadré sortent du PDF hors de
        // l'ordre (la 1 après la 5) : on accepte tout numéro pas encore vu, puis on retrie.
        var seen = new HashSet<int>();
        var intro = new List<string>();
        var chapterMeasures = new List<Measure>();
        Measure? current = null;
        var currentLines = new List<string>();
        foreach (var (line, page) in body)
        {
            var m = Regex.Match(line.Trim(), @"^(\d{1,2})\.\s*([\p{Lu}\[«].*)$");
            if (m.Success && int.Parse(m.Groups[1].Value) is var n and >= 1 and <= 30 && seen.Add(n))
            {
                FlushMeasure();
                current = new Measure(ch.Number, ch.Title, parts[pi - 1].Title, n, "", "", page);
                currentLines = [m.Groups[2].Value];
                continue;
            }
            if (current is null) intro.Add(line); else currentLines.Add(line);
        }
        FlushMeasure();
        if (intro.Count > 0) Prose(intro, md);
        foreach (var measure in chapterMeasures.OrderBy(x => x.N))
        {
            measures.Add(measure);
            md.AppendLine($"{measure.N}. **{Md(measure.Title)}**{(measure.Text.Length > 0 ? " " + Md(measure.Text) : "")} *(p. {measure.Page})*");
        }
        md.AppendLine();
        var missing = Enumerable.Range(1, seen.Count == 0 ? 0 : seen.Max()).Except(seen).ToList();
        if (seen.Count == 0 || missing.Count > 0) Console.WriteLine($"  ! chapitre {ch.Number} : {seen.Count} mesures, manquantes : {string.Join(",", missing)}");

        void FlushMeasure()
        {
            if (current is null) return;
            var text = Join(currentLines);
            var cut = Regex.Match(text, @"^(.+?[.!?])(\s+|$)(.*)$", RegexOptions.Singleline);
            var (title, rest) = cut.Success ? (cut.Groups[1].Value, cut.Groups[3].Value.Trim()) : (text, "");
            chapterMeasures.Add(current with { Title = title, Text = rest });
            current = null;
        }
    }
}

File.WriteAllText(mdOut, md.ToString(), new UTF8Encoding(false));
File.WriteAllText(jsonOut, JsonSerializer.Serialize(measures, new JsonSerializerOptions
{
    WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
}), new UTF8Encoding(false));
Console.WriteLine($"{measures.Count} mesures ; {md.Length} caractères de Markdown");
foreach (var g in measures.GroupBy(m => m.Chapter)) Console.Write($"{g.Key}:{g.Count()} ");
Console.WriteLine();

// ---- Utilitaires -----------------------------------------------------------------------------
static string Norm(string s)
{
    var sb = new StringBuilder();
    foreach (var ch in s.Replace('’', '\'').Normalize(NormalizationForm.FormD))
        if (char.IsLetterOrDigit(ch)) sb.Append(char.ToLowerInvariant(ch));
    return sb.ToString();
}

static bool IsRunningHeader(string line, int number, string titleKey)
{
    var m = Regex.Match(line.Trim(), @"^(\d+)\.\s*(.+)$");
    if (!m.Success || int.Parse(m.Groups[1].Value) != number) return false;
    var key = Norm(m.Groups[2].Value); // le rappel peut être tronqué (« +4° » pour « +4°C »)
    return key == titleKey || (titleKey.StartsWith(key) && key.Length >= titleKey.Length * 0.8);
}

static string Join(IEnumerable<string> lines)
{
    var sb = new StringBuilder();
    foreach (var raw in lines)
    {
        var l = Regex.Replace(raw.Trim(), @"\s+", " ");
        if (l.Length == 0) continue;
        if (sb.Length > 0)
        {
            // césure « planifica- / tion » : on recolle ; sinon une espace
            if (sb[^1] == '-' && char.IsLower(l[0]) && sb.Length > 1 && char.IsLower(sb[^2])) sb.Length--;
            else sb.Append(' ');
        }
        sb.Append(l);
    }
    return sb.ToString();
}

// Texte courant : paragraphes (ligne courte qui finit une phrase) et intertitres
// (ligne courte sans ponctuation finale, après une fin de phrase, suivie d'une majuscule).
static void Prose(List<string> lines, StringBuilder md)
{
    var para = new List<string>();
    var clean = lines.Select(l => Regex.Replace(l.Trim(), @"\s+", " ")).Where(l => l.Length > 0).ToList();
    for (var i = 0; i < clean.Count; i++)
    {
        var l = clean[i];
        var prevEnds = para.Count == 0 || Regex.IsMatch(para[^1], @"[.!?»:;…)]$");
        var nextUpper = i + 1 < clean.Count && char.IsUpper(clean[i + 1][0]);
        var isHeading = prevEnds && nextUpper && l.Length < 80 && !Regex.IsMatch(l, @"[.!?,;:…]$")
                        && char.IsUpper(l[0]) && l.Split(' ').Length >= 2;
        if (isHeading)
        {
            Emit();
            md.AppendLine($"#### {Md(l)}");
            md.AppendLine();
            continue;
        }
        para.Add(l);
        if (Regex.IsMatch(l, @"[.!?»…]$") && l.Length < 50) Emit();
    }
    Emit();

    void Emit()
    {
        if (para.Count == 0) return;
        md.AppendLine(Md(Join(para)));
        md.AppendLine();
        para.Clear();
    }
}

static string Md(string s) => Regex.Replace(s, @"([*_`#\[\]])", @"\$1");

static string Anchor(string heading)
{
    var sb = new StringBuilder();
    foreach (var ch in heading.ToLowerInvariant())
    {
        if (char.IsLetterOrDigit(ch) || ch == '-' || ch == '_') sb.Append(ch);
        else if (ch == ' ') sb.Append('-');
    }
    return sb.ToString();
}

record Chapter(int Number, string Title, int Page, int Part);
record Measure(int Chapter, string ChapterTitle, string Part, int N, string Title, string Text, int Page);
