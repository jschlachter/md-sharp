using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using Ganss.Xss;

namespace MdSharp.Rendering;

/// <summary>
/// Sanitizes the rendered Markdown fragment, including authored raw HTML, against an allowlist
/// modeled on GitHub's. Trusted generated markup (highlighted code, diagrams, embedded images) is
/// added only after this runs.
/// </summary>
internal static class Sanitizer
{
    private static readonly HtmlSanitizer Instance = Create();

    /// <summary>Sanitizes an HTML fragment; the result is the body of the returned document.</summary>
    public static IHtmlDocument Sanitize(string html) => Instance.SanitizeDom(html);

    private static HtmlSanitizer Create()
    {
        var sanitizer = new HtmlSanitizer(new HtmlSanitizerOptions
        {
            AllowedTags = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                // Produced by Markdig.
                "h1", "h2", "h3", "h4", "h5", "h6", "p", "br", "hr", "em", "strong", "del", "a", "img", "blockquote",
                "ul", "ol", "li", "dl", "dt", "dd", "table", "thead", "tbody", "tfoot", "tr", "th", "td", "pre", "code",
                "input", "div", "span", "sup", "sub",

                // Authored raw HTML, as GitHub allows.
                "details", "summary", "kbd", "picture", "source", "b", "i", "s", "strike", "u", "ins", "mark", "q", "small",
                "abbr", "cite", "dfn", "samp", "var", "tt", "ruby", "rt", "rp", "caption", "figure", "figcaption", "wbr",
            },
            AllowedAttributes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "href", "src", "srcset", "media", "alt", "title", "id", "class", "align", "width", "height", "type",
                "checked", "disabled", "start", "reversed", "colspan", "rowspan", "open", "lang", "dir", "style",
            },
            AllowedCssProperties = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "text-align" },
            AllowedSchemes = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "http", "https", "mailto" },
            UriAttributes = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "href", "src", "srcset" },
        });

        sanitizer.FilterUrl += (_, e) =>
        {
            if (e.SanitizedUrl is not null && !UrlPolicy.IsAllowed(e.OriginalUrl))
            {
                e.SanitizedUrl = null;
            }

            // HtmlSanitizer reads "C:/x" as scheme "c"; it is a local path, which LocalReferences
            // then embeds, rejects with a placeholder, or rewrites to a file:// URL.
            if (e.SanitizedUrl is null && UrlPolicy.IsDrivePath(e.OriginalUrl))
            {
                e.SanitizedUrl = e.OriginalUrl;
            }
        };

        // Only disabled checkboxes, as Markdig renders for task lists.
        sanitizer.PostProcessNode += (_, e) =>
        {
            if (e.Node is IElement { LocalName: "input" } input)
            {
                if (!string.Equals(input.GetAttribute("type"), "checkbox", StringComparison.OrdinalIgnoreCase))
                {
                    input.Remove();
                    return;
                }

                input.SetAttribute("disabled", "disabled");
            }
        };

        return sanitizer;
    }
}
