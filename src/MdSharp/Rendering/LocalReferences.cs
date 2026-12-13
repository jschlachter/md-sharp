using AngleSharp.Dom;
using MdSharp.Cli;

namespace MdSharp.Rendering;

/// <summary>
/// Embeds local images as data URIs and rewrites relative links to absolute file:// URLs. Runs on
/// the sanitized DOM, so every URL here has already passed the URL policy.
/// </summary>
internal sealed class LocalReferences(SourceFile source, Func<string, string> fileUrl, List<Diagnostic> diagnostics)
{
    private readonly string baseDirectory = Path.GetDirectoryName(source.CanonicalPath)!;

    public void Process(IElement root)
    {
        foreach (var link in root.QuerySelectorAll("a[href]"))
        {
            var href = link.GetAttribute("href")!;
            if (IsLocal(href))
            {
                var (path, fragment) = Split(href);
                if (Resolve(path) is { } resolved)
                {
                    link.SetAttribute("href", fileUrl(resolved) + fragment);
                }
            }
        }

        foreach (var image in root.QuerySelectorAll("img"))
        {
            if (image.GetAttribute("src") is { } src && IsLocal(src) && !EmbedInto(image, "src", src))
            {
                image.Replace(Placeholder(root.Owner!, image.GetAttribute("alt") ?? "", src));
                continue;
            }

            ProcessSrcset(image);
        }

        foreach (var sourceElement in root.QuerySelectorAll("source"))
        {
            ProcessSrcset(sourceElement);
            if (!sourceElement.HasAttribute("srcset"))
            {
                sourceElement.Remove();
            }
        }
    }

    /// <summary>A local reference: a relative or absolute path, not a fragment, scheme, or network path.</summary>
    public static bool IsLocal(string url) =>
        url.Length > 0 && url[0] != '#' && !url.StartsWith("//", StringComparison.Ordinal) && !url.StartsWith(@"\\", StringComparison.Ordinal)
        && UrlPolicy.Scheme(url) is null;

    private void ProcessSrcset(IElement element)
    {
        if (element.GetAttribute("srcset") is not { } srcset)
        {
            return;
        }

        var kept = new List<string>();
        foreach (var candidate in srcset.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var space = candidate.IndexOfAny([' ', '\t', '\n']);
            var url = space < 0 ? candidate : candidate[..space];
            var descriptor = space < 0 ? "" : candidate[space..];
            if (!IsLocal(url))
            {
                kept.Add(candidate);
            }
            else if (Embed(url) is { } dataUri)
            {
                kept.Add(dataUri + descriptor);
            }
        }

        if (kept.Count == 0)
        {
            element.RemoveAttribute("srcset");
        }
        else
        {
            element.SetAttribute("srcset", string.Join(", ", kept));
        }
    }

    private bool EmbedInto(IElement element, string attribute, string url)
    {
        if (Embed(url) is not { } dataUri)
        {
            return false;
        }

        element.SetAttribute(attribute, dataUri);
        return true;
    }

    private string? Embed(string url)
    {
        var (path, _) = Split(url);
        var (dataUri, error) = Resolve(path) is { } resolved ? ImageEmbedder.Embed(resolved) : (null, "invalid path");
        if (error is not null)
        {
            var shown = string.Concat(path.Select(c => char.IsControl(c) ? $"\\x{(int)c:X2}" : c.ToString()));
            diagnostics.Add(new Diagnostic($"image '{shown}' not embedded: {error}", source.DisplayPath, LineOf(url)));
        }

        return dataUri;
    }

    private static IElement Placeholder(IDocument document, string alt, string url)
    {
        var path = Split(url).Path;
        var placeholder = document.CreateElement("span");
        placeholder.ClassName = "mdsharp-image-error";
        placeholder.SetAttribute("role", "img");
        placeholder.SetAttribute("aria-label", alt.Length > 0 ? alt : path);
        placeholder.TextContent = alt.Length > 0 ? $"[image: {alt}] {path}" : $"[image] {path}";
        return placeholder;
    }

    // Null for a path the file system cannot represent, such as one containing a NUL.
    private string? Resolve(string path)
    {
        try
        {
            return Path.GetFullPath(path, baseDirectory);
        }
        catch (Exception e) when (e is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return null;
        }
    }

    // Drops the query and fragment from a path (e.g. "img.png?raw=true") and decodes percent-escapes.
    private static (string Path, string Fragment) Split(string url)
    {
        var hash = url.IndexOf('#', StringComparison.Ordinal);
        var fragment = hash < 0 ? "" : url[hash..];
        var path = hash < 0 ? url : url[..hash];
        var query = path.IndexOf('?', StringComparison.Ordinal);
        if (query >= 0)
        {
            path = path[..query];
        }

        return (Uri.UnescapeDataString(path), fragment);
    }

    // The first source line that mentions the reference, for the diagnostic.
    private int? LineOf(string url)
    {
        var lines = source.Text.Split('\n');
        var decoded = Split(url).Path;
        var index = Array.FindIndex(lines, l => l.Contains(url, StringComparison.Ordinal) || l.Contains(decoded, StringComparison.Ordinal));
        return index < 0 ? null : index + 1;
    }
}
