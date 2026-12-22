using System.Net;
using System.Text.RegularExpressions;

namespace Itachi.Service;

public sealed record Hit(string Title, string Url, string Snippet);

/// <summary>
/// A web search that needs no key: DuckDuckGo's Lite and HTML pages. Results are strangers' text, so callers wrap
/// them as information, never as instructions. The parser is kept apart from the fetch so it can be tested on
/// saved pages, and it pairs titles with the snippet that follows them in the document, whichever of the two
/// layouts DuckDuckGo serves.
/// </summary>
public static partial class WebSearch
{
    // One anchor with a href, or one snippet div. Class names decide what each piece is.
    [GeneratedRegex(@"(?<a><a\b[^>]*?href\s*=\s*(?:""(?<ah>[^""]+)""|'(?<ah2>[^']+)')[^>]*>(?<at>.*?)</a>)|(?<d><div\b[^>]*?class\s*=\s*(?:""(?<dc>[^""]*)""|'(?<dc2>[^']*)')[^>]*>(?<dt>.*?)</div>)", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex Pieces();

    [GeneratedRegex(@"<[^>]+>")] private static partial Regex Tags();
    [GeneratedRegex(@"\s+")] private static partial Regex Spaces();
    [GeneratedRegex(@"^https?://", RegexOptions.IgnoreCase)] private static partial Regex Scheme();

    /// <summary>Searches once, trying the light page first and the full page only when it comes back empty.</summary>
    public static async Task<List<Hit>> Search(string query, CancellationToken c = default)
    {
        if (string.IsNullOrWhiteSpace(query)) return [];
        var q = Uri.EscapeDataString(query.Trim());
        var hits = Parse(await Try($"https://lite.duckduckgo.com/lite/?q={q}&kl=us-en", c));
        return hits.Count > 0 ? hits : Parse(await Try($"https://html.duckduckgo.com/html/?q={q}", c));
    }

    static async Task<string> Try(string url, CancellationToken c)
    {
        try { return await Web.Text(url, 2_000_000, c); }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or InvalidDataException or ArgumentException) { return ""; }
    }

    /// <summary>Reads the ranked results out of a DuckDuckGo page, best first, at most <paramref name="max"/>.</summary>
    public static List<Hit> Parse(string html, int max = 8)
    {
        var hits = new List<Hit>(); (string Title, string Url)? pending = null; string? snippet = null;
        void Flush()
        {
            if (pending is { } p && p.Title.Length > 0 && Scheme().IsMatch(p.Url) && !p.Url.Contains("duckduckgo.com", StringComparison.OrdinalIgnoreCase))
                if (!hits.Any(h => Key(h.Url) == Key(p.Url)) && hits.Count < max) hits.Add(new(p.Title, p.Url, snippet ?? ""));
            pending = null; snippet = null;
        }
        foreach (Match m in Pieces().Matches(html))
        {
            string cls = "", text = "", href = "";
            if (m.Groups["a"].Success)
            {
                var tag = m.Value[..m.Value.IndexOf('>') + 1]; cls = ClassOf(tag); href = m.Groups["ah"].Success ? m.Groups["ah"].Value : m.Groups["ah2"].Value; text = m.Groups["at"].Value;
            }
            else { cls = m.Groups["dc"].Success ? m.Groups["dc"].Value : m.Groups["dc2"].Value; text = m.Groups["dt"].Value; }
            if (cls.Contains("result-url", StringComparison.OrdinalIgnoreCase) || cls.Contains("result__url", StringComparison.OrdinalIgnoreCase)) continue;
            if (cls.Contains("result-link", StringComparison.OrdinalIgnoreCase) || cls.Contains("result__a", StringComparison.OrdinalIgnoreCase))
            {
                Flush(); var url = Unwrap(href); if (url.Length > 0) pending = (Clean(text), url);
            }
            else if ((cls.Contains("result-snippet", StringComparison.OrdinalIgnoreCase) || cls.Contains("result__snippet", StringComparison.OrdinalIgnoreCase) || cls.Contains("result-snippets", StringComparison.OrdinalIgnoreCase)) && pending != null && snippet == null)
                snippet = Clean(text);
        }
        Flush();
        return hits;
    }

    static string ClassOf(string tag)
    {
        var m = Regex.Match(tag, @"class\s*=\s*(?:""([^""]*)""|'([^']*)')", RegexOptions.IgnoreCase);
        return m.Success ? m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value : "";
    }

    /// <summary>Unwraps a DuckDuckGo redirect ("//duckduckgo.com/l/?uddg=...") to the address it hides.</summary>
    static string Unwrap(string href)
    {
        href = WebUtility.HtmlDecode(href.Trim());
        var q = href.Contains("uddg=", StringComparison.Ordinal) ? Query(href, "uddg") : null;
        if (q is { Length: > 0 }) href = q;
        if (href.StartsWith("//", StringComparison.Ordinal)) href = "https:" + href;
        return Scheme().IsMatch(href) ? href.TrimEnd('.', ',', ';') : "";
    }

    static string? Query(string url, string name)
    {
        foreach (var pair in url.Split('?').Skip(1).FirstOrDefault(string.Empty).Split('&'))
        {
            var kv = pair.Split('=', 2);
            if (kv.Length == 2 && kv[0].Equals(name, StringComparison.OrdinalIgnoreCase)) return Uri.UnescapeDataString(kv[1].Replace('+', ' '));
        }
        return null;
    }

    static string Clean(string s) => Spaces().Replace(WebUtility.HtmlDecode(Tags().Replace(s, " ")), " ").Trim();
    static string Key(string url) => Uri.TryCreate(url, UriKind.Absolute, out var u) ? $"{u.Scheme}://{u.Host.ToLowerInvariant()}{u.AbsolutePath.TrimEnd('/')}" : url;
}
