namespace MdSharp.Cli;

internal enum CommandMode
{
    Render,
    Help,
    Version,
}

internal sealed record CommandLine(CommandMode Mode, string? File = null, bool NoOpen = false)
{
    public const string Usage = """
        Usage:
          mdsharp [--no-open] <file.md>
          mdsharp -h | --help
          mdsharp -V | --version

        Renders one Markdown file to a self-contained HTML file and opens it in the browser.

        Options:
          --no-open      Generate the file and print its path without opening a browser.
          -h, --help     Show this help.
          -V, --version  Show the version.
        """;

    public static CommandLine Parse(IReadOnlyList<string> args)
    {
        var files = new List<string>();
        bool help = false, version = false, noOpen = false;

        foreach (var arg in args)
        {
            switch (arg)
            {
                case "-h" or "--help":
                    help = true;
                    break;
                case "-V" or "--version":
                    version = true;
                    break;
                case "--no-open":
                    noOpen = true;
                    break;
                case ['-', _, ..]:
                    throw new InputException($"unknown option '{arg}' (see --help)");
                default:
                    files.Add(arg);
                    break;
            }
        }

        if (help)
        {
            return new CommandLine(CommandMode.Help);
        }

        if (version)
        {
            return new CommandLine(CommandMode.Version);
        }

        return files.Count switch
        {
            0 => throw new InputException("missing Markdown file argument (see --help)"),
            1 => new CommandLine(CommandMode.Render, files[0], noOpen),
            _ => throw new InputException("expected exactly one Markdown file (see --help)"),
        };
    }
}
