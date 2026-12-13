using MdSharp.Output;

namespace MdSharp.Tests.Output;

public class CachePathsTests
{
    private static Platform On(OsKind os, params (string Name, string Value)[] env) =>
        new(os, false, name => env.FirstOrDefault(e => e.Name == name).Value);

    [Fact]
    public void MacOS() =>
        Assert.Equal(Path.Combine("/Users/u", "Library", "Caches", "mdsharp"), CachePaths.Root(On(OsKind.MacOS, ("HOME", "/Users/u"))));

    [Fact]
    public void LinuxUsesXdgCacheHome() =>
        Assert.Equal(Path.Combine("/xdg", "mdsharp"), CachePaths.Root(On(OsKind.Linux, ("HOME", "/home/u"), ("XDG_CACHE_HOME", "/xdg"))));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("relative/cache")]
    public void LinuxFallsBackToDotCache(string? xdg) =>
        Assert.Equal(Path.Combine("/home/u", ".cache", "mdsharp"), CachePaths.Root(On(OsKind.Linux, ("HOME", "/home/u"), ("XDG_CACHE_HOME", xdg!))));

    [Fact]
    public void Windows() =>
        Assert.Equal(Path.Combine(@"C:\Users\u\AppData\Local", "mdsharp", "cache"), CachePaths.Root(On(OsKind.Windows, ("LOCALAPPDATA", @"C:\Users\u\AppData\Local"))));

    [Fact]
    public void KeyIsFirst16HexOfSha256() =>
        // printf '%s' /home/u/README.md | shasum -a 256
        Assert.Equal("b4d366e975378f40", CachePaths.Key("/home/u/README.md"));

    [Fact]
    public void OutputFileUsesKeyAndSourceName() =>
        Assert.Equal(Path.Combine("/c", CachePaths.Key("/home/u/README.md"), "README.html"), CachePaths.OutputFile("/c", "/home/u/README.md"));

    [Fact]
    public void DifferentPathsGetDifferentKeys() =>
        Assert.NotEqual(CachePaths.Key("/a/README.md"), CachePaths.Key("/b/README.md"));
}
