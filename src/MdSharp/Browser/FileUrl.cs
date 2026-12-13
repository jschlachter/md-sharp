using System.Text;

namespace MdSharp.Browser;

internal static class FileUrl
{
    /// <summary>
    /// Builds a <c>file://</c> URL from an absolute path: a Unix path, a Windows drive path
    /// (<c>C:\a\b</c>), or a UNC path (<c>\\server\share\a</c>). Each segment is percent-encoded.
    /// </summary>
    public static string From(string absolutePath)
    {
        string host = "", path;
        if (absolutePath.StartsWith(@"\\", StringComparison.Ordinal))
        {
            var rest = absolutePath[2..].Replace('\\', '/');
            var slash = rest.IndexOf('/', StringComparison.Ordinal);
            host = slash < 0 ? rest : rest[..slash];
            path = slash < 0 ? "/" : rest[slash..];
        }
        else if (absolutePath.Length >= 2 && absolutePath[1] == ':')
        {
            path = "/" + absolutePath.Replace('\\', '/');
        }
        else
        {
            path = absolutePath;
        }

        var builder = new StringBuilder("file://").Append(host);
        foreach (var segment in path.Split('/'))
        {
            if (builder.Length > 7 + host.Length || segment.Length > 0)
            {
                builder.Append('/');
            }

            builder.Append(IsDriveSegment(segment) ? segment : Uri.EscapeDataString(segment));
        }

        return builder.ToString();
    }

    private static bool IsDriveSegment(string segment) => segment.Length == 2 && segment[1] == ':' && char.IsAsciiLetter(segment[0]);
}
