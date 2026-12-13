using System.Xml;

namespace MdSharp.Rendering;

/// <summary>
/// Checks generated SVG for scripts, event handlers, external resource loads, and unsafe links.
/// Mermaider already sanitizes its output; this is an independent check of what we embed.
/// </summary>
internal static class SvgSafety
{
    private static readonly HashSet<string> ForbiddenElements = new(StringComparer.OrdinalIgnoreCase)
    {
        "script", "foreignObject", "iframe", "object", "embed", "image", "use", "animate", "animateMotion",
        "animateTransform", "set", "feImage", "a", "handler", "listener", "link", "meta", "base",
    };

    /// <summary>Returns the first problem found, or null if the SVG is safe.</summary>
    public static string? Check(string svg)
    {
        try
        {
            using var reader = XmlReader.Create(new StringReader(svg), new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null,
            });

            while (reader.Read())
            {
                switch (reader.NodeType)
                {
                    case XmlNodeType.Element:
                        if (ForbiddenElements.Contains(reader.LocalName))
                        {
                            return $"forbidden element <{reader.LocalName}>";
                        }

                        if (reader.LocalName == "style" && !reader.IsEmptyElement && CheckCss(reader.ReadElementContentAsString()) is { } styleProblem)
                        {
                            return styleProblem;
                        }

                        if (CheckAttributes(reader) is { } problem)
                        {
                            return problem;
                        }

                        break;
                    case XmlNodeType.ProcessingInstruction:
                        return "processing instruction";
                }
            }

            return null;
        }
        catch (XmlException e)
        {
            return $"malformed SVG: {e.Message}";
        }
    }

    private static string? CheckAttributes(XmlReader reader)
    {
        for (var more = reader.MoveToFirstAttribute(); more; more = reader.MoveToNextAttribute())
        {
            var name = reader.LocalName;
            if (name.StartsWith("on", StringComparison.OrdinalIgnoreCase))
            {
                return $"event handler attribute '{reader.Name}'";
            }

            if (name is "href" or "src" or "action" or "formaction" && !reader.Value.StartsWith('#'))
            {
                return $"external reference in '{reader.Name}'";
            }

            if (CheckCss(reader.Value) is { } problem)
            {
                return problem;
            }
        }

        reader.MoveToElement();
        return null;
    }

    // CSS may refer only to fragments inside the document: url(#id).
    private static string? CheckCss(string css)
    {
        if (css.Contains("@import", StringComparison.OrdinalIgnoreCase) || css.Contains("expression(", StringComparison.OrdinalIgnoreCase))
        {
            return "unsafe CSS";
        }

        for (var index = css.IndexOf("url(", StringComparison.OrdinalIgnoreCase); index >= 0; index = css.IndexOf("url(", index + 4, StringComparison.OrdinalIgnoreCase))
        {
            var target = css.AsSpan(index + 4).TrimStart().TrimStart("'\"");
            if (!target.StartsWith("#"))
            {
                return "external url() in CSS";
            }
        }

        return null;
    }
}
