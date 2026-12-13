using MdSharp.Cli;

namespace MdSharp.Tests.Cli;

public class CommandLineTests
{
    [Fact]
    public void FileOnly() =>
        Assert.Equal(new CommandLine(CommandMode.Render, "a.md"), CommandLine.Parse(["a.md"]));

    [Fact]
    public void NoOpenBeforeOrAfterFile()
    {
        Assert.Equal(new CommandLine(CommandMode.Render, "a.md", NoOpen: true), CommandLine.Parse(["--no-open", "a.md"]));
        Assert.Equal(new CommandLine(CommandMode.Render, "a.md", NoOpen: true), CommandLine.Parse(["a.md", "--no-open"]));
    }

    [Theory]
    [InlineData("-h")]
    [InlineData("--help")]
    public void Help(string flag) => Assert.Equal(CommandMode.Help, CommandLine.Parse([flag]).Mode);

    [Theory]
    [InlineData("-V")]
    [InlineData("--version")]
    public void Version(string flag) => Assert.Equal(CommandMode.Version, CommandLine.Parse([flag]).Mode);

    [Fact]
    public void HelpWinsOverFileArguments() => Assert.Equal(CommandMode.Help, CommandLine.Parse(["a.md", "b.md", "--help"]).Mode);

    [Theory]
    [InlineData("--watch")]
    [InlineData("-v")]
    [InlineData("--theme=dark")]
    public void UnknownFlagIsAnError(string flag)
    {
        var e = Assert.Throws<InputException>(() => CommandLine.Parse([flag, "a.md"]));
        Assert.Contains($"unknown option '{flag}'", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void MissingFile() =>
        Assert.Contains("missing", Assert.Throws<InputException>(() => CommandLine.Parse([])).Message, StringComparison.Ordinal);

    [Fact]
    public void NoOpenWithoutFile() =>
        Assert.Throws<InputException>(() => CommandLine.Parse(["--no-open"]));

    [Fact]
    public void ExtraFile() =>
        Assert.Contains("exactly one", Assert.Throws<InputException>(() => CommandLine.Parse(["a.md", "b.md"])).Message, StringComparison.Ordinal);
}
