namespace MdSharp.Rendering;

internal static class UrlPolicy
{
    private static readonly string[] AllowedSchemes = ["http", "https", "mailto"];

    // C0 controls and space, which browsers strip from both ends of a URL.
    private static readonly char[] ControlAndSpace = [.. Enumerable.Range(0, 33).Select(i => (char)i)];

    /// <summary>
    /// Allows http, https, and mailto URLs, relative paths, and fragments. Anything else with a
    /// scheme (javascript:, data:, vbscript:, file:, ...) is rejected. The URL is checked the way
    /// a browser reads it: surrounding whitespace and control characters, and tabs and newlines
    /// anywhere, are ignored. Entity-encoded variants are decoded by the HTML parser beforehand.
    /// </summary>
    public static bool IsAllowed(string url) => Scheme(url) is not { } scheme || AllowedSchemes.Contains(scheme, StringComparer.OrdinalIgnoreCase);

    /// <summary>The URL's scheme, or null for a relative URL.</summary>
    public static string? Scheme(string url)
    {
        var normalized = new string([.. url.Where(c => c is not ('\t' or '\n' or '\r'))]).Trim().TrimStart(ControlAndSpace).TrimEnd(ControlAndSpace);
        var colon = normalized.IndexOf(':', StringComparison.Ordinal);
        if (colon <= 0)
        {
            return null;
        }

        // No scheme is one letter long: "C:/x" or "c:\\x" is a Windows drive path.
        if (IsDrivePath(normalized))
        {
            return null;
        }

        var end = normalized.AsSpan().IndexOfAny("/?#");
        if (end >= 0 && end < colon)
        {
            return null;
        }

        return normalized[..colon];
    }

    /// <summary>A Windows absolute path such as <c>C:/x</c> or <c>c:\x</c>.</summary>
    public static bool IsDrivePath(string url) =>
        url.Length >= 3 && char.IsAsciiLetter(url[0]) && url[1] == ':' && url[2] is '/' or '\\';
}
