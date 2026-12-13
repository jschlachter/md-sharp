# 0001: Build md-sharp as a static Markdown-to-HTML renderer on .NET

**Status:** Accepted

## Context

md-sharp is a CLI that turns one Markdown file into one self-contained HTML file and opens it in the browser. The full specification is in [PROJECT.md](../PROJECT.md).

Constraints:

- The page needs no server, runtime JavaScript, or network access for its own assets.
- Mermaid diagrams and code highlighting are rendered during generation, not in the browser.
- The program ships as a fast-starting standalone binary: under 300 ms end to end.
- Authored content must not become executable because a file was opened locally.

## Decision

- **Platform:** .NET 11 and C#.
- **Markdown:** Markdig, with GFM, GitHub alerts, emoji shortcodes, and definition lists.
- **Diagrams:** Mermaider, a pure .NET port of beautiful-mermaid, rendering Mermaid to inline SVG.
- **Code highlighting:** TextMateSharp, with the Catppuccin Latte and Mocha themes.
- **Raw HTML:** HtmlSanitizer, with an allowlist modeled on GitHub's.
- **Publishing:** Native AOT, confirmed by the spike recorded in PROJECT.md "Publish mode": no AOT or trimming warnings, Oniguruma linked statically through `StaticLink.libonigwrap`, and a warm run of about 22 ms on macOS arm64.
- **Tests:** xUnit v3 on Microsoft.Testing.Platform.

## Alternatives

- **Simplest option: Markdig only, with no highlighting or diagrams.** Code would be plain and Mermaid fences would stay as text. Rejected because highlighted code and static diagrams are core features.
- **Jint running beautiful-mermaid and Shiki:** reuses the JS renderers directly. Rejected because it needs an embedded JS interpreter, it's slow, its AOT support is undocumented, and beautiful-mermaid covers only 6 diagram types against Mermaider's 24.
- **Shelling out to mermaid-cli:** needs Node and Chromium on the user's machine, so the program would not be self-contained.

## Consequences

- Mermaider is pre-1.0. We pin its version and accept that upgrades can change output.
- TextMateSharp brings a native dependency (Oniguruma), which is the main risk to Native AOT.
- The binary bundles TextMate grammars with mixed licenses, so they need a license audit before release.
- Startup depends on AOT, which the spike confirmed works, so the 300 ms target stands.
