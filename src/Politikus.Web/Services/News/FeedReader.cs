using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Politikus.Web.Services.News;

/// <summary>Un article tel que lu dans un flux, avant étiquetage et stockage.</summary>
public sealed record FeedEntry(string Url, string Title, string? Summary, DateTime PublishedUtc);

/// <summary>Résultat d'une lecture : <see cref="NotModified"/> si le flux n'a pas changé depuis la dernière fois.</summary>
public sealed record FeedFetchResult(IReadOnlyList<FeedEntry> Entries, bool NotModified);

/// <summary>Validateurs HTTP (ETag, Last-Modified) mémorisés par flux, pour des requêtes conditionnelles.</summary>
public sealed class FeedValidatorCache
{
    public ConcurrentDictionary<string, (string? ETag, DateTimeOffset? LastModified)> Entries { get; } = new();
}

/// <summary>Télécharge et lit des flux RSS 2.0 ou Atom, de façon tolérante (dates et HTML hétérogènes).</summary>
public sealed partial class FeedReader(HttpClient http, FeedValidatorCache cache)
{
    public async Task<FeedFetchResult> FetchAsync(string url, int maxItems, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        if (cache.Entries.TryGetValue(url, out var v))
        {
            if (v.ETag is not null) request.Headers.TryAddWithoutValidation("If-None-Match", v.ETag);
            if (v.LastModified is { } lm) request.Headers.IfModifiedSince = lm;
        }

        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        if (response.StatusCode == HttpStatusCode.NotModified)
            return new FeedFetchResult([], NotModified: true);
        response.EnsureSuccessStatusCode();

        cache.Entries[url] = (response.Headers.ETag?.ToString(), response.Content.Headers.LastModified);

        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        var doc = await XDocument.LoadAsync(stream, LoadOptions.None, ct);
        return new FeedFetchResult(Parse(doc).Take(maxItems).ToList(), NotModified: false);
    }

    /// <summary>Lit les entrées d'un document RSS 2.0 (rss/channel/item) ou Atom (feed/entry).</summary>
    public static IEnumerable<FeedEntry> Parse(XDocument doc)
    {
        var root = doc.Root;
        if (root is null) yield break;

        if (root.Name.LocalName == "feed") // Atom
        {
            foreach (var e in root.Elements().Where(x => x.Name.LocalName == "entry"))
            {
                var link = e.Elements().Where(x => x.Name.LocalName == "link")
                    .OrderBy(x => (string?)x.Attribute("rel") is null or "alternate" ? 0 : 1)
                    .Select(x => (string?)x.Attribute("href")).FirstOrDefault();
                var entry = Create(link, Child(e, "title"), Child(e, "summary") ?? Child(e, "content"),
                    Child(e, "published") ?? Child(e, "updated"));
                if (entry is not null) yield return entry;
            }
            yield break;
        }

        foreach (var item in root.Descendants().Where(x => x.Name.LocalName == "item"))
        {
            var link = Child(item, "link");
            var guid = item.Elements().FirstOrDefault(x => x.Name.LocalName == "guid");
            if (string.IsNullOrWhiteSpace(link) && guid is not null && (string?)guid.Attribute("isPermaLink") != "false")
                link = guid.Value;
            var entry = Create(link, Child(item, "title"), Child(item, "description"), Child(item, "pubDate") ?? Child(item, "date"));
            if (entry is not null) yield return entry;
        }
    }

    private static string? Child(XElement e, string localName) =>
        e.Elements().FirstOrDefault(x => x.Name.LocalName == localName)?.Value;

    private static FeedEntry? Create(string? link, string? title, string? summary, string? date)
    {
        link = link?.Trim();
        title = Clean(title);
        if (string.IsNullOrEmpty(link) || string.IsNullOrEmpty(title) ||
            !Uri.TryCreate(link, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https"))
            return null;
        return new FeedEntry(uri.ToString(), title, Truncate(Clean(summary), 280), ParseDate(date) ?? DateTime.UtcNow);
    }

    /// <summary>Retire les balises HTML, décode les entités et normalise les espaces.</summary>
    public static string? Clean(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        var noTags = TagRegex().Replace(text, " ");
        var decoded = WebUtility.HtmlDecode(noTags);
        var collapsed = SpaceRegex().Replace(decoded, " ").Trim();
        return collapsed.Length == 0 ? null : collapsed;
    }

    public static string? Truncate(string? text, int max)
    {
        if (text is null || text.Length <= max) return text;
        var cut = text.LastIndexOf(' ', max);
        return text[..(cut > max / 2 ? cut : max)].TrimEnd(',', ';', ':', ' ') + "…";
    }

    private static readonly string[] DateFormats =
    [
        "ddd, dd MMM yyyy HH:mm:ss zzz", "ddd, d MMM yyyy HH:mm:ss zzz",
        "ddd, dd MMM yyyy HH:mm:ss 'GMT'", "ddd, d MMM yyyy HH:mm:ss 'GMT'",
        "ddd, dd MMM yyyy HH:mm zzz", "dd MMM yyyy HH:mm:ss zzz"
    ];

    /// <summary>Dates RFC 822 (RSS) ou ISO 8601 (Atom), y compris les fuseaux « +0200 » ; null si illisible.</summary>
    public static DateTime? ParseDate(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var s = value.Trim();
        // « +0200 » → « +02:00 » pour le format zzz
        s = OffsetRegex().Replace(s, m => $"{m.Groups[1].Value}{m.Groups[2].Value}:{m.Groups[3].Value}");
        if (DateTimeOffset.TryParseExact(s, DateFormats, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces | DateTimeStyles.AssumeUniversal, out var exact))
            return exact.UtcDateTime;
        if (DateTimeOffset.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces | DateTimeStyles.AssumeUniversal, out var any))
            return any.UtcDateTime;
        return null;
    }

    [GeneratedRegex("<[^>]+>")] private static partial Regex TagRegex();
    [GeneratedRegex(@"\s+")] private static partial Regex SpaceRegex();
    [GeneratedRegex(@"([+-])(\d{2})(\d{2})$")] private static partial Regex OffsetRegex();
}
