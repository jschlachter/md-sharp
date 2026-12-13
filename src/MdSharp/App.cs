using System.Reflection;
using MdSharp.Cli;

namespace MdSharp;

internal sealed class App(TextWriter stdout, TextWriter stderr, string workingDirectory)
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

        _ = SourceReader.Read(command.File!, workingDirectory);
        return ExitCode.Success;
    }

    private static string OneLine(string message) => message.ReplaceLineEndings(" ");
}
