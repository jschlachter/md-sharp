using MdSharp.Tests.Support;

namespace MdSharp.Tests.Security;

/// <summary>
/// Pins the order of the pipeline stages: authored content is sanitized first, and trusted
/// generated markup is added after, so the sanitizer neither strips generated markup nor lets
/// authored markup through as trusted.
/// </summary>
public class PipelineOrderTests
{
    [Fact]
    public void GeneratedCodeMarkupIsAddedAfterSanitizing()
    {
        // Code blocks reach the sanitizer only as slot tokens, which are filled in afterwards.
        var main = Render.Dom("```csharp\nvar x = 1;\n```\n").QuerySelector("main")!;
        Assert.Equal("language-csharp", main.QuerySelector("pre > code")!.ClassName);
        Assert.DoesNotContain("mdsharp-slot-", main.InnerHtml, StringComparison.Ordinal);
    }

    [Fact]
    public void AuthoredMarkupThatImitatesGeneratedMarkupIsStillSanitized()
    {
        var main = Render.Dom("<pre><code class=\"language-x\" onclick=\"alert(1)\">x</code></pre>\n").QuerySelector("main")!;
        Assert.False(main.QuerySelector("code")!.HasAttribute("onclick"));
    }

    [Fact]
    public void EachCodeBlockLandsInItsOwnSlotWithManyBlocks()
    {
        // Regression: the token for block 1 was a prefix of the token for block 10.
        var markdown = string.Concat(Enumerable.Range(0, 25).Select(i => $"```\nblock {i}\n```\n\n"));
        var blocks = Render.Dom(markdown).QuerySelectorAll("pre > code").Select(c => c.TextContent.Trim());
        Assert.Equal(Enumerable.Range(0, 25).Select(i => $"block {i}"), blocks);
    }
}
