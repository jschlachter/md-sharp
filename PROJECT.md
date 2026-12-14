# md-sharp

## Overview

`md-sharp` is a small standalone CLI that turns one Markdown file into one finished HTML file and opens it in the user's default browser.

```bash
mdsharp ./README.md
```

The command performs all meaningful rendering before the browser opens:

- Markdown is converted to HTML.
- GFM features are rendered.
- Code blocks are syntax-highlighted.
- Mermaid fences are converted to inline SVG.
- Product CSS and local images are embedded.
- A complete HTML document is written to disk.
- The generated `file://` URL is opened (unless `--no-open` is given).
- The process exits.

There is no HTTP server, localhost listener, background daemon, client-side Markdown parser, or client-side Mermaid renderer.

## CLI contract

### Usage

```bash
mdsharp [--no-open] <file.md>
mdsharp -h | --help
mdsharp -V | --version
```

The CLI has:

- No subcommands.
- No server mode.
- No watch mode.
- No theme, renderer, Mermaid-engine, or output-format flags.
- Exactly three flags:
  - `-h` / `--help` prints usage and exits `0`.
  - `-V` / `--version` prints the version and exits `0`.
  - `--no-open` generates the document and prints its path without opening a browser. It is for SSH sessions, CI, and scripts.

### Input

- Exactly one readable Markdown file path is required. Accepted extensions are `.md`, `.markdown`, and `.mdown`, case-insensitive.
- Input is UTF-8. A leading BOM is stripped. Invalid UTF-8 is an error that names the byte offset.
- Inputs larger than 50 MB are rejected.
- Relative paths are resolved from the current working directory.
- Symlinks are resolved before reading.

Missing files, directories, unsupported extensions, and unreadable files produce concise errors and exit code `2`.

### Output

The generated file is written atomically to a deterministic location in a per-user cache directory:

```text
<cache>/<hash>/<source-name>.html
```

`<cache>` is:

- Linux: `$XDG_CACHE_HOME/mdsharp`, or `~/.cache/mdsharp` if that is unset
- macOS: `~/Library/Caches/mdsharp`
- Windows: `%LOCALAPPDATA%\mdsharp\cache`

`<hash>` is the first 16 hex characters of the SHA-256 of the canonical source path. On a case-insensitive filesystem, a case variant of the same path gets its own entry, which is harmless.

On Unix, directories are created with mode `0700` and files with `0600`. mdsharp refuses to use a cache directory that is owned by another user or is a symlink, and exits `2`.

On each run, cache entries not modified in the last 30 days are deleted. A failure to prune is ignored.

The same source path reuses the same output location. A successful run replaces the previous generated file. The file is not deleted when the CLI exits because the browser may still be loading or reloading it.

On success, mdsharp:

1. Prints the generated HTML path.
2. Opens its `file://` URL in the browser, unless `--no-open` is given.
3. Exits with status `0`.

### Opening the browser

- If `$BROWSER` is set, it is used.
- Otherwise the OS default is used: `open` on macOS, `xdg-open` on Linux, and the shell's default handler on Windows.
- Under WSL, the file is opened through the Windows default browser, using a Windows path for the URL.
- The opener is spawned detached and mdsharp does not wait for the browser.

If the browser cannot be opened, the generated file remains valid, its path is printed with a hint to use `--no-open`, and the command exits `3`.

### Exit codes

| Code | Meaning |
|---|---|
| `0` | Document generated (and opened, unless `--no-open`) with no errors. |
| `1` | Document generated and opened, but with content errors: an invalid or unsupported Mermaid block, or a missing or rejected local image. |
| `2` | Usage or input error. Nothing was generated. |
| `3` | Document generated, but the browser could not be opened. |
| `70` | Internal error. |

When more than one applies, the highest-priority code wins, in this order: `70`, `2`, `3`, `1`.

## Output contract

A generated document must:

- Be a complete HTML5 document with doctype, language, charset, viewport, title, and body.
- Open directly through `file://` without a server.
- Contain no external mdsharp runtime assets.
- Contain no Mermaid runtime.
- Require no JavaScript for Markdown, diagrams, highlighting, or theme selection.
- Use inline CSS and `prefers-color-scheme` for automatic light/dark rendering.
- Include a strict Content Security Policy `<meta>` tag: `default-src 'none'; img-src data: https:; style-src 'unsafe-inline'`.
- Embed local images, from Markdown and from allowlisted raw HTML, as data URIs.
- Keep authored remote links and remote image URLs as remote URLs; mdsharp does not fetch arbitrary remote content.
- Rewrite relative links to local files (e.g. `./docs/guide.md`, `LICENSE`) to absolute `file://` URLs of the original files, since the output lives in the cache directory. Fragment-only links (`#section`) are left unchanged. Links to other `.md` files open the raw Markdown; mdsharp renders only one file.
- Be responsive and printable.
- Remain readable when an optional enhancement fails.

Small inline JavaScript enhancements are intentionally excluded initially. Copy buttons, theme toggles, diagram controls, and similar features are not worth adding until they demonstrate clear value.

## Features

### Markdown and GFM

[Markdig](https://github.com/xoofx/markdig) provides Markdown parsing, the Markdown syntax tree, and HTML rendering through its extension pipeline.

Supported initial syntax includes:

- Headings
- Paragraphs and line breaks
- Emphasis and strong emphasis
- Links and images
- Blockquotes
- Ordered and unordered lists
- GFM tables
- GFM task lists
- GFM strikethrough
- GFM autolinks
- GFM footnotes
- Fenced and indented code blocks
- Horizontal rules
- YAML/TOML frontmatter recognition
- Raw HTML from an allowlist (see [Security model](#security-model))

Markdig extensions beyond GFM:

- GitHub alerts (`> [!NOTE]`, `[!TIP]`, `[!IMPORTANT]`, `[!WARNING]`, `[!CAUTION]`), rendered as styled callouts
- Emoji shortcodes (`:rocket:`)
- Definition lists

Math is out of scope for the initial version.

Heading IDs are generated deterministically and deduplicated so fragment links work in the static file.

The document title is selected in this order:

1. Frontmatter `title`
2. First level-one heading, as plain text with inline markup stripped
3. Source filename without extension

The `<html lang>` value is the frontmatter `lang` if present, otherwise `en`.

Apart from `title` and `lang`, frontmatter is not treated as a configuration system in the initial version.

### Syntax highlighting

[TextMateSharp](https://github.com/danipen/TextMateSharp) renders fenced code blocks during generation, using VS Code TextMate grammars and the official Catppuccin VS Code themes (Latte and Mocha).

Initial behavior:

- Highlight common programming languages automatically.
- Preserve unknown languages as readable escaped code.
- Use coordinated light and dark themes.
- Render code tokens statically.
- Inline all required highlighting CSS.
- Emit no JavaScript.

### Mermaid diagrams

A fenced block with language `mermaid` is converted to inline SVG during generation:

````markdown
```mermaid
flowchart LR
  A[Markdown] --> B[Static HTML]
```
````

[Mermaider](https://github.com/nullean/mermaider) is the single diagram engine. It is a pure .NET port of beautiful-mermaid: synchronous, DOM-free, no JavaScript runtime, MIT-licensed, and Native AOT compatible. Diagrams are themed with Catppuccin colors through its `RenderOptions`. Mermaider is pre-1.0, so its version is pinned and upgrades are deliberate.

Every diagram type the pinned Mermaider version renders is supported (24 types at 0.19.0). Fixture tests cover the common types: flowchart, state, sequence, class, entity relationship, XY chart, pie, gantt, gitGraph, mindmap, and timeline. The remaining types get smoke tests.

There is no engine-selection flag and no silent fallback to a different renderer. When a Mermaid block is invalid or unsupported:

- The diagram is replaced in the page by a visible error block showing the diagnostic and the original source.
- The diagnostic, identifying the source block by line number, is printed to stderr.
- The rest of the document is generated and opened normally.
- The command exits `1`.

Each diagram SVG has `role="img"` and an accessible name from the diagram's `accTitle` and `accDescr`, falling back to the diagram type (e.g. "Flowchart diagram").

### Presentation

The HTML shell provides:

- Readable system-font typography
- A constrained, responsive content width
- Automatic light/dark colors through CSS media queries
- Accessible contrast and focus styles
- Styled headings, lists, quotes, tables, tasks, footnotes, code, and diagrams
- Horizontally scrollable wide tables and code blocks
- Responsive SVG diagrams
- Print styles that remove decorative chrome and avoid clipped content

The initial product does not include a table of contents, navigation sidebar, toolbar, settings UI, or custom theme system.

Use the [Catppuccin](https://catppuccin.com/) palette as the color scheme: Latte for light mode and Mocha for dark mode. Code highlighting uses the matching Catppuccin flavors.

### Images and assets

- Relative local image paths are resolved against the Markdown file's directory.
- Local images are read during generation and embedded as typed base64 data URIs. This applies to Markdown images and to allowlisted raw HTML `<img src>` and `<source srcset>`.
- Any local path is allowed, including `../` and absolute paths. Only files with a supported image extension (PNG, JPEG, GIF, WebP, SVG) and a matching file signature are embedded, each at most 10 MB. Anything else is rejected (see the next point).
- A missing or rejected local image works like a Mermaid error: the image is replaced by a visible placeholder showing its alt text and path, a source-aware diagnostic is printed to stderr, the document is still generated and opened, and the command exits `1`.
- Path resolution is canonicalized and tested for traversal and symlink edge cases.
- Remote images remain remote and are never fetched implicitly.
- Product CSS is compiled into the executable and inlined into each generated document.

## Security model

The source file may contain content that should not become executable merely because it was opened locally.

Initial policy:

- Raw HTML from Markdown is sanitized with [HtmlSanitizer](https://github.com/mganss/HtmlSanitizer) against an allowlist modeled on GitHub's (e.g. `details`, `summary`, `br`, `img`, `picture`, `source`, `kbd`, `sub`, `sup`, `div`/`p` with `align`). Disallowed tags and attributes are stripped and never passed through verbatim.
- Dangerous link and image protocols such as `javascript:` are rejected.
- Generated text and attributes are HTML/XML escaped.
- Mermaid source is rendered by the trusted static renderer, whose SVG text output is escaped.
- Generated SVG must not contain scripts, event-handler attributes, external resource loads, or unsafe links.
- Every page carries the strict CSP described in the [Output contract](#output-contract), so the browser blocks scripts even if the sanitizer misses something.
- Remote images are not fetched by mdsharp but do load in the browser when the page opens, as on GitHub. This means a document can include tracking pixels; this is accepted and documented for users. The CSP allows only `https:` remote images, so plain `http:` images are blocked.
- No `eval`, dynamic remote modules, CDN scripts, or runtime Markdown rendering are used.
- File reads are limited to the requested Markdown file and explicitly referenced local images, which must pass the extension, signature, and size checks.

Security transforms run before trusted code-highlighting and diagram-generation plugins so generated markup is not accidentally stripped while authored unsafe markup is not accidentally trusted.

Every security defect receives a permanent regression test.

## Processing pipeline

```text
CLI argument
  → canonicalize and validate source path
  → read UTF-8 Markdown
  → Markdig parse to MarkdownDocument
  → source-level safety and document transforms
  → sanitize links, images, and authored raw HTML (allowlist)
  → rewrite relative local links to absolute file:// URLs
  → render Mermaid fences to trusted inline SVG
  → render remaining code fences with the syntax highlighter
  → generate heading IDs and document metadata
  → embed local image assets
  → render HTML fragment
  → place fragment in the inline-styled HTML shell
  → validate final-document invariants
  → atomically write cached HTML file
  → open file URL
  → exit
```

Plugin order is part of the output and security contract and must be covered by integration tests.

## Technology stack and decisions

### C# / .NET

C# and .NET are used for:

- Automated testing during development
- Standalone executable publishing (Native AOT; see [Publish mode](#publish-mode))
- File I/O
- Hashing and per-user cache-directory handling
- Process spawning for the default browser

### Markdig

Markdig is a fast, powerful, [CommonMark](https://commonmark.org/) compliant, extensible Markdown processor for .NET.

### TextMateSharp

Syntax highlighting. Chosen for its VS Code grammar coverage and because Catppuccin ships official VS Code themes. It depends on the native Oniguruma regex library through Onigwrap; Native AOT needs the static `StaticLink.libonigwrap` package.

### Mermaider

Mermaid-to-SVG rendering in pure .NET, with no JavaScript engine. Chosen over running beautiful-mermaid in Jint because it needs no JS runtime, is documented as Native AOT compatible, and covers far more diagram types.

### Publish mode

Native AOT is the target, for fast startup and a small single binary.

The first implementation task is an AOT spike: publish a `PublishAot=true` build that uses Markdig, Mermaider, and TextMateSharp on macOS arm64, run it, and confirm there are no AOT or trimming warnings and that highlighting works. HtmlSanitizer is included in the spike because it depends on AngleSharp. If TextMateSharp's native dependency cannot be made to work under AOT, fall back to a self-contained single-file publish and record why here.

**Spike result (2026-12-12): Native AOT confirmed.** A `PublishAot=true` console app using Markdig 1.6.0, Mermaider 0.19.0, TextMateSharp 3.0.1 with TextMateSharp.Grammars 3.0.1, StaticLink.libonigwrap 1.0.11.3 and HtmlSanitizer 11.0.88 published for `osx-arm64` on the .NET 11.0.100 SDK with zero AOT or trimming (`IL`) warnings. The binary (25 MB) statically links Oniguruma and depends only on system libraries. Its output had Catppuccin Mocha token colors, an inline `<svg>`, a preserved `<details>`, and no `<script>`.

Timings with `hyperfine -N` on an Apple Silicon Mac rendering a small document with one C# block and one flowchart:

- Cold (first run of a freshly copied binary, including the macOS first-execution check): 246 ms.
- Warm (mean of 30 runs after 5 warmups): 22.4 ms ± 0.7 ms.

### Target framework

.NET 11.

### HtmlSanitizer

Allowlist sanitizing of authored raw HTML, so GitHub-style READMEs render as they do on GitHub without passing through executable markup. Its AOT compatibility is checked in the AOT spike.

### Testing

xUnit v3 on Microsoft.Testing.Platform, with Microsoft.Testing.Extensions.CodeCoverage for coverage.

## Testing strategy

All automated tests use xUnit v3 on Microsoft.Testing.Platform (MTP). Tests must be fast enough for normal local development while exercising the real parser and renderers wherever practical.

### Testing principles

- Prefer behavior and invariant assertions over large brittle snapshots.
- Mock only true system boundaries such as browser launching.
- Keep a small number of carefully reviewed golden fixtures for representative complete documents.
- Assert both positive behavior and meaningful absence: no Mermaid runtime, no external product assets, no unsafe protocols, no executable raw HTML.
- Test failures and diagnostics as first-class product behavior.
- Every fixed bug adds a regression test that would have caught it.
- Coverage is collected with Microsoft.Testing.Extensions.CodeCoverage (Cobertura output) and monitored, but line coverage never substitutes for boundary and integration tests.

### Unit tests

Focused tests cover logic with meaningful branching:

- CLI argument validation
- Canonical input and output path calculation (per-OS cache directory, SHA-256 key)
- Title selection
- Heading slug generation and collision handling
- URL protocol policy
- MIME detection and data-URI generation
- Local asset path resolution
- HTML attribute/text escaping
- Browser opener command selection (`$BROWSER`, macOS, Linux, Windows, WSL)
- Atomic output replacement
- Cache pruning of entries older than 30 days
- Diagnostic formatting

### Pipeline integration tests

Fixture-based tests run the actual generation pipeline and verify:

- Core CommonMark rendering
- GFM tables, tasks, strikethrough, autolinks, and footnotes
- GitHub alerts, emoji shortcodes, and definition lists
- Allowlisted raw HTML (`details`, `picture`, `kbd`, etc.) preserved and disallowed markup stripped
- Heading IDs and duplicate headings
- Frontmatter exclusion from visible output
- Known-language syntax highlighting
- Unknown-language readable fallback
- Mermaid conversion to inline SVG
- Fixtures for the common Mermaid types and smoke tests for the rest
- Invalid and unsupported Mermaid: visible error block, rest of document intact, stderr diagnostic
- Diagram accessible names from `accTitle`/`accDescr` and the fallback
- Image extension, signature, and 10 MB limit checks
- `.markdown`/`.mdown` and uppercase extensions, BOM stripping, invalid UTF-8, and the 50 MB limit
- Local PNG, JPEG, GIF, WebP, and SVG embedding
- Paths containing spaces and Unicode
- Missing and rejected images: visible placeholder, rest of document intact, stderr diagnostic
- Relative nested asset paths
- Local images in raw HTML `<img>` and `<picture>`
- Relative links rewritten to absolute `file://` URLs, with fragments preserved
- Title from frontmatter, H1 with inline markup, and filename fallback
- `lang` from frontmatter and the `en` default
- Light/dark CSS presence
- Print CSS presence
- Deterministic output for identical input

### Security tests

Adversarial fixtures verify that generated files do not contain executable content from:

- Raw `<script>` blocks
- Inline event handlers
- `javascript:` and mixed-case/encoded protocol variants
- Malicious image URLs
- SVG/script injection through Mermaid labels
- HTML-breaking code fence content
- Attribute-breaking titles and alt text
- Path traversal and symlink escapes
- Non-image files disguised as images (extension and signature mismatch), and oversized images
- Disallowed tags and attributes in otherwise allowlisted raw HTML (e.g. `<img onerror>`, `<details ontoggle>`)
- Unexpected external scripts, stylesheets, fonts, or module imports

### Complete-document contract tests

Representative documents are generated and checked for:

- HTML5 doctype and required metadata
- Strict CSP `<meta>` tag present
- Correct title and language
- One valid document root
- Inline product styles
- No mdsharp external assets
- No Mermaid runtime
- No required runtime JavaScript
- Valid embedded image data URIs
- Responsive diagram and table classes
- Stable, reviewed output structure

Only compact, stable portions of complete output are snapshot-tested. Volatile highlighter or SVG implementation details are checked semantically instead.

### CLI integration tests

Tests spawn the CLI in isolated temporary directories and assert:

- Successful generation from a relative and absolute path
- Printed output path
- Browser-opener invocation with the generated file URL
- Every exit code (`0`, `1`, `2`, `3`, `70`) and its priority
- `--help`, `--version`, and `--no-open`
- `$BROWSER` honored, and the OS default used otherwise
- Concise stderr diagnostics
- No browser opened after a usage or input error (exit `2`)
- Existing cached output is replaced atomically
- Cache directories are `0700` and files `0600` on Unix
- A cache directory owned by another user, or that is a symlink, is refused
- Paths with spaces, Unicode, and symlinks
- No lingering process, listener, or server port

### Compiled executable smoke tests

The release artifact itself is tested, not just source execution:

1. Build the standalone executable.
2. Run it against a representative fixture.
3. Verify successful startup of the Mermaid engine and syntax highlighter.
4. Verify generated GFM, highlighted code, and Mermaid SVG.
5. Verify the browser opener was intercepted.
6. Verify the process exits and leaves no child process or listener.

Native CI runners should smoke-test their own platform artifacts. Cross-compilation success alone is insufficient evidence that the published executable runs.

### Optional browser validation

- The document loads without network requests for mdsharp assets.
- Static SVG diagrams are present and visible.
- Highlighted code is visible.
- No runtime rendering is needed.
- The layout does not overflow at representative viewport widths.

This complements generation tests; it does not introduce a browser requirement for normal unit tests.

## Quality gates

A change is ready when:

- `dotnet test` passes.
- `dotnet build` passes with warnings treated as errors.
- `dotnet format --verify-no-changes` and analyzers pass.
- Relevant source, pipeline, security, CLI, and regression tests exist.
- The generated document contract still passes.
- A compiled executable smoke test passes for release-affecting changes.
- No server or listener has been introduced.
- For a release, the performance benchmark passes locally: under 300 ms and no more than 20% above the baseline (see [Performance](#performance)).
- No new CLI flag, dependency, or runtime script exists without a concrete user-facing justification.

## Performance

Benchmark document: a typical README of about 500 lines with several code blocks and two Mermaid diagrams.

Target: under 300 ms from process start until the browser opener is spawned, on a warm run of the macOS arm64 release binary.

Before tagging a release, run `build/bench.sh` against the macOS arm64 release binary on a local Apple Silicon Mac. It fails above the 300 ms budget, or on a regression of more than 20% from the baseline in `build/bench-baseline.txt`, which was measured on the same kind of machine.

CI (on Linux x64) and the release workflow (on macOS arm64) run the benchmark with `--report-only`: they record the result in the job summary but do not fail on it. Shared runners are too noisy for either check; the same commit measured 281 ms and 423 ms on two Linux runs, and 423–459 ms on macOS runners.

## Supported releases

Initial release targets should be limited to platforms we can test natively:

- macOS arm64
- Linux x64 when a native runner is available
- Linux arm64 when a native runner is available
- Windows x64 when a native runner is available
- Windows arm64 when a native runner is available

Additional architectures are added only with native compiled-artifact test coverage.

Intel Macs (macOS x64) are not supported: the platform is being retired, and its release build failed to link.

### Distribution

Releases are published as GitHub Releases: one prebuilt binary per platform, with SHA-256 checksums. Package managers (Homebrew, winget) may be added later.

### Signing

Code signing is deferred to a later iteration ([ADR 0002](adrs/0002-release-code-signing.md)). Initial releases are unsigned, and their release notes explain how to run them on macOS (remove the quarantine attribute) and Windows (accept the SmartScreen prompt).

When ADR 0002 is implemented:

- macOS release binaries are signed and notarized.
- Windows release binaries are code-signed with Azure Trusted Signing.

## License

md-sharp is released under the MIT License.

Each release must include third-party notices for bundled dependencies: Markdig, Mermaider, TextMateSharp, Onigwrap/Oniguruma, HtmlSanitizer/AngleSharp, and the Catppuccin themes. The TextMate grammars bundled for highlighting have mixed licenses. Before the first release, they must be audited, and any grammar whose license is incompatible with MIT redistribution is excluded. The audit for TextMateSharp.Grammars 3.0.1 is recorded in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md): every bundled grammar is under MIT, BSD-3-Clause, Apache-2.0, or the permissive TextMate Bundle License, so none is excluded.

## Non-goals

The initial project is not:

- A Markdown editor
- A live preview server
- A file watcher
- A static-site generator
- A documentation website framework
- A multi-file navigator
- A browser extension
- A PDF generator
- An MDX runtime
- A plugin marketplace
- A configurable theme engine
- A complete implementation of every Mermaid diagram family
- A wrapper around dozens of renderer flags

## Definition of done for the initial product

The initial product is complete when a user can run:

```bash
mdsharp ./README.md
```

and receive a safe, self-contained HTML file, styled as described under Presentation, that:

- Opens directly through `file://`.
- Correctly renders the documented Markdown and GFM features.
- Contains statically highlighted code.
- Contains static SVG for every valid Mermaid fence, and a visible error block for any invalid one.
- Embeds local images.
- Works in light, dark, responsive, and print contexts.
- Requires no server and no rendering-time JavaScript.
- Is generated by a standalone executable that exits immediately after opening it.
- Is protected by comprehensive unit, pipeline, security, CLI, and compiled-artifact tests.

## Key references

- [markdig docs](https://xoofx.github.io/markdig/docs/)
- [markdig repo](https://github.com/xoofx/markdig)
- [Microsoft Testing Platform (MTP) overview](https://learn.microsoft.com/en-us/dotnet/core/testing/microsoft-testing-platform-intro)
- [Mermaider](https://github.com/nullean/mermaider) ([docs](https://mermaider.nullean.net))
- [TextMateSharp](https://github.com/danipen/TextMateSharp)
- [StaticLink.libonigwrap](https://www.nuget.org/packages/StaticLink.libonigwrap) (static Oniguruma for Native AOT)
- [HtmlSanitizer](https://github.com/mganss/HtmlSanitizer)
- [Catppuccin](https://catppuccin.com/)
