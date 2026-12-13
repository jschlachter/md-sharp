using System.Text;

namespace MdSharp.Rendering;

internal static class ImageEmbedder
{
    public const long MaxBytes = 10L * 1024 * 1024;

    private static readonly Dictionary<string, string> MimeTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".png"] = "image/png",
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".gif"] = "image/gif",
        [".webp"] = "image/webp",
        [".svg"] = "image/svg+xml",
    };

    /// <summary>
    /// Reads a local image and returns it as a typed base64 data URI, or the reason it was rejected.
    /// The extension must be supported, the file signature must match it, and the file must be at most 10 MB.
    /// </summary>
    public static (string? DataUri, string? Error) Embed(string path)
    {
        if (!MimeTypes.TryGetValue(Path.GetExtension(path), out var mime))
        {
            return (null, "unsupported image type (expected PNG, JPEG, GIF, WebP, or SVG)");
        }

        FileInfo file;
        try
        {
            file = new FileInfo(path);
            if (file.ResolveLinkTarget(returnFinalTarget: true) is { } target)
            {
                file = new FileInfo(target.FullName);
            }
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
        {
            return (null, "image not found");
        }
        catch (IOException e)
        {
            return (null, $"cannot read image: {e.Message}");
        }

        if (Directory.Exists(file.FullName))
        {
            return (null, "is a directory");
        }

        if (!file.Exists)
        {
            return (null, "image not found");
        }

        if (file.Length > MaxBytes)
        {
            return (null, "image is larger than 10 MB");
        }

        byte[] bytes;
        try
        {
            bytes = File.ReadAllBytes(file.FullName);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return (null, $"cannot read image: {e.Message}");
        }

        if (!SignatureMatches(mime, bytes))
        {
            return (null, $"file content is not a valid {mime} image");
        }

        return ($"data:{mime};base64,{Convert.ToBase64String(bytes)}", null);
    }

    public static bool SignatureMatches(string mime, ReadOnlySpan<byte> bytes) => mime switch
    {
        "image/png" => bytes.StartsWith((ReadOnlySpan<byte>)[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]),
        "image/jpeg" => bytes.StartsWith((ReadOnlySpan<byte>)[0xFF, 0xD8, 0xFF]),
        "image/gif" => bytes.StartsWith("GIF87a"u8) || bytes.StartsWith("GIF89a"u8),
        "image/webp" => bytes.Length >= 12 && bytes.StartsWith("RIFF"u8) && bytes[8..12].SequenceEqual("WEBP"u8),
        "image/svg+xml" => IsSvg(bytes),
        _ => false,
    };

    // An SVG is XML text whose first element is <svg>, after an optional BOM, XML declaration,
    // comments, and doctype.
    private static bool IsSvg(ReadOnlySpan<byte> bytes)
    {
        var head = Encoding.UTF8.GetString(bytes[..Math.Min(bytes.Length, 4096)]).TrimStart('﻿');
        var index = 0;
        while (true)
        {
            while (index < head.Length && char.IsWhiteSpace(head[index]))
            {
                index++;
            }

            var rest = head.AsSpan(index);
            if (rest.StartsWith("<svg", StringComparison.Ordinal))
            {
                return rest.Length > 4 && (char.IsWhiteSpace(rest[4]) || rest[4] is '>' or '/');
            }

            var terminator = rest.StartsWith("<?", StringComparison.Ordinal) ? "?>"
                : rest.StartsWith("<!--", StringComparison.Ordinal) ? "-->"
                : rest.StartsWith("<!DOCTYPE", StringComparison.OrdinalIgnoreCase) ? ">"
                : null;
            var close = terminator is null ? -1 : rest.IndexOf(terminator, StringComparison.Ordinal);
            if (close < 0)
            {
                return false;
            }

            index += close + terminator!.Length;
        }
    }
}
