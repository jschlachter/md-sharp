using MdSharp.Tests.Support;

namespace MdSharp.Tests.Rendering;

/// <summary>Every syntax item in PROJECT.md "Markdown and GFM", through the real pipeline.</summary>
public class MarkdownFeatureTests
{
    private static AngleSharp.Dom.IElement Content(string markdown) => Render.Dom(markdown).QuerySelector("main")!;

    [Fact]
    public void Headings()
    {
        var main = Content("# One\n\n## Two\n\n###### Six\n\nSetext\n======\n");
        Assert.Equal(["H1", "H2", "H6", "H1"], main.QuerySelectorAll("h1, h2, h6").Select(e => e.TagName));
    }

    [Fact]
    public void ParagraphsAndLineBreaks()
    {
        var main = Content("one  \ntwo\\\nthree\n\nnext");
        Assert.Equal(2, main.QuerySelectorAll("p").Length);
        Assert.Equal(2, main.QuerySelectorAll("p br").Length);
    }

    [Fact]
    public void Emphasis()
    {
        var main = Content("*em* _em_ **strong** __strong__ ***both***");
        Assert.Equal(3, main.QuerySelectorAll("em").Length);
        Assert.Equal(3, main.QuerySelectorAll("strong").Length);
    }

    [Fact]
    public void LinksAndImages()
    {
        var main = Content("[site](https://example.com \"T\") ![alt](https://example.com/a.png)");
        var a = main.QuerySelector("a")!;
        Assert.Equal("https://example.com", a.GetAttribute("href"));
        Assert.Equal("T", a.GetAttribute("title"));
        Assert.Equal("alt", main.QuerySelector("img")!.GetAttribute("alt"));
    }

    [Fact]
    public void Blockquote() => Assert.Equal("quote", Content("> quote").QuerySelector("blockquote p")!.TextContent);

    [Fact]
    public void Lists()
    {
        var main = Content("- a\n- b\n\n1. one\n2. two\n3. three\n");
        Assert.Equal(2, main.QuerySelectorAll("ul > li").Length);
        Assert.Equal(3, main.QuerySelectorAll("ol > li").Length);
    }

    [Fact]
    public void Tables()
    {
        var main = Content("| a | b |\n|:--|--:|\n| 1 | 2 |\n");
        Assert.Equal(2, main.QuerySelectorAll("table thead th").Length);
        Assert.Equal("2", main.QuerySelector("tbody td:last-child")!.TextContent);
        Assert.Contains("right", main.QuerySelector("tbody td:last-child")!.GetAttribute("style"), StringComparison.Ordinal);
    }

    [Fact]
    public void TaskLists()
    {
        var boxes = Content("- [x] done\n- [ ] todo\n").QuerySelectorAll("li.task-list-item input[type=checkbox]");
        Assert.Equal(2, boxes.Length);
        Assert.True(boxes[0].HasAttribute("checked"));
        Assert.False(boxes[1].HasAttribute("checked"));
        Assert.All(boxes, b => Assert.True(b.HasAttribute("disabled")));
    }

    [Fact]
    public void Strikethrough() => Assert.Equal("gone", Content("~~gone~~").QuerySelector("del")!.TextContent);

    [Fact]
    public void Autolinks()
    {
        var hrefs = Content("see https://example.com and www.example.org and <https://x.test>").QuerySelectorAll("a").Select(a => a.GetAttribute("href"));
        Assert.Equal(["https://example.com", "http://www.example.org", "https://x.test"], hrefs);
    }

    [Fact]
    public void Footnotes()
    {
        var main = Content("Text[^n].\n\n[^n]: The note.\n");
        var reference = main.QuerySelector("a.footnote-ref")!;
        var target = reference.GetAttribute("href")![1..];
        Assert.Contains("The note.", main.QuerySelector($"[id='{target}']")!.TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void FencedAndIndentedCode()
    {
        var main = Content("```\nfenced <b>\n```\n\n    indented\n");
        var blocks = main.QuerySelectorAll("pre code");
        Assert.Equal(2, blocks.Length);
        Assert.Equal("fenced <b>\n", blocks[0].TextContent);
        Assert.Equal("indented\n", blocks[1].TextContent);
    }

    [Fact]
    public void HorizontalRule() => Assert.NotNull(Content("a\n\n---\n\nb").QuerySelector("hr"));

    [Theory]
    [InlineData("NOTE", "Note")]
    [InlineData("TIP", "Tip")]
    [InlineData("IMPORTANT", "Important")]
    [InlineData("WARNING", "Warning")]
    [InlineData("CAUTION", "Caution")]
    public void GitHubAlerts(string kind, string title)
    {
        var alert = Content($"> [!{kind}]\n> Body text\n").QuerySelector($".markdown-alert.markdown-alert-{kind.ToLowerInvariant()}")!;
        Assert.Equal(title, alert.QuerySelector(".markdown-alert-title")!.TextContent);
        Assert.Contains("Body text", alert.TextContent, StringComparison.Ordinal);
        Assert.Null(alert.QuerySelector("svg"));
    }

    [Fact]
    public void EmojiShortcodes() => Assert.Contains("🚀", Content(":rocket: launch").TextContent, StringComparison.Ordinal);

    [Fact]
    public void SmileysAreNotConverted() => Assert.Contains(":-)", Content("hi :-)").TextContent, StringComparison.Ordinal);

    [Fact]
    public void DefinitionLists()
    {
        var main = Content("Term\n: Definition\n");
        Assert.Equal("Term", main.QuerySelector("dl dt")!.TextContent);
        Assert.Equal("Definition", main.QuerySelector("dl dd")!.TextContent);
    }

    [Fact]
    public void GenericAttributesAreNotEnabled() =>
        Assert.Null(Content("# Title {onclick=\"x\"}\n").QuerySelector("[onclick]"));

    [Fact]
    public void HeadingIdsAreGeneratedAndDeduplicated()
    {
        var ids = Content("# Hello *World*\n## Hello World\n## Hello World\n### Ünïcode & Co.\n").QuerySelectorAll("h1, h2, h3").Select(h => h.Id);
        Assert.Equal(["hello-world", "hello-world-1", "hello-world-2", "ünïcode--co"], ids);
    }

    [Fact]
    public void FragmentLinksMatchHeadingIds()
    {
        var main = Content("[go](#second-part)\n\n## Second Part\n");
        Assert.Equal("#" + main.QuerySelector("h2")!.Id, main.QuerySelector("a")!.GetAttribute("href"));
    }

    [Fact]
    public void OutputIsDeterministic() =>
        Assert.Equal(Render.Html(Fixtures.Text("readme.md")), Render.Html(Fixtures.Text("readme.md")));
}
