using Markdig;
using Markdig.Extensions.AutoIdentifiers;
using Markdig.Extensions.EmphasisExtras;
using Markdig.Helpers;
using Markdig.Renderers;

namespace MdSharp.Rendering;

internal static class MarkdownPipelineFactory
{
    /// <summary>
    /// GFM plus GitHub alerts, emoji shortcodes, and definition lists. Extensions are listed one by
    /// one: <c>UseAdvancedExtensions</c> would also enable generic attributes (<c>{onclick=...}</c>).
    /// </summary>
    public static MarkdownPipeline Create() => new MarkdownPipelineBuilder()
        .UsePipeTables()
        .UseTaskLists()
        .UseEmphasisExtras(EmphasisExtraOptions.Strikethrough)
        .UseAutoLinks()
        .UseFootnotes()
        .UseAlertBlocks(RenderAlertTitle)
        .UseEmojiAndSmiley(enableSmileys: false)
        .UseDefinitionLists()
        .UseAutoIdentifiers(AutoIdentifierOptions.GitHub)
        .Build();

    // Title text only; the icon comes from CSS so no SVG passes through the sanitizer.
    private static void RenderAlertTitle(HtmlRenderer renderer, StringSlice kind)
    {
        var name = kind.ToString().ToLowerInvariant();
        renderer.Write("<p class=\"markdown-alert-title\">")
            .WriteEscape(char.ToUpperInvariant(name[0]) + name[1..])
            .Write("</p>\n");
    }
}
