using System.Text;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;

namespace MdSharp.Rendering;

internal static class PlainText
{
    /// <summary>The text of a heading or other leaf block, with inline markup and raw HTML removed.</summary>
    public static string Of(LeafBlock block)
    {
        var builder = new StringBuilder();
        Append(block.Inline, builder);
        return builder.ToString().Trim();
    }

    private static void Append(ContainerInline? container, StringBuilder builder)
    {
        for (var inline = container?.FirstChild; inline is not null; inline = inline.NextSibling)
        {
            switch (inline)
            {
                case LiteralInline literal:
                    builder.Append(literal.Content);
                    break;
                case CodeInline code:
                    builder.Append(code.Content);
                    break;
                case AutolinkInline autolink:
                    builder.Append(autolink.Url);
                    break;
                case LineBreakInline:
                    builder.Append(' ');
                    break;
                case ContainerInline nested:
                    Append(nested, builder);
                    break;
            }
        }
    }
}
