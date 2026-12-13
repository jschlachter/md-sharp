using MdSharp.Cli;
using MdSharp.Tests.Support;

namespace MdSharp.Tests.Cli;

public sealed class SourceReaderTests : IDisposable
{
    private readonly TempDir dir = new();

    public void Dispose() => dir.Dispose();

    [Theory]
    [InlineData("a.md")]
    [InlineData("a.markdown")]
    [InlineData("a.mdown")]
    [InlineData("A.MD")]
    [InlineData("a.Markdown")]
    [InlineData("a.MDOWN")]
    public void AcceptedExtensions(string name)
    {
        dir.File(name, "# hi");
        Assert.Equal("# hi", SourceReader.Read(name, dir.Path).Text);
    }

    [Theory]
    [InlineData("a.txt")]
    [InlineData("a.mdx")]
    [InlineData("a.md.bak")]
    [InlineData("README")]
    public void RejectedExtensions(string name)
    {
        dir.File(name, "# hi");
        var e = Assert.Throws<InputException>(() => SourceReader.Read(name, dir.Path));
        Assert.Contains("not a Markdown file", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void RelativePathResolvesAgainstWorkingDirectory()
    {
        var path = dir.File("docs/a.md", "x");
        var source = SourceReader.Read("docs/a.md", dir.Path);
        Assert.Equal(path, source.CanonicalPath);
        Assert.Equal("docs/a.md", source.DisplayPath);
    }

    [Fact]
    public void AbsolutePathIgnoresWorkingDirectory()
    {
        var path = dir.File("a.md", "x");
        Assert.Equal(path, SourceReader.Read(path, "/nonexistent").CanonicalPath);
    }

    [Fact]
    public void SymlinkIsResolved()
    {
        var target = dir.File("real/target.md", "x");
        File.CreateSymbolicLink(dir.Combine("link.md"), target);
        Assert.Equal(target, SourceReader.Read("link.md", dir.Path).CanonicalPath);
    }

    [Fact]
    public void MissingFile() =>
        Assert.Contains("does not exist", Assert.Throws<InputException>(() => SourceReader.Read("nope.md", dir.Path)).Message, StringComparison.Ordinal);

    [Fact]
    public void Directory()
    {
        System.IO.Directory.CreateDirectory(dir.Combine("folder.md"));
        Assert.Contains("is a directory", Assert.Throws<InputException>(() => SourceReader.Read("folder.md", dir.Path)).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void UnreadableFile()
    {
        if (OperatingSystem.IsWindows() || Environment.UserName == "root")
        {
            Assert.Skip("needs Unix permissions as a normal user");
            return;
        }

        var path = dir.File("secret.md", "x");
        File.SetUnixFileMode(path, UnixFileMode.None);
        Assert.Contains("cannot read", Assert.Throws<InputException>(() => SourceReader.Read(path, dir.Path)).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void BomIsStripped()
    {
        dir.File("a.md", [0xEF, 0xBB, 0xBF, (byte)'h', (byte)'i']);
        Assert.Equal("hi", SourceReader.Read("a.md", dir.Path).Text);
    }

    [Fact]
    public void InvalidUtf8ReportsByteOffset()
    {
        dir.File("a.md", [(byte)'a', (byte)'b', 0xC3, 0x28]);
        var e = Assert.Throws<InputException>(() => SourceReader.Read("a.md", dir.Path));
        Assert.Contains("not valid UTF-8", e.Message, StringComparison.Ordinal);
        Assert.Contains("offset 2", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void InvalidUtf8OffsetCountsTheBom()
    {
        dir.File("a.md", [0xEF, 0xBB, 0xBF, (byte)'a', 0xFF]);
        Assert.Contains("offset 4", Assert.Throws<InputException>(() => SourceReader.Read("a.md", dir.Path)).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void FileAtTheSizeLimitIsAccepted()
    {
        using (var f = File.Create(dir.Combine("big.md")))
        {
            f.SetLength(SourceReader.MaxBytes);
        }

        Assert.Equal(SourceReader.MaxBytes, SourceReader.Read("big.md", dir.Path).Text.Length);
    }

    [Fact]
    public void FileOverTheSizeLimitIsRejected()
    {
        using (var f = File.Create(dir.Combine("big.md")))
        {
            f.SetLength(SourceReader.MaxBytes + 1);
        }

        Assert.Contains("larger than 50 MB", Assert.Throws<InputException>(() => SourceReader.Read("big.md", dir.Path)).Message, StringComparison.Ordinal);
    }
}
