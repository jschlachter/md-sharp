using MdSharp.Rendering;
using MdSharp.Tests.Support;

namespace MdSharp.Tests.Rendering;

public class FrontMatterTests
{
    [Fact]
    public void YamlIsReadAndHidden()
    {
        var main = Render.Dom("---\ntitle: \"My Doc\"\nlang: fr\nauthor: secret-value\n---\n# Body\n").QuerySelector("main")!;
        Assert.DoesNotContain("secret-value", main.OuterHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("author", main.OuterHtml, StringComparison.Ordinal);
        Assert.Equal("Body", main.QuerySelector("h1")!.TextContent);
    }

    [Fact]
    public void TomlIsReadAndHidden()
    {
        var (frontMatter, body) = FrontMatter.Extract("+++\ntitle = 'T'\nlang = \"de\"\n+++\ntext\n");
        Assert.Equal(new FrontMatter("T", "de"), frontMatter);
        Assert.DoesNotContain("title", Render.Body("+++\ntitle = 'T'\n+++\ntext\n"), StringComparison.Ordinal);
        Assert.EndsWith("text\n", body, StringComparison.Ordinal);
    }

    [Fact]
    public void BodyKeepsLineNumbers()
    {
        var (_, body) = FrontMatter.Extract("---\ntitle: x\n---\nline4\n");
        Assert.Equal("line4", body.Split('\n')[3]);
    }

    [Fact]
    public void YamlDotsCloseTheBlock() =>
        Assert.Equal("x", FrontMatter.Extract("---\ntitle: x\n...\nbody").FrontMatter.Title);

    [Fact]
    public void WindowsLineEndings() =>
        Assert.Equal(new FrontMatter("x", "nl"), FrontMatter.Extract("---\r\ntitle: x\r\nlang: nl\r\n---\r\nbody").FrontMatter);

    [Fact]
    public void UnclosedBlockIsNotFrontMatter() =>
        Assert.Equal(new FrontMatter(null, null), FrontMatter.Extract("---\ntitle: x\n").FrontMatter);

    [Fact]
    public void NestedKeysAreIgnored() =>
        Assert.Null(FrontMatter.Extract("---\nmeta:\n  title: nested\n---\n").FrontMatter.Title);

    [Fact]
    public void NotAtStartIsNotFrontMatter() =>
        Assert.Contains("title: x", Render.Body("text\n\n---\ntitle: x\n---\n"), StringComparison.Ordinal);
}
