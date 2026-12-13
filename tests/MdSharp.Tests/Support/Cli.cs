using System.Diagnostics;

namespace MdSharp.Tests.Support;

public sealed record CliResult(int ExitCode, string Stdout, string Stderr)
{
    public string OutputPath => Stdout.Trim();
}

/// <summary>
/// Runs the built mdsharp executable in an isolated home and cache, with <c>$BROWSER</c> set to a
/// stub script that records each URL it receives.
/// </summary>
public sealed class Cli : IDisposable
{
    private readonly TempDir home = new();

    public Cli()
    {
        Directory.CreateDirectory(Work);
        var stub = home.File("bin/browser-stub", """
            #!/bin/sh
            printf '%s\n' "$1" >> "$STUB_LOG"
            if [ -n "$STUB_SLEEP" ]; then sleep "$STUB_SLEEP"; fi
            exit "${STUB_EXIT:-0}"

            """);
        if (!OperatingSystem.IsWindows())
        {
            System.IO.File.SetUnixFileMode(stub, (UnixFileMode)0b111_101_101);
        }

        Environment["HOME"] = home.Path;
        Environment["XDG_CACHE_HOME"] = home.Combine("xdg-cache");
        Environment["LOCALAPPDATA"] = home.Combine("localappdata");
        Environment["BROWSER"] = stub;
        Environment["STUB_LOG"] = StubLog;
    }

    public static string Executable { get; } = Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "mdsharp.exe" : "mdsharp");

    /// <summary>A working directory for the run, containing test input.</summary>
    public string Work => home.Combine("work");

    public string Home => home.Path;

    public string StubLog => home.Combine("stub.log");

    public Dictionary<string, string?> Environment { get; } = [];

    /// <summary>URLs the browser stub received.</summary>
    public IReadOnlyList<string> Opened => System.IO.File.Exists(StubLog) ? System.IO.File.ReadAllLines(StubLog) : [];

    public string File(string relative, string content) => home.File(Path.Combine("work", relative), content);

    public string File(string relative, byte[] content) => home.File(Path.Combine("work", relative), content);

    public CliResult Run(params string[] args)
    {
        using var process = Start(args);
        var stdout = process.StandardOutput.ReadToEndAsync(TestContext.Current.CancellationToken);
        var stderr = process.StandardError.ReadToEndAsync(TestContext.Current.CancellationToken);
        process.WaitForExit();
        return new CliResult(process.ExitCode, stdout.Result, stderr.Result);
    }

    public Process Start(params string[] args)
    {
        var info = new ProcessStartInfo(Executable)
        {
            WorkingDirectory = Work,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach (var arg in args)
        {
            info.ArgumentList.Add(arg);
        }

        foreach (var (name, value) in Environment)
        {
            info.Environment[name] = value;
        }

        return Process.Start(info)!;
    }

    public void Dispose() => home.Dispose();
}
