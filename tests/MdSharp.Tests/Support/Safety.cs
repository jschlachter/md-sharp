using AngleSharp.Dom;
using MdSharp.Rendering;

namespace MdSharp.Tests.Support;

/// <summary>Checks that a generated page contains nothing executable and loads nothing external except https images.</summary>
public static class Safety
{
    private static readonly string[] ForbiddenElements =
        ["script", "iframe", "frame", "object", "embed", "applet", "form", "button", "base", "link", "noscript", "template",
         "video", "audio", "track", "foreignObject", "use", "animate", "set", "math", "textarea", "select"];

    public static void AssertNoExecutableContent(string html)
    {
        var dom = Render.Parse(html);

        foreach (var name in ForbiddenElements)
        {
            Assert.Empty(dom.GetElementsByTagName(name));
        }

        Assert.DoesNotContain("<script", html, StringComparison.OrdinalIgnoreCase);

        // Exactly one style element and one CSP, both ours; one meta refresh would be a redirect.
        Assert.Single(dom.QuerySelectorAll("style"));
        Assert.DoesNotContain(dom.QuerySelectorAll("meta"), m => m.GetAttribute("http-equiv")?.Equals("refresh", StringComparison.OrdinalIgnoreCase) == true);
        Assert.Single(dom.QuerySelectorAll("meta[http-equiv]"));
        Assert.Equal(HtmlShell.ContentSecurityPolicy, dom.QuerySelector("meta[http-equiv]")!.GetAttribute("content"));

        foreach (var element in dom.All)
        {
            foreach (var attribute in element.Attributes)
            {
                var name = attribute.LocalName;
                Assert.False(name.StartsWith("on", StringComparison.OrdinalIgnoreCase), $"event handler {name} on <{element.LocalName}>");
                Assert.NotEqual("formaction", name, StringComparer.OrdinalIgnoreCase);
                if (name is "href" or "src" or "xlink:href" or "action" or "data" or "poster" or "background")
                {
                    AssertSafeUrl(element, name, attribute.Value);
                }
                else if (name == "srcset")
                {
                    foreach (var candidate in attribute.Value.Split(','))
                    {
                        AssertSafeUrl(element, name, candidate.Trim().Split(' ')[0]);
                    }
                }
                else if (name == "style")
                {
                    Assert.DoesNotContain("url(", attribute.Value, StringComparison.OrdinalIgnoreCase);
                    Assert.DoesNotContain("expression", attribute.Value, StringComparison.OrdinalIgnoreCase);
                }
            }
        }

        // Authored CSS never reaches the page: only the product stylesheet.
        var css = dom.QuerySelector("style")!.TextContent;
        Assert.DoesNotContain("@import", css, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("@font-face", css, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("evil.example", css, StringComparison.OrdinalIgnoreCase);
    }

    private static void AssertSafeUrl(IElement element, string attribute, string url)
    {
        var scheme = UrlPolicy.Scheme(url)?.ToLowerInvariant();
        var ok = scheme switch
        {
            null or "http" or "https" or "mailto" => true,
            "file" => element.LocalName == "a" && attribute == "href", // rewritten local links
            "data" => element.LocalName is "img" or "source" && url.StartsWith("data:image/", StringComparison.Ordinal) && !url.StartsWith("data:image/svg+xml,", StringComparison.Ordinal),
            _ => false,
        };
        Assert.True(ok, $"unsafe {attribute}=\"{url}\" on <{element.LocalName}>");
    }
}
