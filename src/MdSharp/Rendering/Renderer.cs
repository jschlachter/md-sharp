using System.Net;
using Markdig;
using MdSharp.Cli;

namespace MdSharp.Rendering;

/// <summary>The rendered page and any content errors found while rendering it.</summary>
internal sealed record RenderResult(string Html, IReadOnlyList<Diagnostic> Diagnostics);

internal static class Renderer
{
    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder().UseAdvancedExtensions().Build();

    public static RenderResult Render(SourceFile source)
    {
        var body = Markdown.ToHtml(source.Text, Pipeline);
        var title = WebUtility.HtmlEncode(Path.GetFileNameWithoutExtension(source.CanonicalPath));
        var html = $"<!DOCTYPE html>\n<html lang=\"en\">\n<head>\n<meta charset=\"utf-8\">\n<title>{title}</title>\n</head>\n<body>\n{body}</body>\n</html>\n";
        return new RenderResult(html, []);
    }
}
