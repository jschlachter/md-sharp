using MdSharp.Rendering;
using MdSharp.Tests.Support;

namespace MdSharp.Tests.Rendering;

/// <summary>PROJECT.md "Output contract" and "Complete-document contract tests" for representative documents.</summary>
public class ContractTests
{
    private static readonly MdSharp.Rendering.RenderResult Result = Render.Page(Fixtures.Text("readme.md"), Fixtures.Path("readme.md"));
    private static readonly string Html = Result.Html;

    [Fact]
    public void Html5DoctypeAndRequiredMetadata()
    {
        Assert.StartsWith("<!DOCTYPE html>\n", Html, StringComparison.Ordinal);
        var dom = Render.Parse(Html);
        Assert.Equal("en", dom.DocumentElement.GetAttribute("lang"));
        Assert.Equal("utf-8", dom.QuerySelector("head > meta[charset]")!.GetAttribute("charset"));
        Assert.Equal("width=device-width, initial-scale=1", dom.QuerySelector("meta[name=viewport]")!.GetAttribute("content"));
        Assert.Equal("Fixture README", dom.Title);
        Assert.NotNull(dom.Body);
    }

    [Fact]
    public void StrictCsp()
    {
        var csp = Render.Parse(Html).QuerySelectorAll("meta[http-equiv]").Single(m => m.GetAttribute("http-equiv") == "Content-Security-Policy");
        Assert.Equal("default-src 'none'; img-src data: https:; style-src 'unsafe-inline'", csp.GetAttribute("content"));
    }

    [Fact]
    public void CspComesBeforeAnyContent()
    {
        var head = Render.Parse(Html).Head!;
        Assert.Equal("Content-Security-Policy", head.Children[1].GetAttribute("http-equiv"));
    }

    [Fact]
    public void ExactlyOneRoot()
    {
        Assert.Equal(1, CountOf(Html, "<html"));
        Assert.Equal(1, CountOf(Html, "</html>"));
        Assert.Equal(1, CountOf(Html, "<head>"));
        Assert.Equal(1, CountOf(Html, "<body>"));
        Assert.EndsWith("</html>\n", Html, StringComparison.Ordinal);
    }

    [Fact]
    public void InlineStylesOnly()
    {
        var dom = Render.Parse(Html);
        Assert.Single(dom.QuerySelectorAll("style"));
        Assert.Empty(dom.QuerySelectorAll("link"));
        Assert.Contains(".markdown-body", dom.QuerySelector("style")!.TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void LightDarkAndPrintCss()
    {
        Assert.Contains("@media (prefers-color-scheme: dark)", HtmlShell.ProductCss, StringComparison.Ordinal);
        Assert.Contains("@media print", HtmlShell.ProductCss, StringComparison.Ordinal);
        Assert.Contains("--base: #eff1f5", HtmlShell.ProductCss, StringComparison.Ordinal); // Latte
        Assert.Contains("--base: #1e1e2e", HtmlShell.ProductCss, StringComparison.Ordinal); // Mocha
    }

    [Fact]
    public void ResponsiveTablesAndFocusStyles()
    {
        Assert.Contains("table { display: block; width: max-content; max-width: 100%; overflow-x: auto;", HtmlShell.ProductCss, StringComparison.Ordinal);
        Assert.Contains("pre {\n  padding: 1rem; overflow-x: auto;", HtmlShell.ProductCss, StringComparison.Ordinal);
        Assert.Contains(":focus-visible", HtmlShell.ProductCss, StringComparison.Ordinal);
        Assert.Contains("@media (max-width: 600px)", HtmlShell.ProductCss, StringComparison.Ordinal);
    }

    [Fact]
    public void NoScriptsAndNoExternalAssets()
    {
        var dom = Render.Parse(Html);
        Assert.Empty(dom.QuerySelectorAll("script, link, iframe, object, embed, base"));
        Assert.DoesNotContain("@import", Html, StringComparison.Ordinal);
        Assert.DoesNotContain("url(", Html, StringComparison.Ordinal);
        Assert.DoesNotContain("mermaid.js", Html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("<script", Html, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Deterministic() => Assert.Equal(Html, Render.Html(Fixtures.Text("readme.md"), Fixtures.Path("readme.md")));

    [Fact]
    public void RepresentativeDocumentHasNoContentErrors() => Assert.Empty(Result.Diagnostics);

    [Fact]
    public void LocalImagesAreEmbeddedAndLinksRewritten()
    {
        var main = Render.Parse(Html).QuerySelector("main")!;
        Assert.Equal(2, main.QuerySelectorAll("img").Length);
        Assert.All(main.QuerySelectorAll("img"), i => Assert.StartsWith("data:image/", i.GetAttribute("src"), StringComparison.Ordinal));
        Assert.Contains(main.QuerySelectorAll("a"), a => a.GetAttribute("href")!.StartsWith("file://", StringComparison.Ordinal) && a.GetAttribute("href")!.EndsWith("/protocols.md#protocols", StringComparison.Ordinal));
    }

    private static int CountOf(string haystack, string needle) =>
        (haystack.Length - haystack.Replace(needle, "", StringComparison.Ordinal).Length) / needle.Length;
}
