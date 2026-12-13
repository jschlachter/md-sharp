using Markdig.Syntax;

namespace MdSharp.Rendering;

internal static class CodeBlocks
{
    /// <summary>The trusted rendering of a code block: escaped code in <c>pre</c>/<c>code</c>.</summary>
    public static string Render(CodeBlock block)
    {
        var language = (block as FencedCodeBlock)?.Info is { Length: > 0 } info ? info : null;
        var code = block.Lines.ToString();
        var languageClass = language is null ? "" : $" class=\"language-{HtmlText.Escape(language)}\"";
        return $"<pre><code{languageClass}>{HtmlText.Escape(code)}\n</code></pre>";
    }
}
