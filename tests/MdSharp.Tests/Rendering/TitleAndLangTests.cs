using MdSharp.Tests.Support;

namespace MdSharp.Tests.Rendering;

public class TitleAndLangTests
{
    private static string Title(string markdown, string path = "/docs/my-file.md") => Render.Dom(markdown, path).Title!;

    [Fact]
    public void FrontMatterTitleWins() => Assert.Equal("From FM", Title("---\ntitle: From FM\n---\n# Heading\n"));

    [Fact]
    public void FirstH1AsPlainText() =>
        Assert.Equal("Hello World code link x", Title("## Not this\n\n# Hello **World** `code` [link](https://x.test) <span>x</span>\n\n# Second\n"));

    [Fact]
    public void FilenameFallback() => Assert.Equal("my-file", Title("## Only h2\n"));

    [Fact]
    public void TitleIsEscaped()
    {
        var html = Render.Html("---\ntitle: </title><script>alert(1)</script>\n---\nx\n");
        Assert.Contains("<title>&lt;/title&gt;", html, StringComparison.Ordinal);
    }

    [Fact]
    public void LangFromFrontMatter() =>
        Assert.Equal("pt-BR", Render.Dom("---\nlang: pt-BR\n---\nx").DocumentElement.GetAttribute("lang"));

    [Fact]
    public void LangDefaultsToEn() => Assert.Equal("en", Render.Dom("x").DocumentElement.GetAttribute("lang"));

    [Fact]
    public void LangIsEscaped() =>
        Assert.Equal("x\" onload=\"y", Render.Dom("---\nlang: x\" onload=\"y\n---\nx").DocumentElement.GetAttribute("lang"));
}
