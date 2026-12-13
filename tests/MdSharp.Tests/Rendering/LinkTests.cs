using MdSharp.Browser;
using MdSharp.Tests.Support;

namespace MdSharp.Tests.Rendering;

public class LinkTests
{
    private static IEnumerable<string?> Hrefs(string markdown, string path = "/home/u/docs/README.md") =>
        Render.Dom(markdown, path).QuerySelectorAll("main a").Select(a => a.GetAttribute("href"));

    [Fact]
    public void RelativeLinksBecomeAbsoluteFileUrls() =>
        Assert.Equal(
            ["file:///home/u/docs/guide.md", "file:///home/u/docs/LICENSE", "file:///home/u/other/x.md", "file:///home/u/docs/sub/a.md"],
            Hrefs("[a](./guide.md) [b](LICENSE) [c](../other/x.md) [d](sub/a.md)"));

    [Fact]
    public void FragmentsArePreserved() =>
        Assert.Equal(["file:///home/u/docs/guide.md#install", "#local"], Hrefs("[a](guide.md#install) [b](#local)"));

    [Fact]
    public void SpacesAndUnicodeAreEscaped() =>
        Assert.Equal(["file:///home/u/docs/my%20file.md", "file:///home/u/docs/%C3%BC.md"], Hrefs("[a](<my file.md>) [b](ü.md)"));

    [Fact]
    public void AbsolutePathLink() => Assert.Equal(["file:///etc/hosts"], Hrefs("[a](/etc/hosts)"));

    [Fact]
    public void RemoteAndMailtoLinksAreUnchanged() =>
        Assert.Equal(["https://example.com/a", "mailto:a@b.test", "//example.com/x"], Hrefs("[a](https://example.com/a) [b](mailto:a@b.test) [c](//example.com/x)"));

    [Fact]
    public void FootnoteLinksStayFragments() =>
        Assert.All(Hrefs("x[^1]\n\n[^1]: n\n"), h => Assert.StartsWith("#", h, StringComparison.Ordinal));

    [Fact]
    public void WslLinksUseWindowsPaths()
    {
        var platform = new Platform(OsKind.Linux, IsWsl: true, n => n == "WSL_DISTRO_NAME" ? "Ubuntu" : null);
        var html = MdSharp.Rendering.Renderer.Render(new MdSharp.Cli.SourceFile("README.md", "/home/u/README.md", "[a](guide.md) [b](</mnt/c/x/y z.md#f>)"), platform).Html;
        var hrefs = Render.Parse(html).QuerySelectorAll("main a").Select(a => a.GetAttribute("href"));
        Assert.Equal(["file://wsl.localhost/Ubuntu/home/u/guide.md", "file:///C:/x/y%20z.md#f"], hrefs);
    }

    [Fact]
    public void WindowsFileUrlEscaping() =>
        Assert.Equal("file:///C:/Users/a%20b/%23.md", FileUrl.From(@"C:\Users\a b\#.md"));

    [Fact]
    public void NulInLinkPathLeavesTheLinkInsteadOfCrashing()
    {
        // Regression: Path.GetFullPath threw on the decoded NUL and the render failed with exit 70.
        var result = Render.Page("[n](a%00b.md) [ok](guide.md)", "/home/u/docs/README.md");
        Assert.Empty(result.Diagnostics);
        var hrefs = Render.Parse(result.Html).QuerySelectorAll("main a").Select(a => a.GetAttribute("href"));
        Assert.Equal(["a%00b.md", "file:///home/u/docs/guide.md"], hrefs);
    }

    [Fact]
    public void DriveLetterLinkIsTreatedAsLocal()
    {
        var href = Render.Dom("[x](C:/docs/a.md)", "/home/u/README.md").QuerySelector("main a")!.GetAttribute("href");
        Assert.StartsWith("file:///", href, StringComparison.Ordinal);
        Assert.EndsWith("/docs/a.md", href, StringComparison.Ordinal);
    }
}
