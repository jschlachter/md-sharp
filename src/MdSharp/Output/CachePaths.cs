using System.Security.Cryptography;
using System.Text;

namespace MdSharp.Output;

internal static class CachePaths
{
    /// <summary>The per-user cache directory for generated files.</summary>
    public static string Root(Platform platform) => platform.Os switch
    {
        OsKind.MacOS => Path.Combine(platform.Home, "Library", "Caches", "mdsharp"),
        OsKind.Windows => Path.Combine(
            platform.GetEnv("LOCALAPPDATA") is { Length: > 0 } local ? local : Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "mdsharp",
            "cache"),
        _ => Path.Combine(
            platform.GetEnv("XDG_CACHE_HOME") is { Length: > 0 } xdg && Path.IsPathRooted(xdg) ? xdg : Path.Combine(platform.Home, ".cache"),
            "mdsharp"),
    };

    /// <summary>The first 16 hex characters of the SHA-256 of the canonical source path.</summary>
    public static string Key(string canonicalSourcePath) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(canonicalSourcePath)))[..16];

    /// <summary>The output file for a source: <c>&lt;root&gt;/&lt;key&gt;/&lt;source-name&gt;.html</c>.</summary>
    public static string OutputFile(string root, string canonicalSourcePath) =>
        Path.Combine(root, Key(canonicalSourcePath), Path.GetFileNameWithoutExtension(canonicalSourcePath) + ".html");
}
