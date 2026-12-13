using System.Text;
using TextMateSharp.Grammars;
using TextMateSharp.Internal.Themes.Reader;
using TextMateSharp.Internal.Types;
using TextMateSharp.Registry;
using TextMateSharp.Themes;

namespace MdSharp.Rendering;

/// <summary>
/// Highlights code with TextMate grammars and the Catppuccin Latte and Mocha themes. Code is
/// tokenized once; each token gets a class for its (Latte, Mocha) style pair, and
/// <see cref="Css"/> switches between the two through <c>prefers-color-scheme</c>.
/// One instance per document, so class numbering depends only on that document.
/// </summary>
internal sealed class Highlighter
{
    private static readonly TimeSpan LineTimeout = TimeSpan.FromSeconds(2);
    private static readonly Lazy<Shared> State = new(() => new Shared());

    private readonly Dictionary<(TokenStyle Light, TokenStyle Dark), string> classes = [];

    /// <summary>Returns highlighted HTML for the inside of a <c>code</c> element, or null for an unknown language.</summary>
    public string? Highlight(string code, string language)
    {
        // The grammar registry is not thread-safe. mdsharp renders on one thread, but tests run in parallel.
        var state = State.Value;
        lock (state)
        {
            return Highlight(state, code, language);
        }
    }

    private string? Highlight(Shared state, string code, string language)
    {
        if (state.Grammar(language) is not { } grammar)
        {
            return null;
        }

        var html = new StringBuilder(code.Length * 2);
        IStateStack? stack = null;
        foreach (var line in code.Split('\n'))
        {
            var result = grammar.TokenizeLine(line, stack, LineTimeout);
            stack = result.RuleStack;
            foreach (var token in result.Tokens)
            {
                var start = Math.Min(token.StartIndex, line.Length);
                var end = Math.Min(token.EndIndex, line.Length);
                if (start >= end)
                {
                    continue;
                }

                var text = HtmlText.Escape(line[start..end]);
                var styles = (state.Light.Style(token.Scopes), state.Dark.Style(token.Scopes));
                if (styles.Item1.IsDefault && styles.Item2.IsDefault)
                {
                    html.Append(text);
                    continue;
                }

                if (!classes.TryGetValue(styles, out var name))
                {
                    name = $"hl{classes.Count}";
                    classes.Add(styles, name);
                }

                html.Append("<span class=\"").Append(name).Append("\">").Append(text).Append("</span>");
            }

            html.Append('\n');
        }

        html.Length--; // the last line's newline
        return html.ToString();
    }

    /// <summary>CSS for the classes used so far: Latte colors, then Mocha colors in dark mode.</summary>
    public string Css()
    {
        if (classes.Count == 0)
        {
            return "";
        }

        var light = new StringBuilder();
        var dark = new StringBuilder("@media (prefers-color-scheme: dark) {\n");
        foreach (var ((lightStyle, darkStyle), name) in classes)
        {
            light.Append('.').Append(name).Append(" { ").Append(lightStyle.Declarations()).Append(" }\n");
            dark.Append("  .").Append(name).Append(" { ").Append(darkStyle.Declarations()).Append(" }\n");
        }

        return light.Append(dark).Append("}\n").ToString();
    }

    private sealed class Shared
    {
        private readonly RegistryOptions grammars = new(ThemeName.Light);
        private readonly Registry registry;
        private readonly Dictionary<string, string> scopes = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, IGrammar?> loaded = new(StringComparer.OrdinalIgnoreCase);

        public Shared()
        {
            var options = new ThemeOptions(grammars, "catppuccin-latte.json");
            registry = new Registry(options);
            Light = new ThemeStyles(registry.GetTheme());
            Dark = new ThemeStyles(Theme.CreateFromRawTheme(ThemeOptions.Read("catppuccin-mocha.json"), options));

            foreach (var language in grammars.GetAvailableLanguages())
            {
                var scope = grammars.GetScopeByLanguageId(language.Id);
                if (scope is null)
                {
                    continue;
                }

                foreach (var name in (language.Aliases ?? []).Append(language.Id).Concat((language.Extensions ?? []).Select(e => e.TrimStart('.'))))
                {
                    scopes.TryAdd(name, scope);
                }
            }
        }

        public ThemeStyles Light { get; }

        public ThemeStyles Dark { get; }

        public IGrammar? Grammar(string language)
        {
            if (!loaded.TryGetValue(language, out var grammar))
            {
                grammar = scopes.TryGetValue(language, out var scope) ? registry.LoadGrammar(scope) : null;
                loaded[language] = grammar;
            }

            return grammar;
        }
    }

    /// <summary>Grammars from TextMateSharp.Grammars; the theme from an embedded Catppuccin file.</summary>
    private sealed class ThemeOptions(RegistryOptions grammars, string theme) : IRegistryOptions
    {
        public static IRawTheme Read(string name)
        {
            using var stream = typeof(ThemeOptions).Assembly.GetManifestResourceStream(name)!;
            using var reader = new StreamReader(stream);
            return ThemeReader.ReadThemeSync(reader);
        }

        public IRawTheme GetDefaultTheme() => Read(theme);

        public IRawTheme GetTheme(string scopeName) => grammars.GetTheme(scopeName);

        public IRawGrammar GetGrammar(string scopeName) => grammars.GetGrammar(scopeName);

        public ICollection<string> GetInjections(string scopeName) => grammars.GetInjections(scopeName);
    }

    private sealed class ThemeStyles
    {
        private readonly Theme theme;
        private readonly Dictionary<string, TokenStyle> cache = [];
        private readonly string? defaultColor;

        public ThemeStyles(Theme theme)
        {
            this.theme = theme;
            defaultColor = Style(["mdsharp.none"]).Color;
            cache.Clear();
        }

        public TokenStyle Style(List<string> scopes)
        {
            var key = string.Join(' ', scopes);
            if (cache.TryGetValue(key, out var style))
            {
                return style;
            }

            string? color = null;
            var fontStyle = FontStyle.NotSet;
            foreach (var rule in theme.Match(scopes))
            {
                if (color is null && rule.foreground > 0)
                {
                    color = theme.GetColor(rule.foreground);
                }

                if (fontStyle == FontStyle.NotSet && rule.fontStyle != FontStyle.NotSet)
                {
                    fontStyle = rule.fontStyle;
                }
            }

            color = color?.ToLowerInvariant();
            style = new TokenStyle(color == defaultColor ? null : color, fontStyle == FontStyle.NotSet ? FontStyle.None : fontStyle);
            cache[key] = style;
            return style;
        }
    }

    private readonly record struct TokenStyle(string? Color, FontStyle FontStyle)
    {
        public bool IsDefault => Color is null && FontStyle == FontStyle.None;

        public string Declarations()
        {
            var parts = new List<string>();
            if (Color is not null)
            {
                parts.Add($"color: {Color};");
            }

            if (FontStyle.HasFlag(FontStyle.Italic))
            {
                parts.Add("font-style: italic;");
            }

            if (FontStyle.HasFlag(FontStyle.Bold))
            {
                parts.Add("font-weight: bold;");
            }

            if (FontStyle.HasFlag(FontStyle.Underline))
            {
                parts.Add("text-decoration: underline;");
            }

            if (FontStyle.HasFlag(FontStyle.Strikethrough))
            {
                parts.Add("text-decoration: line-through;");
            }

            return string.Join(' ', parts);
        }
    }
}
