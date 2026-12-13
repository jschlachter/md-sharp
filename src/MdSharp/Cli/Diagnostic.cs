namespace MdSharp.Cli;

/// <summary>A one-line message for stderr, optionally tied to a source file and line.</summary>
internal sealed record Diagnostic(string Message, string? File = null, int? Line = null)
{
    public override string ToString() => (File, Line) switch
    {
        (null, _) => $"mdsharp: error: {Message}",
        (_, null) => $"{File}: error: {Message}",
        _ => $"{File}:{Line}: error: {Message}",
    };
}
