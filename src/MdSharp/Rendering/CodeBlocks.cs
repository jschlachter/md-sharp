using Markdig.Syntax;
using MdSharp.Cli;

namespace MdSharp.Rendering;

internal static class CodeBlocks
{
    /// <summary>
    /// The trusted rendering of a code block: a Mermaid diagram, highlighted code when the
    /// language is known, or plain escaped code.
    /// </summary>
    public static string Render(CodeBlock block, Highlighter highlighter, string displayPath, List<Diagnostic> diagnostics)
    {
        if (Diagrams.IsMermaid(block))
        {
            return Diagrams.Render((FencedCodeBlock)block, displayPath, diagnostics);
        }

        var language = (block as FencedCodeBlock)?.Info is { Length: > 0 } info ? info : null;
        var code = block.Lines.ToString();
        var languageClass = language is null ? "" : $" class=\"language-{HtmlText.Escape(language)}\"";
        var body = language is null ? null : highlighter.Highlight(code, language);
        return $"<pre><code{languageClass}>{body ?? HtmlText.Escape(code)}\n</code></pre>";
    }
}
