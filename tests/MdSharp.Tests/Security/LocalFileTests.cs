using MdSharp.Tests.Support;

namespace MdSharp.Tests.Security;

/// <summary>Path traversal and symlink escapes: any local path may be referenced, but only real images are ever read into the page.</summary>
public sealed class LocalFileTests : IDisposable
{
    private readonly TempDir dir = new();

    public void Dispose() => dir.Dispose();

    [Fact]
    public void TraversalToNonImageIsRejected()
    {
        dir.File("secret.txt", "TOP-SECRET");
        dir.File("docs/doc.md", "");
        var result = Render.Page("![x](../secret.txt) ![y](../../../../../../../../etc/passwd)", dir.Combine("docs/doc.md"));
        Assert.Equal(2, result.Diagnostics.Count);
        Assert.DoesNotContain("TOP-SECRET", result.Html, StringComparison.Ordinal);
        Assert.DoesNotContain(Convert.ToBase64String("TOP-SECRET"u8.ToArray()), result.Html, StringComparison.Ordinal);
    }

    [Fact]
    public void SymlinkWithImageNameToNonImageIsRejected()
    {
        var secret = dir.File("secret.txt", "TOP-SECRET");
        File.CreateSymbolicLink(dir.Combine("innocent.png"), secret);
        var result = Render.Page("![x](innocent.png)", dir.Combine("doc.md"));
        Assert.Contains("not a valid image/png", Assert.Single(result.Diagnostics).Message, StringComparison.Ordinal);
        Assert.DoesNotContain(Convert.ToBase64String("TOP-SECRET"u8.ToArray()), result.Html, StringComparison.Ordinal);
    }

    [Fact]
    public void SymlinkToRealImageOutsideTheDirectoryIsEmbedded()
    {
        var image = dir.File("outside/real.png", File.ReadAllBytes(Fixtures.Path("images/pixel.png")));
        Directory.CreateDirectory(dir.Combine("docs"));
        File.CreateSymbolicLink(dir.Combine("docs/link.png"), image);
        Assert.Empty(Render.Page("![x](link.png)", dir.Combine("docs/doc.md")).Diagnostics);
    }

    [Fact]
    public void SymlinkLoopIsRejectedNotFatal()
    {
        File.CreateSymbolicLink(dir.Combine("a.png"), dir.Combine("b.png"));
        File.CreateSymbolicLink(dir.Combine("b.png"), dir.Combine("a.png"));
        Assert.Single(Render.Page("![x](a.png)", dir.Combine("doc.md")).Diagnostics);
    }

    [Fact]
    public void DirectoryNamedLikeImageIsRejected()
    {
        Directory.CreateDirectory(dir.Combine("folder.png"));
        Assert.Single(Render.Page("![x](folder.png)", dir.Combine("doc.md")).Diagnostics);
    }
}
