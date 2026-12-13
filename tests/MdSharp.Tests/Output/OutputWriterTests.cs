using MdSharp.Cli;
using MdSharp.Output;
using MdSharp.Tests.Support;

namespace MdSharp.Tests.Output;

public sealed class OutputWriterTests : IDisposable
{
    private readonly TempDir dir = new();

    public void Dispose() => dir.Dispose();

    private string Root => dir.Combine("cache");

    [Fact]
    public void WritesFileAndCreatesDirectories()
    {
        var output = Path.Combine(Root, "abc", "README.html");
        OutputWriter.Write(Root, output, "<p>hi</p>");
        Assert.Equal("<p>hi</p>", File.ReadAllText(output));
    }

    [Fact]
    public void UnixPermissions()
    {
        if (OperatingSystem.IsWindows())
        {
            Assert.Skip("Unix only");
            return;
        }

        var output = Path.Combine(Root, "abc", "README.html");
        OutputWriter.Write(Root, output, "x");
        const UnixFileMode rwx = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;
        Assert.Equal(rwx, File.GetUnixFileMode(Root));
        Assert.Equal(rwx, File.GetUnixFileMode(Path.GetDirectoryName(output)!));
        Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(output));
    }

    [Fact]
    public void ExistingDirectoryWithLooseModeIsTightened()
    {
        if (OperatingSystem.IsWindows())
        {
            Assert.Skip("Unix only");
            return;
        }

        Directory.CreateDirectory(Root);
        File.SetUnixFileMode(Root, (UnixFileMode)0b111_101_101);
        OutputWriter.EnsurePrivateDirectory(Root);
        Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute, File.GetUnixFileMode(Root));
    }

    [Fact]
    public void RefusesSymlinkedRoot()
    {
        Directory.CreateDirectory(dir.Combine("elsewhere"));
        Directory.CreateSymbolicLink(Root, dir.Combine("elsewhere"));
        var e = Assert.Throws<InputException>(() => OutputWriter.Write(Root, Path.Combine(Root, "abc", "a.html"), "x"));
        Assert.Contains("symlink", e.Message, StringComparison.Ordinal);
        Assert.Empty(Directory.GetFileSystemEntries(dir.Combine("elsewhere")));
    }

    [Fact]
    public void RefusesSymlinkedEntryDirectory()
    {
        Directory.CreateDirectory(Root);
        Directory.CreateDirectory(dir.Combine("elsewhere"));
        Directory.CreateSymbolicLink(Path.Combine(Root, "abc"), dir.Combine("elsewhere"));
        Assert.Throws<InputException>(() => OutputWriter.Write(Root, Path.Combine(Root, "abc", "a.html"), "x"));
        Assert.Empty(Directory.GetFileSystemEntries(dir.Combine("elsewhere")));
    }

    [Fact]
    public void RefusesDirectoryOwnedByAnotherUser()
    {
        if (OperatingSystem.IsWindows() || Environment.UserName == "root")
        {
            Assert.Skip("needs Unix permissions as a normal user");
            return;
        }

        // /usr exists on macOS and Linux and is owned by root.
        var e = Assert.Throws<InputException>(() => OutputWriter.EnsurePrivateDirectory("/usr"));
        Assert.Contains("owned by another user", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ReplacesExistingFileAtomically()
    {
        var output = Path.Combine(Root, "abc", "README.html");
        OutputWriter.Write(Root, output, "old");
        OutputWriter.Write(Root, output, "new");
        Assert.Equal("new", File.ReadAllText(output));
        Assert.Equal(["README.html"], Directory.GetFiles(Path.GetDirectoryName(output)!).Select(Path.GetFileName));
    }

    [Fact]
    public void ReplacesExistingSymlinkInsteadOfWritingThroughIt()
    {
        var victim = dir.File("victim.txt", "untouched");
        Directory.CreateDirectory(Path.Combine(Root, "abc"));
        var output = Path.Combine(Root, "abc", "README.html");
        File.CreateSymbolicLink(output, victim);
        OutputWriter.Write(Root, output, "new");
        Assert.Equal("untouched", File.ReadAllText(victim));
        Assert.Null(new FileInfo(output).LinkTarget);
    }

    [Fact]
    public void PruneDeletesOnlyOldEntries()
    {
        var now = DateTime.UtcNow;
        var old = Entry("old", now.AddDays(-31));
        var fresh = Entry("fresh", now.AddDays(-29));
        var current = Entry("current", now.AddDays(-100));

        OutputWriter.Prune(Root, keep: current, now);

        Assert.False(Directory.Exists(old));
        Assert.True(Directory.Exists(fresh));
        Assert.True(Directory.Exists(current));
    }

    [Fact]
    public void PruneIgnoresFailures()
    {
        if (OperatingSystem.IsWindows() || Environment.UserName == "root")
        {
            Assert.Skip("needs Unix permissions as a normal user");
            return;
        }

        var now = DateTime.UtcNow;
        var locked = Entry("locked", now.AddDays(-31));
        File.WriteAllText(Path.Combine(locked, "a.html"), "x");
        Directory.SetLastWriteTimeUtc(locked, now.AddDays(-31));
        var old = Entry("old", now.AddDays(-31));
        File.SetUnixFileMode(locked, UnixFileMode.UserRead | UnixFileMode.UserExecute);

        OutputWriter.Prune(Root, keep: "", now);

        Assert.True(Directory.Exists(locked));
        Assert.False(Directory.Exists(old));
    }

    [Fact]
    public void PruneOfMissingRootDoesNothing() => OutputWriter.Prune(dir.Combine("nope"), "", DateTime.UtcNow);

    private string Entry(string name, DateTime modifiedUtc)
    {
        var path = Path.Combine(Root, name);
        Directory.CreateDirectory(path);
        Directory.SetLastWriteTimeUtc(path, modifiedUtc);
        return path;
    }
}
