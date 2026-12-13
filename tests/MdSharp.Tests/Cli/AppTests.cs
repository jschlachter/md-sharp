using MdSharp.Tests.Support;

namespace MdSharp.Tests.Cli;

public sealed class AppTests : IDisposable
{
    private readonly TempDir dir = new();
    private readonly StringWriter stdout = new();
    private readonly StringWriter stderr = new();

    public void Dispose()
    {
        dir.Dispose();
        stdout.Dispose();
        stderr.Dispose();
    }

    private int Run(params string[] args) => new App(stdout, stderr, dir.Path, Platform.Current).Run(args);

    [Fact]
    public void HelpPrintsUsage()
    {
        Assert.Equal(0, Run("--help"));
        Assert.Contains("mdsharp [--no-open] <file.md>", stdout.ToString(), StringComparison.Ordinal);
        Assert.Empty(stderr.ToString());
    }

    [Fact]
    public void VersionPrintsInformationalVersion()
    {
        Assert.Equal(0, Run("-V"));
        Assert.Matches(@"^mdsharp \d+\.\d+\.\d+\S*\r?\n$", stdout.ToString());
    }

    [Fact]
    public void UsageErrorIsExit2WithOneLine()
    {
        Assert.Equal(2, Run("--bogus"));
        Assert.Equal("mdsharp: error: unknown option '--bogus' (see --help)" + Environment.NewLine, stderr.ToString());
        Assert.Empty(stdout.ToString());
    }

    [Fact]
    public void InputErrorIsExit2() => Assert.Equal(2, Run("missing.md"));

    [Fact]
    public void UnhandledExceptionIsExit70WithOneLine()
    {
        Assert.Equal(70, new App(stdout, stderr, dir.Path, Platform.Current).Run(null!));
        var lines = stderr.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Single(lines);
        Assert.StartsWith("mdsharp: internal error: ", lines[0], StringComparison.Ordinal);
    }
}
