namespace MdSharp.Rendering;

/// <summary>
/// YAML (<c>---</c>) or TOML (<c>+++</c>) frontmatter at the start of a document. Only flat
/// <c>title</c> and <c>lang</c> values are read; the block is never shown.
/// </summary>
internal sealed record FrontMatter(string? Title, string? Lang)
{
    /// <summary>
    /// Splits off frontmatter. The returned body keeps the frontmatter lines as blank lines, so
    /// line numbers in diagnostics still match the source file.
    /// </summary>
    public static (FrontMatter FrontMatter, string Body) Extract(string text)
    {
        var lines = text.Split('\n');
        var fence = lines[0].TrimEnd('\r');
        if (fence is not ("---" or "+++"))
        {
            return (new FrontMatter(null, null), text);
        }

        var close = Array.FindIndex(lines, 1, l => l.TrimEnd('\r') == fence || (fence == "---" && l.TrimEnd('\r') == "..."));
        if (close < 0)
        {
            return (new FrontMatter(null, null), text);
        }

        var separator = fence == "---" ? ':' : '=';
        string? title = null, lang = null;
        foreach (var line in lines[1..close])
        {
            var index = line.IndexOf(separator, StringComparison.Ordinal);
            if (index <= 0 || char.IsWhiteSpace(line[0]))
            {
                continue;
            }

            var key = line[..index].Trim();
            var value = Unquote(line[(index + 1)..].Trim());
            if (key == "title")
            {
                title = value;
            }
            else if (key == "lang")
            {
                lang = value;
            }
        }

        var body = new string('\n', close + 1) + string.Join('\n', lines[(close + 1)..]);
        return (new FrontMatter(NullIfEmpty(title), NullIfEmpty(lang)), body);
    }

    private static string Unquote(string value) =>
        value.Length >= 2 && (value[0], value[^1]) is ('"', '"') or ('\'', '\'') ? value[1..^1] : value;

    private static string? NullIfEmpty(string? value) => string.IsNullOrWhiteSpace(value) ? null : value;
}
