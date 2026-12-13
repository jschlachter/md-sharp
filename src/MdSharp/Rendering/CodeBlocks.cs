using Markdig.Syntax;

namespace MdSharp.Rendering;

internal static class CodeBlocks
{
    /// <summary>
    /// The trusted rendering of a code block: highlighted when the language is known, otherwise
    /// plain escaped code.
    /// </summary>
    public static string Render(CodeBlock block, Highlighter highlighter)
    {
        var language = (block as FencedCodeBlock)?.Info is { Length: > 0 } info ? info : null;
        var code = block.Lines.ToString();
        var languageClass = language is null ? "" : $" class=\"language-{HtmlText.Escape(language)}\"";
        var body = language is null ? null : highlighter.Highlight(code, language);
        return $"<pre><code{languageClass}>{body ?? HtmlText.Escape(code)}\n</code></pre>";
    }
}
