using Markdig;
using Markdig.Syntax;
using MdSharp.Cli;

namespace MdSharp.Rendering;

/// <summary>The rendered page and any content errors found while rendering it.</summary>
internal sealed record RenderResult(string Html, IReadOnlyList<Diagnostic> Diagnostics);

internal static class Renderer
{
    private static readonly MarkdownPipeline Pipeline = MarkdownPipelineFactory.Create();

    public static RenderResult Render(SourceFile source)
    {
        var (frontMatter, body) = FrontMatter.Extract(source.Text);
        var document = Markdown.Parse(body, Pipeline);

        var html = Markdown.ToHtml(document, Pipeline);
        var page = HtmlShell.Build(Title(frontMatter, document, source), frontMatter.Lang ?? "en", html, extraCss: "");
        return new RenderResult(page, []);
    }

    /// <summary>Frontmatter title, then the first H1 as plain text, then the file name.</summary>
    public static string Title(FrontMatter frontMatter, MarkdownDocument document, SourceFile source)
    {
        if (frontMatter.Title is { } title)
        {
            return title;
        }

        var h1 = document.Descendants<HeadingBlock>().FirstOrDefault(h => h.Level == 1);
        return h1 is not null && PlainText.Of(h1) is { Length: > 0 } text
            ? text
            : Path.GetFileNameWithoutExtension(source.DisplayPath);
    }
}
