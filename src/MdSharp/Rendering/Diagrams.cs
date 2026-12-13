using System.Text.RegularExpressions;
using Markdig.Syntax;
using MdSharp.Cli;
using Mermaider;
using Mermaider.Models;

namespace MdSharp.Rendering;

/// <summary>Renders Mermaid fences to inline SVG with Mermaider, or to a visible error block.</summary>
internal static partial class Diagrams
{
    // Each input color is a distinct Catppuccin Latte color. After rendering, every occurrence of
    // one is replaced with its palette variable, which the product CSS switches to Mocha in dark mode.
    private static readonly Dictionary<string, string> Palette = new(StringComparer.OrdinalIgnoreCase)
    {
        ["#eff1f5"] = "base",
        ["#4c4f69"] = "text",
        ["#7c7f93"] = "overlay2",
        ["#1e66f5"] = "blue",
        ["#6c6f85"] = "subtext0",
        ["#e6e9ef"] = "mantle",
        ["#bcc0cc"] = "surface1",
        ["#8839ef"] = "mauve",
        ["#40a02b"] = "green",
        ["#fe640b"] = "peach",
        ["#209fb5"] = "sapphire",
        ["#d20f39"] = "red",
        ["#df8e1d"] = "yellow",
        ["#ea76cb"] = "pink",
        ["#179299"] = "teal",
        ["#7287fd"] = "lavender",
        ["#e64553"] = "maroon",
        ["#04a5e5"] = "sky",
        ["#dd7878"] = "flamingo",
    };

    private static readonly RenderOptions Options = new()
    {
        Bg = "#eff1f5",
        Fg = "#4c4f69",
        Line = "#7c7f93",
        Accent = "#1e66f5",
        Muted = "#6c6f85",
        Surface = "#e6e9ef",
        Border = "#bcc0cc",
        Success = "#40a02b",
        Failure = "#d20f39",
        Warning = "#df8e1d",
        Info = "#04a5e5",
        DataPalette = ["#8839ef", "#40a02b", "#fe640b", "#209fb5", "#d20f39", "#df8e1d", "#ea76cb", "#179299", "#7287fd", "#e64553"],
        Font = "system-ui",
    };

    public static bool IsMermaid(CodeBlock block) =>
        block is FencedCodeBlock { Info: { } info } && info.Equals("mermaid", StringComparison.OrdinalIgnoreCase);

    /// <summary>Renders a Mermaid block. On failure, adds a diagnostic and returns an error block.</summary>
    public static string Render(FencedCodeBlock block, string displayPath, List<Diagnostic> diagnostics)
    {
        var source = block.Lines.ToString();
        var fenceLine = block.Line + 1; // Markdig lines are 0-based; this is the opening fence.

        string svg;
        try
        {
            svg = MermaidRenderer.RenderSvg(source, Options);
        }
#pragma warning disable CA1031 // Any renderer failure becomes a visible error block, not a crash.
        catch (Exception e)
#pragma warning restore CA1031
        {
            var (message, diagramLine) = Describe(e, source);
            return Error(block, displayPath, diagnostics, $"invalid Mermaid diagram: {message}", diagramLine is { } l ? fenceLine + l : fenceLine, source);
        }

        if (SvgSafety.Check(svg) is { } problem)
        {
            return Error(block, displayPath, diagnostics, $"Mermaid diagram produced unsafe SVG: {problem}", fenceLine, source);
        }

        return $"<div class=\"mdsharp-diagram\">\n{Themed(Accessible(svg, source))}\n</div>";
    }

    /// <summary>A display name for the diagram type, from its header line, such as "Flowchart".</summary>
    public static string TypeName(string source)
    {
        var header = MeaningfulLines(source).FirstOrDefault()?.Split([' ', '\t'], 2)[0] ?? "";
        return header.ToLowerInvariant() switch
        {
            "graph" or "flowchart" or "flowchart-elk" => "Flowchart",
            "sequencediagram" => "Sequence",
            "classdiagram" or "classdiagram-v2" => "Class",
            "statediagram" or "statediagram-v2" => "State",
            "erdiagram" => "Entity relationship",
            "xychart" or "xychart-beta" => "XY chart",
            "gitgraph" => "Git graph",
            "c4context" or "c4container" or "c4component" or "c4dynamic" or "c4deployment" => "C4",
            "requirementdiagram" => "Requirement",
            "quadrantchart" => "Quadrant chart",
            "sankey" or "sankey-beta" => "Sankey",
            "" => "Mermaid",
            var other => char.ToUpperInvariant(other[0]) + other[1..].Replace("-beta", "", StringComparison.Ordinal),
        };
    }

    // Mermaider sets role="img" and an aria-label only when the diagram has accTitle.
    private static string Accessible(string svg, string source)
    {
        var end = svg.IndexOf('>', StringComparison.Ordinal);
        var tag = svg[..end];
        var extra = "";
        if (!tag.Contains(" role=\"", StringComparison.Ordinal))
        {
            extra += " role=\"img\"";
        }

        if (!tag.Contains(" aria-label=\"", StringComparison.Ordinal))
        {
            extra += $" aria-label=\"{HtmlText.Escape(TypeName(source) + " diagram")}\"";
        }

        return tag + extra + svg[end..];
    }

    private static string Themed(string svg) =>
        HexColor().Replace(svg, m => Palette.TryGetValue(m.Value, out var name) ? $"var(--{name})" : m.Value);

    private static string Error(FencedCodeBlock block, string displayPath, List<Diagnostic> diagnostics, string message, int line, string source)
    {
        diagnostics.Add(new Diagnostic(message, displayPath, line));
        return $"""
            <div class="mdsharp-error" role="note">
            <p class="mdsharp-error-title">Mermaid diagram error (line {line})</p>
            <p>{HtmlText.Escape(message)}</p>
            <pre><code class="language-mermaid">{HtmlText.Escape(source)}</code></pre>
            </div>
            """;
    }

    // The first line of the message, and the 1-based line within the diagram when it can be found.
    private static (string Message, int? Line) Describe(Exception e, string source)
    {
        var message = (e as MermaidParseException)?.Problem ?? e.Message.Split('\n')[0].Trim();
        if (message.Length == 0)
        {
            message = e.GetType().Name;
        }

        if (e is not MermaidParseException parse)
        {
            return (message, null);
        }

        if (parse.Line is { } line)
        {
            return (message, line);
        }

        if (parse.SourceLine is { Length: > 0 } sourceLine)
        {
            var index = Array.FindIndex(source.Split('\n'), l => l.TrimEnd('\r') == sourceLine.TrimEnd('\r'));
            if (index >= 0)
            {
                return (message, index + 1);
            }
        }

        return (message, null);
    }

    private static IEnumerable<string> MeaningfulLines(string source)
    {
        var inFrontMatter = false;
        var first = true;
        foreach (var raw in source.Split('\n'))
        {
            var line = raw.Trim();
            if (first && line == "---")
            {
                inFrontMatter = true;
                first = false;
                continue;
            }

            first = false;
            if (inFrontMatter)
            {
                inFrontMatter = line != "---";
                continue;
            }

            if (line.Length > 0 && !line.StartsWith("%%", StringComparison.Ordinal))
            {
                yield return line;
            }
        }
    }

    [GeneratedRegex("#[0-9a-fA-F]{6}\\b")]
    private static partial Regex HexColor();
}
