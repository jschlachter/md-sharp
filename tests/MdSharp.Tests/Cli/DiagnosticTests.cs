using MdSharp.Cli;

namespace MdSharp.Tests.Cli;

public class DiagnosticTests
{
    [Fact]
    public void General() => Assert.Equal("mdsharp: error: boom", new Diagnostic("boom").ToString());

    [Fact]
    public void FileOnly() => Assert.Equal("docs/a.md: error: boom", new Diagnostic("boom", "docs/a.md").ToString());

    [Fact]
    public void FileAndLine() => Assert.Equal("docs/a.md:12: error: boom", new Diagnostic("boom", "docs/a.md", 12).ToString());
}
