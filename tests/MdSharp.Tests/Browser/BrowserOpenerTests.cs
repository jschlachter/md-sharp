using MdSharp.Browser;

namespace MdSharp.Tests.Browser;

public class BrowserOpenerTests
{
    private static Platform On(OsKind os, bool wsl = false, params (string Name, string Value)[] env) =>
        new(os, wsl, name => env.FirstOrDefault(e => e.Name == name).Value);

    [Fact]
    public void BrowserVariableWinsOnUnix()
    {
        var command = BrowserOpener.Select(On(OsKind.MacOS, env: ("BROWSER", "firefox")), "/c/a b.html");
        Assert.Equal("/bin/sh", command.FileName);
        Assert.Equal(["-c", "firefox \"$1\"", "sh", "file:///c/a%20b.html"], command.Arguments);
    }

    [Fact]
    public void BrowserVariableWithPercentS() =>
        Assert.Equal("firefox --new-window \"$1\"", BrowserOpener.BrowserScript("firefox --new-window %s"));

    [Fact]
    public void BrowserVariableOnWindowsRunsDirectly()
    {
        var command = BrowserOpener.Select(On(OsKind.Windows, env: ("BROWSER", @"C:\b\chrome.exe")), @"C:\c\a.html");
        Assert.Equal(@"C:\b\chrome.exe", command.FileName);
        Assert.Equal(["file:///C:/c/a.html"], command.Arguments);
    }

    [Fact]
    public void EmptyBrowserVariableIsIgnored() =>
        Assert.Equal("open", BrowserOpener.Select(On(OsKind.MacOS, env: ("BROWSER", "")), "/c/a.html").FileName);

    [Fact]
    public void MacOSUsesOpen()
    {
        var command = BrowserOpener.Select(On(OsKind.MacOS), "/c/a.html");
        Assert.Equal("open", command.FileName);
        Assert.Equal(["file:///c/a.html"], command.Arguments);
    }

    [Fact]
    public void LinuxUsesXdgOpen()
    {
        var command = BrowserOpener.Select(On(OsKind.Linux), "/c/a.html");
        Assert.Equal("xdg-open", command.FileName);
        Assert.Equal(["file:///c/a.html"], command.Arguments);
    }

    [Fact]
    public void WindowsUsesShellDefaultHandler()
    {
        var command = BrowserOpener.Select(On(OsKind.Windows), @"C:\c\a.html");
        Assert.Equal(@"C:\c\a.html", command.FileName);
        Assert.True(command.UseShellExecute);
    }

    [Fact]
    public void WslUsesWindowsDefaultBrowserWithWindowsPath()
    {
        var command = BrowserOpener.Select(On(OsKind.Linux, wsl: true, ("WSL_DISTRO_NAME", "Debian")), "/home/u/.cache/mdsharp/k/a.html");
        Assert.Equal("rundll32.exe", command.FileName);
        Assert.Equal(["url.dll,FileProtocolHandler", "file://wsl.localhost/Debian/home/u/.cache/mdsharp/k/a.html"], command.Arguments);
    }

    [Theory]
    [InlineData("/mnt/c/Users/u/a.html", @"C:\Users\u\a.html")]
    [InlineData("/mnt/d", @"D:\")]
    [InlineData("/home/u/a.html", @"\\wsl.localhost\Ubuntu\home\u\a.html")]
    [InlineData("/mnt/wsl/x", @"\\wsl.localhost\Ubuntu\mnt\wsl\x")]
    public void WslWindowsPath(string linux, string windows) =>
        Assert.Equal(windows, BrowserOpener.WindowsPath(On(OsKind.Linux, wsl: true, ("WSL_DISTRO_NAME", "Ubuntu")), linux));

    [Fact]
    public void LaunchReportsMissingCommand() =>
        Assert.NotNull(BrowserOpener.Launch(new OpenerCommand("/nonexistent/opener", [])));

    [Fact]
    public void LaunchReportsNonZeroExit()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Unix only");
        Assert.Contains("exited with code 4", BrowserOpener.Launch(new OpenerCommand("/bin/sh", ["-c", "exit 4"])), StringComparison.Ordinal);
    }

    [Fact]
    public void LaunchSucceeds()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Unix only");
        Assert.Null(BrowserOpener.Launch(new OpenerCommand("/bin/sh", ["-c", "exit 0"])));
    }

}
