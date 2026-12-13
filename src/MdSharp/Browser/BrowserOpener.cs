using System.Diagnostics;

namespace MdSharp.Browser;

/// <summary>A process to launch that opens a URL or file in the browser.</summary>
internal sealed record OpenerCommand(string FileName, IReadOnlyList<string> Arguments, bool UseShellExecute = false);

internal static class BrowserOpener
{
    /// <summary>How long to wait for the opener to report a failure before treating it as launched.</summary>
    public static readonly TimeSpan FailureWindow = TimeSpan.FromSeconds(1);

    public static OpenerCommand Select(Platform platform, string htmlPath)
    {
        if (platform.GetEnv("BROWSER") is { Length: > 0 } browser)
        {
            var url = FileUrl.From(htmlPath);
            return platform.Os == OsKind.Windows
                ? new OpenerCommand(browser, [url])
                : new OpenerCommand("/bin/sh", ["-c", BrowserScript(browser), "sh", url]);
        }

        return platform switch
        {
            { Os: OsKind.MacOS } => new OpenerCommand("open", [FileUrl.From(htmlPath)]),
            { Os: OsKind.Windows } => new OpenerCommand(htmlPath, [], UseShellExecute: true),
            { IsWsl: true } => new OpenerCommand("rundll32.exe", ["url.dll,FileProtocolHandler", FileUrl.From(WindowsPath(platform, htmlPath))]),
            _ => new OpenerCommand("xdg-open", [FileUrl.From(htmlPath)]),
        };
    }

    /// <summary>
    /// Shell script that runs <c>$BROWSER</c> with the URL as <c>$1</c>, so the URL is never parsed
    /// by the shell. A <c>%s</c> in <c>$BROWSER</c> marks where the URL goes.
    /// </summary>
    public static string BrowserScript(string browser) =>
        browser.Contains("%s", StringComparison.Ordinal) ? browser.Replace("%s", "\"$1\"", StringComparison.Ordinal) : browser + " \"$1\"";

    /// <summary>The Windows path of a WSL path: <c>/mnt/c/x</c> is <c>C:\x</c>, anything else is under <c>\\wsl.localhost\&lt;distro&gt;</c>.</summary>
    public static string WindowsPath(Platform platform, string linuxPath)
    {
        if (linuxPath.StartsWith("/mnt/", StringComparison.Ordinal) && linuxPath.Length >= 6 && char.IsAsciiLetter(linuxPath[5])
            && (linuxPath.Length == 6 || linuxPath[6] == '/'))
        {
            return char.ToUpperInvariant(linuxPath[5]) + ":\\" + linuxPath[Math.Min(7, linuxPath.Length)..].Replace('/', '\\');
        }

        var distro = platform.GetEnv("WSL_DISTRO_NAME") is { Length: > 0 } name ? name : "Ubuntu";
        return @"\\wsl.localhost\" + distro + linuxPath.Replace('/', '\\');
    }

    /// <summary>
    /// On Unix, runs the opener through this script so its stdio are /dev/null: the shell first
    /// points its own stdio there, then execs the opener with its arguments. A browser the opener
    /// starts then neither writes into pipes that close when mdsharp exits (EPIPE or SIGPIPE),
    /// nor keeps mdsharp's stdout open, which would make <c>$(mdsharp x.md)</c> wait for it.
    /// The opener's exit status is unchanged.
    /// </summary>
    public const string DetachScript = "exec </dev/null >/dev/null 2>&1; exec \"$0\" \"$@\"";

    /// <summary>Launches the opener without waiting for the browser. Returns an error message, or null on success.</summary>
    public static string? Launch(OpenerCommand command)
    {
        // On Windows a $BROWSER started directly gets pipes, as before, so it never holds mdsharp's
        // own stdout; Windows browsers are GUI programs that do not write to them.
        var info = command.UseShellExecute ? new ProcessStartInfo(command.FileName, command.Arguments) { UseShellExecute = true }
            : OperatingSystem.IsWindows() ? new ProcessStartInfo(command.FileName, command.Arguments)
            {
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            }
            : new ProcessStartInfo("/bin/sh", ["-c", DetachScript, command.FileName, .. command.Arguments]);

        try
        {
            using var process = Process.Start(info);

            // Openers such as open and xdg-open exit quickly; a browser started directly keeps running.
            // A missing command shows up here too: the shell exits with 127.
            if (process is not null && process.WaitForExit(FailureWindow) && process.ExitCode != 0)
            {
                return $"'{command.FileName}' exited with code {process.ExitCode}";
            }

            return null;
        }
        catch (Exception e) when (e is System.ComponentModel.Win32Exception or InvalidOperationException or IOException)
        {
            return $"could not start '{command.FileName}': {e.Message}";
        }
    }
}
