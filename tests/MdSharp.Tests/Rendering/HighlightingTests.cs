using MdSharp.Tests.Support;

namespace MdSharp.Tests.Rendering;

/// <summary>Behavior of syntax highlighting, checked semantically rather than by exact token output.</summary>
public class HighlightingTests
{
    private static AngleSharp.Html.Dom.IHtmlDocument Dom(string language, string code) => Render.Dom($"```{language}\n{code}\n```\n");

    [Theory]
    [InlineData("csharp", "public class Foo { int Bar() => 42; }", "class")]
    [InlineData("cs", "var x = \"text\";", "var")]
    [InlineData("js", "const answer = () => 42; // comment", "const")]
    [InlineData("javascript", "function f() { return null; }", "function")]
    [InlineData("python", "def greet(name):\n    return f\"hi {name}\"", "def")]
    [InlineData("py", "import os", "import")]
    [InlineData("bash", "for f in *.md; do echo \"$f\"; done", "for")]
    [InlineData("sh", "if [ -n \"$X\" ]; then exit 1; fi", "if")]
    [InlineData("json", "{\"key\": [1, true, null]}", "true")]
    [InlineData("yaml", "key: value # comment", "comment")]
    [InlineData("TypeScript", "let x: number = 1;", "number")]
    public void KnownLanguagesProduceTokenSpans(string language, string code, string token)
    {
        var codeElement = Dom(language, code).QuerySelector("pre > code")!;
        Assert.Equal($"language-{language}", codeElement.ClassName);
        Assert.NotEmpty(codeElement.QuerySelectorAll("span[class^=hl]"));
        Assert.Contains(codeElement.QuerySelectorAll("span"), s => s.TextContent.Contains(token, StringComparison.Ordinal));
        Assert.Equal(code + "\n", codeElement.TextContent);
    }

    [Fact]
    public void KeywordColorsSwitchBetweenLatteAndMocha()
    {
        var dom = Dom("csharp", "public class Foo {}");
        var keyword = dom.QuerySelectorAll("pre span").First(s => s.TextContent == "class").ClassName!;
        var css = dom.QuerySelector("style")!.TextContent;
        var darkStart = css.LastIndexOf("@media (prefers-color-scheme: dark)", StringComparison.Ordinal);
        Assert.Contains($".{keyword} {{ color: #8839ef;", css[..darkStart], StringComparison.Ordinal);   // Latte mauve
        Assert.Contains($".{keyword} {{ color: #cba6f7;", css[darkStart..], StringComparison.Ordinal);   // Mocha mauve
    }

    [Fact]
    public void CommentsAreItalic()
    {
        var dom = Dom("csharp", "// note");
        var comment = dom.QuerySelector("pre span")!.ClassName!;
        Assert.Matches($@"\.{comment} \{{ color: #[0-9a-f]{{6}}; font-style: italic; \}}", dom.QuerySelector("style")!.TextContent);
    }

    [Theory]
    [InlineData("notalanguage")]
    [InlineData("mermaidish")]
    public void UnknownLanguageIsPlainAndEscaped(string language)
    {
        var codeElement = Dom(language, "<b>bold</b> & stuff").QuerySelector("pre > code")!;
        Assert.Equal($"language-{language}", codeElement.ClassName);
        Assert.Empty(codeElement.Children);
        Assert.Equal("<b>bold</b> & stuff\n", codeElement.TextContent);
    }

    [Fact]
    public void NoLanguageIsPlain()
    {
        var codeElement = Render.Dom("```\nplain <x>\n```\n").QuerySelector("pre > code")!;
        Assert.Null(codeElement.GetAttribute("class"));
        Assert.Empty(codeElement.Children);
    }

    [Fact]
    public void HighlightingCssIsInlineAndOnlyWhenNeeded()
    {
        var with = Dom("csharp", "class A {}");
        Assert.Contains(".hl0 {", with.QuerySelector("style")!.TextContent, StringComparison.Ordinal);
        Assert.Empty(with.QuerySelectorAll("link, script"));

        var without = Render.Dom("no code here");
        Assert.DoesNotContain(".hl0", without.QuerySelector("style")!.TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void CodeCannotBreakOutOfItsMarkup()
    {
        var code = "var s = \"</code></pre><script>alert(1)</script><pre><code>\";";
        var dom = Dom("csharp", code);
        Assert.Empty(dom.QuerySelectorAll("script"));
        Assert.Single(dom.QuerySelectorAll("pre"));
        Assert.Equal(code + "\n", dom.QuerySelector("pre > code")!.TextContent);
        Assert.All(dom.QuerySelectorAll("pre span"), s => Assert.Empty(s.Children));
    }

    [Fact]
    public void MultiLineStateCarriesAcrossLines()
    {
        var dom = Dom("csharp", "/* start\nstill comment\nend */ int x;");
        var css = dom.QuerySelector("style")!.TextContent;
        var middle = dom.QuerySelectorAll("pre span").First(s => s.TextContent.Contains("still comment", StringComparison.Ordinal));
        Assert.Matches($@"\.{middle.ClassName} \{{[^}}]*font-style: italic", css);
    }

    [Fact]
    public void ClassNumberingIsDeterministic() =>
        Assert.Equal(Render.Html("```js\nlet a = 1;\n```\n```csharp\nclass B {}\n```\n"), Render.Html("```js\nlet a = 1;\n```\n```csharp\nclass B {}\n```\n"));
}
