using System.Diagnostics;
using System.Runtime.Versioning;
using MdSharp.Browser;
using MdSharp.Tests.Support;

namespace MdSharp.Tests.Cli;

/// <summary>Spawns the built CLI. The browser is always the recording stub.</summary>
[UnsupportedOSPlatform("windows")]
public sealed class CliTests : IDisposable
{
    private readonly Support.Cli cli = new();

    public CliTests() => Assert.SkipWhen(OperatingSystem.IsWindows(), "CLI tests use a POSIX shell browser stub");

    public void Dispose() => cli.Dispose();

    private string ExpectedCacheRoot => OperatingSystem.IsMacOS()
        ? Path.Combine(cli.Home, "Library", "Caches", "mdsharp")
        : Path.Combine(cli.Home, "xdg-cache", "mdsharp");

    [Fact]
    public void GeneratesFromRelativePath()
    {
        var source = cli.File("docs/README.md", "# Hello\n");
        var result = cli.Run("docs/README.md");

        Assert.Equal(0, result.ExitCode);
        Assert.Empty(result.Stderr);
        Assert.Equal(Path.Combine(ExpectedCacheRoot, MdSharp.Output.CachePaths.Key(source), "README.html"), result.OutputPath);
        Assert.Contains("<h1", File.ReadAllText(result.OutputPath), StringComparison.Ordinal);
        Assert.Equal([FileUrl.From(result.OutputPath)], cli.Opened);
    }

    [Fact]
    public void GeneratesFromAbsolutePathToSameLocation()
    {
        var source = cli.File("README.md", "# Hello\n");
        var relative = cli.Run("README.md");
        var absolute = cli.Run(source);
        Assert.Equal(0, absolute.ExitCode);
        Assert.Equal(relative.OutputPath, absolute.OutputPath);
    }

    [Fact]
    public void NoOpenDoesNotCallBrowser()
    {
        cli.File("a.md", "x");
        var result = cli.Run("--no-open", "a.md");
        Assert.Equal(0, result.ExitCode);
        Assert.True(File.Exists(result.OutputPath));
        Assert.Empty(cli.Opened);
    }

    [Fact]
    public void FailingBrowserGivesExit3WithPathAndHint()
    {
        cli.File("a.md", "x");
        cli.Environment["STUB_EXIT"] = "1";
        var result = cli.Run("a.md");
        Assert.Equal(3, result.ExitCode);
        Assert.True(File.Exists(result.OutputPath));
        Assert.Contains(result.OutputPath, result.Stderr, StringComparison.Ordinal);
        Assert.Contains("--no-open", result.Stderr, StringComparison.Ordinal);
        Assert.Single(result.Stderr.Trim().Split('\n'));
    }

    [Fact]
    public void BrowserOutlivingMdsharpCanStillWriteAndDoesNotHoldItsStdout()
    {
        // Regression: the opener's stdio were pipes to mdsharp, so a browser it started got EPIPE
        // (or SIGPIPE) once mdsharp exited. A browser must not hold mdsharp's stdout open either,
        // or `path=$(mdsharp x.md)` would wait for the browser to exit.
        cli.File("a.md", "x");
        var writes = Path.Combine(cli.Home, "writes.log");
        var browser = Path.Combine(cli.Home, "bin", "long-lived-browser");
        File.WriteAllText(browser, $$"""
            #!/bin/sh
            trap '' PIPE
            (
              sleep 2
              if /bin/echo "browser output"; then echo ok >> '{{writes}}'; else echo write-failed >> '{{writes}}'; fi
              if /bin/echo "browser error" >&2; then echo ok >> '{{writes}}'; else echo write-failed >> '{{writes}}'; fi
            ) &

            """);
        File.SetUnixFileMode(browser, (UnixFileMode)0b111_101_101);
        cli.Environment["BROWSER"] = browser;

        var stopwatch = Stopwatch.StartNew();
        var result = cli.Run("a.md");
        stopwatch.Stop();

        Assert.Equal(0, result.ExitCode);
        Assert.True(stopwatch.Elapsed < TimeSpan.FromSeconds(1.8), $"mdsharp's output stayed open for {stopwatch.Elapsed}");
        Assert.DoesNotContain("browser", result.Stdout + result.Stderr, StringComparison.Ordinal);

        var deadline = DateTime.UtcNow.AddSeconds(10);
        while ((!File.Exists(writes) || File.ReadAllLines(writes).Length < 2) && DateTime.UtcNow < deadline)
        {
            Thread.Sleep(50);
        }

        Assert.Equal(["ok", "ok"], File.ReadAllLines(writes));
    }

    [Fact]
    public void MissingBrowserCommandGivesExit3()
    {
        cli.File("a.md", "x");
        cli.Environment["BROWSER"] = "/nonexistent/browser";
        Assert.Equal(3, cli.Run("a.md").ExitCode);
    }

    [Fact]
    public void RerunReplacesFileAtSamePath()
    {
        var source = cli.File("a.md", "zebra-one");
        var first = cli.Run("a.md");
        File.WriteAllText(source, "zebra-two");
        var second = cli.Run("a.md");

        Assert.Equal(first.OutputPath, second.OutputPath);
        var html = File.ReadAllText(second.OutputPath);
        Assert.Contains("zebra-two", html, StringComparison.Ordinal);
        Assert.DoesNotContain("zebra-one", html, StringComparison.Ordinal);
        Assert.Single(Directory.GetFiles(Path.GetDirectoryName(second.OutputPath)!));
    }

    [Theory]
    [InlineData("with space/my doc.md")]
    [InlineData("ünï/日本語.md")]
    public void PathsWithSpacesAndUnicode(string relative)
    {
        cli.File(relative, "# x");
        var result = cli.Run(relative);
        Assert.Equal(0, result.ExitCode);
        Assert.EndsWith(Path.GetFileNameWithoutExtension(relative) + ".html", result.OutputPath, StringComparison.Ordinal);
        Assert.True(File.Exists(result.OutputPath));
        Assert.Equal([FileUrl.From(result.OutputPath)], cli.Opened);
    }

    [Fact]
    public void SymlinkedSourceUsesTargetLocation()
    {
        var target = cli.File("real/doc.md", "# x");
        File.CreateSymbolicLink(Path.Combine(cli.Work, "link.md"), target);
        var viaLink = cli.Run("link.md");
        var direct = cli.Run(target);
        Assert.Equal(0, viaLink.ExitCode);
        Assert.Equal(direct.OutputPath, viaLink.OutputPath);
    }

    [Theory]
    [InlineData("missing.md")]
    [InlineData("--bogus")]
    public void InputErrorGivesExit2WithoutOpening(string arg)
    {
        var result = cli.Run(arg);
        Assert.Equal(2, result.ExitCode);
        Assert.Empty(result.Stdout);
        Assert.Single(result.Stderr.Trim().Split('\n'));
        Assert.Empty(cli.Opened);
    }

    [Fact]
    public void SymlinkedCacheDirectoryGivesExit2()
    {
        cli.File("a.md", "x");
        var elsewhere = Directory.CreateDirectory(Path.Combine(cli.Home, "elsewhere")).FullName;
        Directory.CreateDirectory(Path.GetDirectoryName(ExpectedCacheRoot)!);
        Directory.CreateSymbolicLink(ExpectedCacheRoot, elsewhere);

        var result = cli.Run("a.md");
        Assert.Equal(2, result.ExitCode);
        Assert.Contains("symlink", result.Stderr, StringComparison.Ordinal);
        Assert.Empty(cli.Opened);
    }

    [Fact]
    public void UnixPermissionsOnRealRun()
    {
        cli.File("a.md", "x");
        var result = cli.Run("a.md");
        Assert.Equal((UnixFileMode)0b111_000_000, File.GetUnixFileMode(ExpectedCacheRoot));
        Assert.Equal((UnixFileMode)0b111_000_000, File.GetUnixFileMode(Path.GetDirectoryName(result.OutputPath)!));
        Assert.Equal((UnixFileMode)0b110_000_000, File.GetUnixFileMode(result.OutputPath));
    }

    [Fact]
    public void MissingImageGivesExit1AndStillOpens()
    {
        cli.File("a.md", "# Doc\n\n![pic](nope.png)\n");
        var result = cli.Run("a.md");
        Assert.Equal(1, result.ExitCode);
        Assert.Equal("a.md:3: error: image 'nope.png' not embedded: image not found", result.Stderr.Trim());
        Assert.Equal([FileUrl.From(result.OutputPath)], cli.Opened);
        Assert.Contains("mdsharp-image-error", File.ReadAllText(result.OutputPath), StringComparison.Ordinal);
    }

    [Fact]
    public void InvalidDiagramGivesExit1WithLineAndStillOpens()
    {
        cli.File("a.md", "# Doc\n\n```mermaid\nnotADiagram\n```\n");
        var result = cli.Run("a.md");
        Assert.Equal(1, result.ExitCode);
        Assert.StartsWith("a.md:3: error: invalid Mermaid diagram: ", result.Stderr, StringComparison.Ordinal);
        Assert.Single(result.Stderr.Trim().Split('\n'));
        Assert.Single(cli.Opened);
    }

    [Fact]
    public void FailingBrowserOutranksContentError()
    {
        cli.File("a.md", "![pic](nope.png)\n");
        cli.Environment["STUB_EXIT"] = "1";
        Assert.Equal(3, cli.Run("a.md").ExitCode);
    }

    [Fact]
    public void ContentErrorWithNoOpenIsExit1()
    {
        cli.File("a.md", "![pic](nope.png)\n");
        Assert.Equal(1, cli.Run("--no-open", "a.md").ExitCode);
        Assert.Empty(cli.Opened);
    }

    [Fact]
    public void HelpAndVersion()
    {
        Assert.Equal(0, cli.Run("--help").ExitCode);
        Assert.StartsWith("mdsharp ", cli.Run("--version").Stdout, StringComparison.Ordinal);
    }

    [Fact]
    public void LeavesNoProcessOrListener()
    {
        cli.File("a.md", "x");
        cli.Environment["STUB_SLEEP"] = "0.5";
        using var process = cli.Start("a.md");

        // While the stub is running, mdsharp is alive: it must not be listening on any socket.
        var deadline = DateTime.UtcNow.AddSeconds(10);
        while (cli.Opened.Count == 0 && DateTime.UtcNow < deadline)
        {
            Thread.Sleep(20);
        }

        Assert.Single(cli.Opened);
        Assert.Equal("", Shell($"lsof -nP -a -i -p {process.Id} || true"));

        process.WaitForExit();
        Thread.Sleep(600);
        Assert.Equal(0, process.ExitCode);
        // Run pgrep without a shell: procps pgrep, unlike BSD pgrep, would match the shell's own command line.
        Assert.Equal("", Run("pgrep", "-f", cli.Home));
    }

    private static string Shell(string script) => Run("/bin/sh", "-c", script);

    private static string Run(string fileName, params string[] arguments)
    {
        using var p = Process.Start(new ProcessStartInfo(fileName, arguments) { RedirectStandardOutput = true })!;
        var output = p.StandardOutput.ReadToEnd();
        p.WaitForExit();
        return output.Trim();
    }
}
