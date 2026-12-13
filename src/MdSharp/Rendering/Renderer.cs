using System.Text;
using Markdig;
using Markdig.Renderers;
using Markdig.Syntax;
using MdSharp.Browser;
using MdSharp.Cli;

namespace MdSharp.Rendering;

/// <summary>The rendered page and any content errors found while rendering it.</summary>
internal sealed record RenderResult(string Html, IReadOnlyList<Diagnostic> Diagnostics);

/// <summary>
/// The processing pipeline. The order of the stages in <see cref="Render"/> is part of the
/// security contract: authored content is sanitized before trusted generated markup is added.
/// </summary>
internal static class Renderer
{
    private static readonly MarkdownPipeline Pipeline = MarkdownPipelineFactory.Create();

    public static RenderResult Render(SourceFile source, Platform platform)
    {
        // Links must work where the browser runs: under WSL that is Windows.
        Func<string, string> fileUrl = platform.IsWsl ? path => FileUrl.From(BrowserOpener.WindowsPath(platform, path)) : FileUrl.From;
        var diagnostics = new List<Diagnostic>();

        // 1. Parse, with frontmatter split off.
        var (frontMatter, body) = FrontMatter.Extract(source.Text);
        var document = Markdown.Parse(body, Pipeline);

        // 2. Render Markdown to HTML with each code block as an opaque slot.
        var slots = new CodeBlockSlots();
        var fragment = ToHtml(document, slots);

        // 3. Sanitize authored content: raw HTML, links, and image URLs.
        var dom = Sanitizer.Sanitize(fragment);

        // 4. Rewrite relative links to file:// URLs and embed local images.
        new LocalReferences(source, fileUrl, diagnostics).Process(dom.Body!);
        fragment = dom.Body!.InnerHtml;

        // 5. Add trusted generated markup: Mermaid diagrams and highlighted code.
        var highlighter = new Highlighter();
        fragment = slots.Fill(fragment, block => CodeBlocks.Render(block, highlighter, source.DisplayPath, diagnostics));

        // 6. Place the fragment in the HTML shell.
        var page = HtmlShell.Build(Title(frontMatter, document, source), frontMatter.Lang ?? "en", fragment, extraCss: highlighter.Css());
        return new RenderResult(page, diagnostics);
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

    private static string ToHtml(MarkdownDocument document, CodeBlockSlots slots)
    {
        using var writer = new StringWriter(new StringBuilder());
        var renderer = new HtmlRenderer(writer);
        Pipeline.Setup(renderer);
        renderer.ObjectRenderers.ReplaceOrAdd<Markdig.Renderers.Html.CodeBlockRenderer>(slots);
        renderer.Render(document);
        writer.Flush();
        return writer.ToString();
    }
}
