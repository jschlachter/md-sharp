using System.Reflection;
using MdSharp.Browser;
using MdSharp.Cli;
using MdSharp.Output;
using MdSharp.Rendering;

namespace MdSharp;

internal sealed class App(TextWriter stdout, TextWriter stderr, string workingDirectory, Platform platform)
{
    public static string Version
    {
        get
        {
            var version = typeof(App).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "0.0.0";
            var plus = version.IndexOf('+', StringComparison.Ordinal);
            return plus < 0 ? version : version[..plus];
        }
    }

    public int Run(IReadOnlyList<string> args)
    {
        try
        {
            return (int)RunCore(args);
        }
        catch (InputException e)
        {
            stderr.WriteLine(new Diagnostic(e.Message));
            return (int)ExitCode.InputError;
        }
#pragma warning disable CA1031 // Any unhandled exception becomes exit 70 with a one-line message.
        catch (Exception e)
#pragma warning restore CA1031
        {
            stderr.WriteLine($"mdsharp: internal error: {e.GetType().Name}: {OneLine(e.Message)}");
            return (int)ExitCode.InternalError;
        }
    }

    private ExitCode RunCore(IReadOnlyList<string> args)
    {
        var command = CommandLine.Parse(args);
        switch (command.Mode)
        {
            case CommandMode.Help:
                stdout.WriteLine(CommandLine.Usage);
                return ExitCode.Success;
            case CommandMode.Version:
                stdout.WriteLine($"mdsharp {Version}");
                return ExitCode.Success;
        }

        var source = SourceReader.Read(command.File!, workingDirectory);
        var result = Renderer.Render(source, platform);

        var root = CachePaths.Root(platform);
        var outputFile = CachePaths.OutputFile(root, source.CanonicalPath);
        OutputWriter.Write(root, outputFile, result.Html);
        OutputWriter.Prune(root, keep: Path.GetDirectoryName(outputFile)!, DateTime.UtcNow);

        var code = ExitCode.Success;
        foreach (var diagnostic in result.Diagnostics)
        {
            stderr.WriteLine(diagnostic);
            code = ExitCode.ContentError;
        }

        stdout.WriteLine(outputFile);
        if (command.NoOpen)
        {
            return code;
        }

        if (BrowserOpener.Launch(BrowserOpener.Select(platform, outputFile)) is { } error)
        {
            stderr.WriteLine(new Diagnostic($"could not open the browser ({error}); the file was written to {outputFile}; use --no-open to skip opening"));
            code = ExitCodes.Combine(code, ExitCode.OpenFailed);
        }

        return code;
    }

    private static string OneLine(string message) => message.ReplaceLineEndings(" ");
}
