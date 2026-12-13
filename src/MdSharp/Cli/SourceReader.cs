using System.Text;
using System.Text.Unicode;

namespace MdSharp.Cli;

/// <summary>A validated Markdown source file.</summary>
/// <param name="DisplayPath">The path as the user gave it, for diagnostics.</param>
/// <param name="CanonicalPath">The absolute path with the file's symlinks resolved.</param>
/// <param name="Text">The decoded text, without a BOM.</param>
internal sealed record SourceFile(string DisplayPath, string CanonicalPath, string Text);

internal static class SourceReader
{
    public const long MaxBytes = 50L * 1024 * 1024;

    private static readonly string[] Extensions = [".md", ".markdown", ".mdown"];

    public static SourceFile Read(string path, string workingDirectory)
    {
        var fullPath = Path.GetFullPath(path, workingDirectory);

        if (Directory.Exists(fullPath))
        {
            throw new InputException($"'{path}' is a directory, not a Markdown file");
        }

        if (!File.Exists(fullPath))
        {
            throw new InputException($"'{path}' does not exist");
        }

        if (!Extensions.Contains(Path.GetExtension(fullPath), StringComparer.OrdinalIgnoreCase))
        {
            throw new InputException($"'{path}' is not a Markdown file (expected .md, .markdown, or .mdown)");
        }

        var canonical = Canonicalize(fullPath);
        var info = new FileInfo(canonical);
        if (info.Length > MaxBytes)
        {
            throw new InputException($"'{path}' is larger than 50 MB");
        }

        byte[] bytes;
        try
        {
            bytes = File.ReadAllBytes(canonical);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw new InputException($"cannot read '{path}': {e.Message}");
        }

        return new SourceFile(path, canonical, Decode(bytes, path));
    }

    /// <summary>Resolves the final target of a symlinked file.</summary>
    public static string Canonicalize(string fullPath)
    {
        var target = new FileInfo(fullPath).ResolveLinkTarget(returnFinalTarget: true);
        return target is null ? fullPath : Path.GetFullPath(target.FullName);
    }

    public static string Decode(ReadOnlySpan<byte> bytes, string displayPath)
    {
        var start = bytes.StartsWith("﻿"u8) ? 3 : 0;
        var body = bytes[start..];

        if (!Utf8.IsValid(body))
        {
            throw new InputException($"'{displayPath}' is not valid UTF-8 (invalid byte at offset {start + InvalidOffset(body)})");
        }

        return Encoding.UTF8.GetString(body);
    }

    private static int InvalidOffset(ReadOnlySpan<byte> bytes)
    {
        var offset = 0;
        while (offset < bytes.Length)
        {
            if (Rune.DecodeFromUtf8(bytes[offset..], out _, out var consumed) != System.Buffers.OperationStatus.Done)
            {
                return offset;
            }

            offset += consumed;
        }

        return offset;
    }
}
