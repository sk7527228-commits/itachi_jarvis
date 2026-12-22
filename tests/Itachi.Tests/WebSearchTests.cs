using Itachi.Service;

namespace Itachi.Tests;

public class WebSearchTests
{
    const string Lite = """
        <table class="results">
        <tr><td colspan="2"><a rel="udg" class="result-link" href="https://example.com/first">First &amp; Foremost</a></td></tr>
        <tr><td colspan="2"><a class="result-snippet" href="https://example.com/first">The first <b>result</b> snippet.</a></td></tr>
        <tr><td colspan="2"><a class="result-url" href="https://example.com/first">example.com</a></td></tr>
        <tr><td colspan="2"><a rel="udg" class="result-link" href="https://second.example.org/page">Second</a></td></tr>
        <tr><td colspan="2"><div class="result-snippets">Second snippet here.</div></td></tr>
        </table>
        """;

    const string Full = """
        <div class="result web-result">
          <a rel="nofollow" class="result__a" href="//duckduckgo.com/l/?uddg=https%3A%2F%2Fexample.com%2Fstory%3Fa%3D1%26b%3D2&amp;rut=abc">A Story</a>
          <a class="result__snippet" rel="nofollow" href="//duckduckgo.com/l/?uddg=https%3A%2F%2Fexample.com%2Fstory">Story snippet &quot;quoted&quot; here</a>
          <a class="result__url" rel="nofollow" href="//duckduckgo.com/l/?uddg=https%3A%2F%2Fexample.com%2Fstory">example.com</a>
        </div>
        """;

    [Fact] public void Lite_page_pairs_titles_with_snippets()
    {
        var hits = WebSearch.Parse(Lite);
        Assert.Equal(2, hits.Count);
        Assert.Equal(("First & Foremost", "https://example.com/first", "The first result snippet."), (hits[0].Title, hits[0].Url, hits[0].Snippet));
        Assert.Equal(("Second", "https://second.example.org/page", "Second snippet here."), (hits[1].Title, hits[1].Url, hits[1].Snippet));
    }

    [Fact] public void Full_page_unwraps_the_redirect()
    {
        var hits = WebSearch.Parse(Full);
        var hit = Assert.Single(hits);
        Assert.Equal("A Story", hit.Title);
        Assert.Equal("https://example.com/story?a=1&b=2", hit.Url);
        Assert.Equal("Story snippet \"quoted\" here", hit.Snippet);
    }

    [Fact] public void Duplicates_and_internal_links_are_dropped()
    {
        var page = Lite.Replace("https://second.example.org/page", "https://example.com/first/")
            + "<a rel=\"udg\" class=\"result-link\" href=\"//duckduckgo.com/l/?rut=xyz\">Internal</a>";
        var hits = WebSearch.Parse(page);
        Assert.Single(hits);
    }

    [Fact] public void Empty_page_has_no_hits() => Assert.Empty(WebSearch.Parse(""));

    [Fact] public void Only_so_many_are_kept()
    {
        var page = string.Concat(Enumerable.Range(1, 12).Select(i => $"<a rel=\"udg\" class=\"result-link\" href=\"https://example.com/{i}\">Result {i}</a>"));
        Assert.Equal(8, WebSearch.Parse(page).Count);
    }
}
