using MdSharp.Rendering;
using MdSharp.Tests.Support;

namespace MdSharp.Tests.Rendering;

public sealed class ImageTests : IDisposable
{
    private readonly TempDir dir = new();

    public void Dispose() => dir.Dispose();

    private string Doc => dir.Combine("doc.md");

    private string Copy(string fixture, string relative) =>
        dir.File(relative, File.ReadAllBytes(Fixtures.Path(Path.Combine("images", fixture))));

    private RenderResult Page(string markdown) => Render.Page(markdown, Doc);

    private static AngleSharp.Dom.IElement Content(RenderResult result) => Render.Parse(result.Html).QuerySelector("main")!;

    [Theory]
    [InlineData("pixel.png", "image/png")]
    [InlineData("pixel.jpg", "image/jpeg")]
    [InlineData("pixel.gif", "image/gif")]
    [InlineData("pixel.webp", "image/webp")]
    [InlineData("logo.svg", "image/svg+xml")]
    public void EmbedsEachSupportedFormat(string fixture, string mime)
    {
        var bytes = File.ReadAllBytes(Copy(fixture, fixture));
        var result = Page($"![alt]({fixture})");
        Assert.Empty(result.Diagnostics);
        var src = Content(result).QuerySelector("img")!.GetAttribute("src")!;
        Assert.Equal($"data:{mime};base64,{Convert.ToBase64String(bytes)}", src);
    }

    [Theory]
    [InlineData("PIXEL.PNG")]
    [InlineData("pixel.jpeg")]
    public void ExtensionsAreCaseInsensitiveAndJpegHasTwo(string name)
    {
        Copy(name.EndsWith("jpeg", StringComparison.Ordinal) ? "pixel.jpg" : "pixel.png", name);
        Assert.Empty(Page($"![a]({name})").Diagnostics);
    }

    [Fact]
    public void NestedRelativeAndParentPaths()
    {
        Copy("pixel.png", "assets/img/a.png");
        Copy("pixel.gif", "../" + Path.GetFileName(dir.Path) + "-sibling.gif");
        var sibling = "../" + Path.GetFileName(dir.Path) + "-sibling.gif";
        try
        {
            var result = Page($"![a](assets/img/a.png) ![b](./assets/img/../img/a.png) ![c]({sibling})");
            Assert.Empty(result.Diagnostics);
            Assert.All(Content(result).QuerySelectorAll("img"), i => Assert.StartsWith("data:image/", i.GetAttribute("src"), StringComparison.Ordinal));
        }
        finally
        {
            File.Delete(Path.GetFullPath(Path.Combine(dir.Path, sibling)));
        }
    }

    [Fact]
    public void AbsolutePath()
    {
        var path = Copy("pixel.png", "abs.png");
        Assert.Empty(Page($"![a]({path})").Diagnostics);
    }

    [Theory]
    [InlineData("with space/my image.png", "<with space/my image.png>")]
    [InlineData("with space/my image.png", "with%20space/my%20image.png")]
    [InlineData("ünï/日本.png", "ünï/日本.png")]
    public void PathsWithSpacesAndUnicode(string file, string reference)
    {
        Copy("pixel.png", file);
        var result = Page($"![a]({reference})");
        Assert.Empty(result.Diagnostics);
        Assert.StartsWith("data:image/png;base64,", Content(result).QuerySelector("img")!.GetAttribute("src"), StringComparison.Ordinal);
    }

    [Fact]
    public void QueryAndFragmentAreIgnored()
    {
        Copy("pixel.png", "a.png");
        Assert.Empty(Page("![a](a.png?raw=true) ![b](a.png#frag)").Diagnostics);
    }

    [Fact]
    public void RawHtmlImgAndPicture()
    {
        Copy("pixel.png", "light.png");
        Copy("logo.svg", "dark.svg");
        var result = Page("""
            <picture>
              <source media="(prefers-color-scheme: dark)" srcset="dark.svg">
              <img src="light.png" alt="logo" width="48" srcset="light.png 1x, https://example.com/hi.png 2x">
            </picture>
            """);
        Assert.Empty(result.Diagnostics);
        var main = Content(result);
        Assert.StartsWith("data:image/svg+xml;base64,", main.QuerySelector("source")!.GetAttribute("srcset"), StringComparison.Ordinal);
        var img = main.QuerySelector("img")!;
        Assert.StartsWith("data:image/png;base64,", img.GetAttribute("src"), StringComparison.Ordinal);
        Assert.Matches(@"^data:image/png;base64,\S+ 1x, https://example.com/hi.png 2x$", img.GetAttribute("srcset"));
    }

    [Fact]
    public void MissingImageBecomesPlaceholderAndRestIsIntact()
    {
        var result = Page("# Title\n\nBefore\n\n![The alt](missing/pic.png)\n\nAfter\n");
        var diagnostic = Assert.Single(result.Diagnostics);
        Assert.Equal("doc.md:5: error: image 'missing/pic.png' not embedded: image not found", diagnostic.ToString());

        var main = Content(result);
        Assert.Null(main.QuerySelector("img"));
        var placeholder = main.QuerySelector(".mdsharp-image-error")!;
        Assert.Contains("The alt", placeholder.TextContent, StringComparison.Ordinal);
        Assert.Contains("missing/pic.png", placeholder.TextContent, StringComparison.Ordinal);
        Assert.Equal("img", placeholder.GetAttribute("role"));
        Assert.Contains("Before", main.TextContent, StringComparison.Ordinal);
        Assert.Contains("After", main.TextContent, StringComparison.Ordinal);
        Assert.NotNull(main.QuerySelector("h1"));
    }

    [Fact]
    public void DisguisedNonImageIsRejected()
    {
        Copy("fake.png", "fake.png");
        Copy("pixel.png", "png-named.gif");
        var result = Page("![a](fake.png)\n\n![b](png-named.gif)\n");
        Assert.Equal(2, result.Diagnostics.Count);
        Assert.All(result.Diagnostics, d => Assert.Contains("is not a valid", d.Message, StringComparison.Ordinal));
        Assert.Equal(2, Content(result).QuerySelectorAll(".mdsharp-image-error").Length);
    }

    [Theory]
    [InlineData("notes.txt")]
    [InlineData("script.js")]
    [InlineData("doc.md")]
    public void UnsupportedExtensionIsRejected(string name)
    {
        dir.File(name, "text");
        var result = Page($"![a]({name})");
        Assert.Contains("unsupported image type", Assert.Single(result.Diagnostics).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void SizeLimit()
    {
        var png = File.ReadAllBytes(Fixtures.Path("images/pixel.png"));
        using (var f = File.Create(dir.Combine("at-limit.png")))
        {
            f.Write(png);
            f.SetLength(ImageEmbedder.MaxBytes);
        }

        using (var f = File.Create(dir.Combine("over-limit.png")))
        {
            f.Write(png);
            f.SetLength(ImageEmbedder.MaxBytes + 1);
        }

        Assert.Empty(Page("![a](at-limit.png)").Diagnostics);
        Assert.Contains("larger than 10 MB", Assert.Single(Page("![a](over-limit.png)").Diagnostics).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void RemoteImagesAreUnchanged()
    {
        var main = Content(Page("![a](https://example.com/a.png) ![b](http://example.com/b.png) ![c](//example.com/c.png)"));
        Assert.Equal(["https://example.com/a.png", "http://example.com/b.png", "//example.com/c.png"], main.QuerySelectorAll("img").Select(i => i.GetAttribute("src")));
    }

    [Fact]
    public void FailedPictureSourceIsRemoved()
    {
        Copy("pixel.png", "light.png");
        var result = Page("<picture><source srcset=\"missing.png\"><img src=\"light.png\"></picture>");
        Assert.Single(result.Diagnostics);
        Assert.Null(Content(result).QuerySelector("source"));
        Assert.NotNull(Content(result).QuerySelector("picture > img"));
    }

    [Fact]
    public void EmbeddedDataUrisAreValid()
    {
        foreach (var fixture in new[] { "pixel.png", "pixel.jpg", "pixel.gif", "pixel.webp", "logo.svg" })
        {
            Copy(fixture, fixture);
        }

        var main = Content(Page("![](pixel.png) ![](pixel.jpg) ![](pixel.gif) ![](pixel.webp) ![](logo.svg)"));
        foreach (var src in main.QuerySelectorAll("img").Select(i => i.GetAttribute("src")!))
        {
            var match = System.Text.RegularExpressions.Regex.Match(src, "^data:(image/[a-z+]+);base64,([A-Za-z0-9+/]+=*)$");
            Assert.True(match.Success, src);
            Assert.True(ImageEmbedder.SignatureMatches(match.Groups[1].Value, Convert.FromBase64String(match.Groups[2].Value)));
        }
    }

    [Theory]
    [InlineData("<?xml version=\"1.0\"?><svg xmlns=\"http://www.w3.org/2000/svg\"/>", true)]
    [InlineData("\uFEFF<!-- c --><!DOCTYPE svg><svg>", true)]
    [InlineData("<svg>", true)]
    [InlineData("<svgfoo>", false)]
    [InlineData("<html><svg>", false)]
    [InlineData("not xml", false)]
    public void SvgSignature(string text, bool valid) =>
        Assert.Equal(valid, ImageEmbedder.SignatureMatches("image/svg+xml", System.Text.Encoding.UTF8.GetBytes(text)));

    [Fact]
    public void NulInPathIsARejectedImageNotACrash()
    {
        // Regression: Path.GetFullPath threw on the decoded NUL and the render failed with exit 70.
        var result = Page("Before\n\n![p](a%00b.png)\n\nAfter\n");
        Assert.Equal("image 'a\\x00b.png' not embedded: invalid path", Assert.Single(result.Diagnostics).Message);
        var main = Content(result);
        Assert.NotNull(main.QuerySelector(".mdsharp-image-error"));
        Assert.Contains("After", main.TextContent, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("C:/img/a.png")]
    [InlineData("d:/a.png")]
    public void DriveLetterPathIsTreatedAsLocal(string path)
    {
        // Regression: "C:" was read as a URL scheme and the src was dropped silently, with exit 0.
        var result = Page($"![x]({path})");
        if (OperatingSystem.IsWindows())
        {
            Assert.Contains(path, Assert.Single(result.Diagnostics).Message, StringComparison.Ordinal);
        }
        else
        {
            Assert.Contains("image not found", Assert.Single(result.Diagnostics).Message, StringComparison.Ordinal);
        }

        Assert.NotNull(Content(result).QuerySelector(".mdsharp-image-error"));
    }
}
