using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;
using MdSharp.Cli;
using MdSharp.Rendering;

namespace MdSharp.Tests.Support;

/// <summary>Runs the real rendering pipeline on Markdown text.</summary>
public static class Render
{
    /// <summary>Renders <paramref name="markdown"/> as if it were the file at <paramref name="path"/>.</summary>
    internal static RenderResult Page(string markdown, string path = "/docs/doc.md") =>
        Renderer.Render(new SourceFile(Path.GetFileName(path), path, markdown), Platform.Current);

    /// <summary>The rendered page's HTML.</summary>
    public static string Html(string markdown, string path = "/docs/doc.md") => Page(markdown, path).Html;

    /// <summary>The rendered page, parsed.</summary>
    public static IHtmlDocument Dom(string markdown, string path = "/docs/doc.md") => Parse(Html(markdown, path));

    /// <summary>The inner HTML of the page's content element.</summary>
    public static string Body(string markdown, string path = "/docs/doc.md") =>
        Dom(markdown, path).QuerySelector("main")!.InnerHtml;

    public static IHtmlDocument Parse(string html) => new HtmlParser().ParseDocument(html);
}
