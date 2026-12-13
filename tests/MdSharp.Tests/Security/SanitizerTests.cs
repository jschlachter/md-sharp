using MdSharp.Tests.Support;

namespace MdSharp.Tests.Security;

/// <summary>Specific sanitizing behavior: what survives and what is removed.</summary>
public class SanitizerTests
{
    private static AngleSharp.Dom.IElement Content(string markdown) => Render.Dom(markdown).QuerySelector("main")!;

    [Fact]
    public void AllowlistedHtmlSurvives()
    {
        var main = Content("""
            <details open><summary>Sum</summary>

            Body <kbd>Ctrl</kbd> H<sub>2</sub>O x<sup>2</sup><br>

            </details>

            <div align="center"><p align="right">aligned</p></div>

            <picture><source media="(prefers-color-scheme: dark)" srcset="https://example.com/d.png"><img src="https://example.com/l.png" alt="logo" width="100"></picture>
            """);
        Assert.NotNull(main.QuerySelector("details[open] > summary"));
        Assert.Equal("Ctrl", main.QuerySelector("kbd")!.TextContent);
        Assert.NotNull(main.QuerySelector("sub"));
        Assert.NotNull(main.QuerySelector("sup"));
        Assert.NotNull(main.QuerySelector("br"));
        Assert.Equal("center", main.QuerySelector("div[align]")!.GetAttribute("align"));
        Assert.Equal("right", main.QuerySelector("p[align]")!.GetAttribute("align"));
        var source = main.QuerySelector("picture > source")!;
        Assert.Equal("https://example.com/d.png", source.GetAttribute("srcset"));
        Assert.Equal("(prefers-color-scheme: dark)", source.GetAttribute("media"));
        Assert.Equal("100", main.QuerySelector("picture > img")!.GetAttribute("width"));
    }

    [Fact]
    public void ScriptIsRemovedEntirely()
    {
        var main = Content("before\n\n<script>alert('x')</script>\n\nafter");
        Assert.Null(main.QuerySelector("script"));
        Assert.DoesNotContain("alert", main.InnerHtml, StringComparison.Ordinal);
        Assert.Contains("before", main.TextContent, StringComparison.Ordinal);
        Assert.Contains("after", main.TextContent, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("<img src=\"https://example.com/a.png\" onerror=\"alert(1)\">", "img")]
    [InlineData("<details ontoggle=\"alert(1)\"><summary>s</summary></details>", "details")]
    [InlineData("<div onclick=\"alert(1)\">x</div>", "div")]
    public void EventHandlersAreStrippedButElementKept(string html, string tag)
    {
        var element = Content(html).QuerySelector(tag)!;
        Assert.DoesNotContain(element.Attributes, a => a.Name.StartsWith("on", StringComparison.Ordinal));
    }

    [Fact]
    public void JavascriptLinkKeepsTextButLosesHref()
    {
        var a = Content("[click me](javascript:alert(1))").QuerySelector("a");
        Assert.True(a is null || !a.HasAttribute("href"));
        Assert.Contains("click me", Content("[click me](javascript:alert(1))").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void SafeLinksAreKept()
    {
        var hrefs = Content("[a](https://x.test) [b](mailto:a@x.test) [c](docs/guide.md) [d](#top) [e](http://x.test)")
            .QuerySelectorAll("a").Select(a => a.GetAttribute("href"));
        Assert.Contains("https://x.test", hrefs);
        Assert.Contains("mailto:a@x.test", hrefs);
        Assert.Contains("#top", hrefs);
        Assert.Contains("http://x.test", hrefs);
        Assert.Equal(5, hrefs.Count());
    }

    [Fact]
    public void RemoteImageIsKept() =>
        Assert.Equal("https://example.com/a.png", Content("![a](https://example.com/a.png)").QuerySelector("img")!.GetAttribute("src"));

    [Fact]
    public void OnlyDisabledCheckboxInputsSurvive()
    {
        var main = Content("<input type=\"text\" value=\"x\">\n<input type=\"checkbox\">\n\n- [ ] task\n");
        var inputs = main.QuerySelectorAll("input");
        Assert.Equal(2, inputs.Length);
        Assert.All(inputs, i => Assert.Equal("checkbox", i.GetAttribute("type")));
        Assert.All(inputs, i => Assert.True(i.HasAttribute("disabled")));
    }

    [Fact]
    public void StyleAttributeKeepsOnlyTextAlign()
    {
        var div = Content("<div style=\"text-align: center; position: fixed; background: red\">x</div>").QuerySelector("div")!;
        Assert.Equal("text-align: center", div.GetAttribute("style"));
    }

    [Fact]
    public void DisallowedTagsAreRemoved()
    {
        var main = Content("<iframe src=\"https://x.test\"></iframe><form><input type=checkbox></form><style>p{}</style><textarea>t</textarea>");
        Assert.Empty(main.QuerySelectorAll("iframe, form, style, textarea"));
    }

    [Fact]
    public void CodeFenceContentStaysEscapedText()
    {
        var code = Content("```\n</code></pre><script>alert(1)</script>\n```").QuerySelector("pre code")!;
        Assert.Equal("</code></pre><script>alert(1)</script>\n", code.TextContent);
        Assert.Empty(code.Children);
    }

    [Fact]
    public void InfoStringCannotBreakOutOfClassAttribute()
    {
        var main = Content("```\"><script>alert(1)</script>\nx\n```");
        Assert.Null(main.QuerySelector("script"));
        Assert.Single(main.QuerySelectorAll("pre"));
    }

    [Fact]
    public void ForgedSlotTokenIsJustText() =>
        Assert.Contains("mdsharp-slot-0000-0", Content("mdsharp-slot-0000-0\n\n```\ncode\n```").TextContent, StringComparison.Ordinal);
}
