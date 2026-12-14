# Plan for 0001: Build md-sharp as a static Markdown-to-HTML renderer on .NET

**Status:** Implemented; GitHub-only verification pending (see tasks 2, 10, 11)

## Goal

Deliver the initial product described in [PROJECT.md](../PROJECT.md): running `mdsharp ./README.md` produces a safe, self-contained HTML file and opens it in the browser. The product is done when PROJECT.md's "Definition of done" holds, on release binaries for every platform with a native CI runner.

**Out of scope:**

- everything under PROJECT.md "Non-goals"
- the optional browser validation
- package managers (Homebrew, winget)
- code signing and notarization, deferred to [ADR 0002](0002-release-code-signing.md); initial releases are unsigned

**GitHub Actions:** the project has no GitHub repository yet. Workflows are written in this plan and checked locally where possible (`actionlint`, and running the scripts they call). Running them on GitHub is verified once the repository exists.

## Approach

Each phase delivers one working, tested slice. The CLI runs end to end from phase 4 onward, and later phases make its output richer. Every phase must also pass the PROJECT.md quality gates:

- `dotnet build` with warnings as errors
- `dotnet test`
- `dotnet format --verify-no-changes`

Layout:

```text
global.json, Directory.Build.props, .editorconfig, LICENSE, THIRD-PARTY-NOTICES.md
src/MdSharp/                 the executable
  Cli/                       argument parsing, input validation, exit codes, diagnostics
  Output/                    cache location, hashing, atomic write, pruning
  Browser/                   opener selection and launch
  Rendering/                 Markdig pipeline, sanitizing, links, images, highlighting, Mermaid, HTML shell
  Assets/                    product CSS, Catppuccin highlighting themes (embedded resources)
tests/MdSharp.Tests/         xUnit v3 on MTP: unit, pipeline, security, contract, and CLI tests
tests/fixtures/              Markdown, image, and adversarial fixtures
.github/workflows/           CI, release
```

**Testing the browser opener:** mdsharp honors `$BROWSER`, so CLI tests set `$BROWSER` to a small stub script that records the URL it receives. Tests never open a real browser and need no mocking framework.

## Tasks

### 1. Native AOT spike

**What:** Build a throwaway console app in `spike/aot/` that references Markdig, Mermaider (pinned), TextMateSharp, `StaticLink.libonigwrap`, and HtmlSanitizer. It should:

- render a Markdown string containing a fenced C# block and a Mermaid flowchart
- highlight the code block with the Catppuccin Mocha theme
- sanitize some raw HTML that includes `<details>` and `<script>`

Publish it with `PublishAot=true` for `osx-arm64`.

**Verify:**

- `dotnet publish -c Release -r osx-arm64` reports zero AOT and trimming warnings.
- The published binary runs and its output contains highlighted token spans, an `<svg>`, `<details>`, and no `<script>`.
- Time from start to exit, measured with `hyperfine`.

**Done when:**

- The result and the cold and warm timings are recorded under "Publish mode" in PROJECT.md: either Native AOT is confirmed, or it fails and the doc says single-file is used and why.
- ADR 0001's publishing decision is updated to match the result.
- `spike/` is deleted.

- [x] Done

### 2. Solution scaffold and CI

**What:**

- Add `global.json` (.NET 11 SDK) and the `src/MdSharp` and `tests/MdSharp.Tests` projects. The test project uses xUnit v3 with `UseMicrosoftTestingPlatformRunner` and Microsoft.Testing.Extensions.CodeCoverage.
- Add `Directory.Build.props` with nullable reference types, `TreatWarningsAsErrors`, analyzers, `IsAotCompatible`, and `PublishAot`. Use the single-file settings instead if the spike failed.
- Add `.editorconfig` and an MIT `LICENSE`.
- Add a CI workflow on `macos-latest` (arm64) that runs build, format check, and tests with coverage.
- Add one placeholder test.

**Verify:**

- All three quality-gate commands pass locally, and a coverage file in Cobertura format is produced.
- `actionlint` passes on the workflow.

**Done when:**

- The quality gates pass locally on a clean clone, and a deliberately introduced warning or formatting error fails them.
- The workflow passes `actionlint`. Once the GitHub repository exists, CI is green on the first push.

- [x] Done

### 3. CLI contract and input validation

**What:** Implement the `Cli/` folder:

- **Argument parsing:**
  - `<file>`, `--no-open`, `-h/--help`, `-V/--version`
  - The version comes from the assembly's informational version.
- **Input rules:**
  - `.md`, `.markdown`, `.mdown`, case-insensitive
  - relative paths resolved against the working directory
  - symlinks resolved
  - a 50 MB limit
  - a UTF-8 BOM is stripped
  - invalid UTF-8 is reported with its byte offset
- **Exit codes:** `0`, `1`, `2`, `3`, `70`, with priority 70 > 2 > 3 > 1. Any unhandled exception becomes `70` with a one-line message.
- **Diagnostic format:** concise one-line messages on stderr, giving the source file and line where known.

**Verify:** Unit tests for:

- each flag, unknown flags, and missing or extra arguments
- each accepted and rejected extension
- a missing file, a directory, and an unreadable file
- BOM stripping, invalid UTF-8 with its offset, and the 50 MB limit
- exit-code priority
- diagnostic formatting

**Done when:**

- Every input rule in PROJECT.md "CLI contract / Input" has a passing test.
- `mdsharp --help` and `mdsharp --version` work from `dotnet run`.

- [x] Done

### 4. Output cache and browser opening (first end-to-end slice)

**What:**

- **`Output/`:**
  - the per-OS cache directory
  - the key: SHA-256 of the canonical source path, first 16 hex characters
  - on Unix, `0700` directories and `0600` files
  - refuse a cache directory that's a symlink or owned by another user (exit `2`)
  - atomic write: temp file in the same directory, then rename
  - prune entries older than 30 days, ignoring prune failures
- **`Browser/`:**
  - use `$BROWSER` if set
  - otherwise `open`, `xdg-open`, or the Windows default handler
  - under WSL, use a Windows path through the Windows default browser
  - spawn the opener detached
  - if opening fails, print the path with a `--no-open` hint and exit `3`
- **Minimal renderer:** plain Markdig HTML inside a bare HTML shell, so the CLI works end to end now.

**Verify:**

- Unit tests:
  - cache path for each OS and the hash key
  - permissions
  - refusing a symlinked or foreign-owned directory
  - atomic replacement
  - pruning with old and new entries, and a pruning failure
  - opener command selection for `$BROWSER`, macOS, Linux, Windows, and WSL
- CLI tests: spawn the built CLI in a temp directory with a temp `XDG_CACHE_HOME`/`HOME` and the `$BROWSER` stub, then assert:
  - generation from relative and absolute paths
  - the printed path
  - the stub received the `file://` URL
  - `--no-open` doesn't call the stub
  - a failing stub gives exit `3`
  - a rerun replaces the file at the same path
  - paths with spaces, Unicode, and symlinks work
  - the stub isn't called after an input error (exit `2`)
  - no child process or listening port remains
- Manual check: `dotnet run -- PROJECT.md` opens in the default browser.

**Done when:**

- The PROJECT.md "Output", "Opening the browser", and "Exit codes" sections are all covered by passing tests.
- The manual check works on macOS.

- [x] Done

### 5. Markdown features and the HTML shell

**What:**

- **Markdig pipeline:**
  - GFM: tables, task lists, strikethrough, autolinks, footnotes
  - GitHub alerts, emoji shortcodes, definition lists
  - YAML/TOML frontmatter, read for `title` and `lang` but not shown in the page
  - deterministic, deduplicated heading IDs
- **Title:** frontmatter `title`, then the first H1 as plain text, then the filename.
- **`lang`:** frontmatter `lang`, otherwise `en`.
- **Full HTML shell:**
  - doctype, `lang`, charset, viewport, and title
  - the strict CSP `<meta>` tag
  - inline product CSS (an embedded resource) using the Catppuccin Latte and Mocha palettes through `prefers-color-scheme`
  - responsive width, scrollable tables, focus styles, styled alerts and footnotes, and print styles

**Verify:**

- Pipeline fixture tests for every syntax item in PROJECT.md "Markdown and GFM".
- Heading IDs, including duplicates.
- Frontmatter is excluded from the page.
- Every title and `lang` case.
- Deterministic output: two runs produce identical bytes.
- Contract tests:
  - doctype and required metadata
  - CSP present
  - exactly one root
  - inline styles
  - light/dark CSS and print CSS present
  - no `<script>` and no external assets
- Manual check: a fixture README looks right in light mode, dark mode, a narrow window, and print preview.

**Done when:** PROJECT.md "Markdown and GFM", "Presentation", and "Output contract" are covered by passing tests, apart from images, links, code, and diagrams, which later phases cover.

- [x] Done

### 6. Sanitizing and the security baseline

**What:**

- Sanitize authored raw HTML with HtmlSanitizer, using a GitHub-style allowlist: `details`, `summary`, `br`, `img`, `picture`, `source`, `kbd`, `sub`, `sup`, and `div`/`p` with `align`.
- Link and image URL protocol policy: allow `http`, `https`, `mailto`, relative paths, and fragments. Reject `javascript:`, `data:` (except the ones we generate), `vbscript:`, and others, including mixed-case and encoded variants.
- Escape all generated text and attributes.
- Sanitizing runs before highlighting and Mermaid, which come in later phases.

**Verify:** The security tests from PROJECT.md "Security tests" that apply so far:

- `<script>` blocks and inline event handlers
- `javascript:` and its mixed-case and encoded variants
- malicious image URLs
- HTML-breaking code fence content
- attribute-breaking titles and alt text
- disallowed attributes on allowlisted tags (`<img onerror>`, `<details ontoggle>`)
- no external scripts, stylesheets, fonts, or modules

Also a pipeline test that allowlisted HTML survives and disallowed markup is removed, and unit tests for the URL policy and escaping.

**Done when:**

- Every adversarial fixture produces output with no executable content.
- A test pins the order of the pipeline stages.

- [x] Done

### 7. Local images and relative links

**What:**

- **Image embedding:**
  - resolve local images in Markdown and in raw HTML `<img src>` and `<source srcset>` against the source file's directory, allowing `../` and absolute paths
  - check the extension and the file signature (PNG, JPEG, GIF, WebP, SVG) and the 10 MB limit
  - embed as typed base64 data URIs
  - leave remote images unchanged
- **Image failures:** replace a missing or rejected image with a visible placeholder showing its alt text and path, print a diagnostic, and exit `1`.
- **Relative links:** rewrite links to local files as absolute `file://` URLs, with correct escaping on Windows and WSL. Leave fragment-only links unchanged.

**Verify:**

- Pipeline tests:
  - embedding each supported format
  - nested relative paths
  - paths with spaces and Unicode
  - images in raw HTML
  - a missing image and a disguised non-image become placeholders and the rest of the page is intact
  - the 10 MB limit
  - remote images left unchanged
  - link rewriting with fragments kept
- Security tests: path traversal and symlink escapes still pass the image checks or are rejected.
- CLI test: a missing image gives exit `1` and the stub browser is still called.
- Contract test: embedded data URIs are valid.

**Done when:** PROJECT.md "Images and assets" and the link rule in "Output contract" are covered by passing tests.

- [x] Done

### 8. Syntax highlighting

**What:**

- Highlight fenced code with TextMateSharp and the bundled grammars.
- Load the Catppuccin Latte and Mocha VS Code theme JSON from embedded resources.
- Tokenize once and give each token a class for its (Latte, Mocha) color pair. Emit CSS that switches between the two through `prefers-color-scheme`.
- Leave code in unknown languages plain and escaped.
- Emit no JavaScript.

**Verify:**

- Pipeline tests:
  - known languages (C#, JS, Python, Bash, JSON) produce token spans
  - an unknown language stays plain, readable, and escaped
  - highlighting CSS is inline
  - a code block can't break out of its markup
- Contract tests check behavior, not exact snapshots of token output.
- Manual check: code looks right in light and dark mode.
- Measure generation time against the benchmark document to catch grammar-loading cost early.

**Done when:** PROJECT.md "Syntax highlighting" is covered by passing tests, and the benchmark document still renders well within the 300 ms budget on a debug build.

**Result:** On a debug (JIT) build the benchmark document takes about 500 ms, almost all of it JIT compilation (a one-line document already takes 150 ms), so it says little about the budget. The benchmark document was therefore added in this phase and measured on the Native AOT release binary instead: 187 ms warm on macOS arm64 before Mermaid was added. Each grammar costs time the first time a document uses it (the shell grammar alone is about 65 ms).

- [x] Done

### 9. Mermaid diagrams

**What:**

- Render `mermaid` fences with Mermaider (pinned), using Catppuccin colors through `RenderOptions`. Its CSS custom properties switch between Latte and Mocha through `prefers-color-scheme`.
- Wrap each diagram in a responsive container with `role="img"` and an accessible name from `accTitle`/`accDescr`, falling back to "<Type> diagram".
- **Invalid or unsupported diagrams:** show a visible error block with the diagnostic and the source, print a stderr diagnostic with the line number, and exit `1`.
- Run every SVG through checks that reject scripts, event handlers, external resource loads, and unsafe links.

**Verify:**

- Pipeline fixture tests for the 11 common types: flowchart, state, sequence, class, ER, XY, pie, gantt, gitGraph, mindmap, timeline.
- A smoke test that renders every other type the pinned version supports.
- Invalid and unsupported diagrams produce an error block, the rest of the document stays intact, and a diagnostic is printed.
- Accessible names, including the fallback.
- Security test: script and SVG injection through diagram labels.
- Contract test: no Mermaid runtime in the output.
- Manual check: diagrams look right in light and dark mode and at narrow widths.

**Done when:** PROJECT.md "Mermaid diagrams" is covered by passing tests.

**Deviation:** Mermaider 0.19.0's sanitizer drops `var(...)` color values from `RenderOptions`, so CSS variables can't be passed in. Diagrams are instead rendered with distinct Catppuccin Latte hex colors, and each exact Latte hex in the generated SVG is then replaced with the matching palette variable (`#1e66f5` becomes `var(--blue)`), which the product CSS switches to Mocha in dark mode. Shades that Mermaider computes itself (a few gradient stops and derived line colors) stay Latte-based, which is barely visible. Mermaider already emits `role="img"`, `<title>` and `<desc>` from `accTitle`/`accDescr`; mdsharp adds `role="img"` and the "<Type> diagram" fallback name when they are missing.

**Bug found and fixed:** slot tokens were not terminated, so the token for code block 1 was a prefix of the one for block 10, and documents with 11 or more code blocks got the wrong content in some slots. Covered by a regression test.

- [x] Done

### 10. Release builds, smoke tests, and performance gate

**What:**

- **Release workflow:** on tag, run a matrix on native runners for each available target: macOS arm64, macOS x64, Linux x64, Linux arm64, Windows x64, Windows arm64.
- Each job publishes its release binary, then runs the compiled-executable smoke test (PROJECT.md steps 1–6) on that platform, using the `$BROWSER` stub.
- **Benchmark document:** add a fixture of about 500 lines with several code blocks and two Mermaid diagrams.
- **Benchmark job (macOS arm64):** time the warm run from start until the opener is spawned, with `hyperfine` against the release binary. Fail above 300 ms, or on a regression of more than 20% from the baseline stored in the repo.
- Publish binaries and SHA-256 checksums to GitHub Releases.

Keep the smoke test and benchmark in scripts (`build/smoke.sh`, `build/bench.sh`, and a PowerShell equivalent of the smoke test for Windows) that the workflow calls, so they can run locally.

**Verify:**

- Locally on macOS arm64: publish the release binary, then run the smoke script and the benchmark script, which pass.
- Making the benchmark artificially slower fails the benchmark script.
- `actionlint` passes on the release workflow.
- Once the GitHub repository exists: a test tag produces a draft release with a binary and checksum for every target in the matrix, with every smoke test passing.

**Done when:** the smoke and benchmark scripts pass locally and the release workflow passes `actionlint`. The draft release is confirmed on GitHub once the repository exists.

**Result:** `build/smoke.sh`, `build/smoke.ps1` (run locally under PowerShell 7 on macOS), and `build/bench.sh` pass against the local osx-arm64 release binary. The benchmark measures 176–180 ms warm. Wrapping the binary in a 60 ms delay fails the 20% regression check, and a 150 ms delay also fails the 300 ms budget. Both workflows pass `actionlint` with shellcheck. The release matrix uses the runner labels `macos-latest`, `macos-15-intel`, `ubuntu-24.04`, `ubuntu-24.04-arm`, `windows-latest` and `windows-11-arm`. CI (`ci.yml`) also publishes and smoke-tests the osx-arm64 binary on every push and pull request, and checks it against the 300 ms budget only (`--budget-only`). After review, the 20% regression check stays in the release workflow, because shared macOS runners are too noisy for it on every pull request.

**Still to verify on GitHub:**
- The baseline in `build/bench-baseline.txt` (176 ms) was measured on a local Apple Silicon Mac. After the first CI run, reset it from the `macos-latest` runner with `build/bench.sh <binary> --update-baseline`, or the 20% check compares different hardware.
- The Windows smoke stub is a `.cmd` file that mdsharp launches directly; it could only be checked on a Windows runner.

- [x] Done

### 11. Third-party notices and first release

**What:**

- Audit the bundled TextMate grammars and exclude any whose license is incompatible with MIT redistribution.
- Write `THIRD-PARTY-NOTICES.md` covering Markdig, Mermaider, TextMateSharp, Onigwrap/Oniguruma, HtmlSanitizer/AngleSharp, Catppuccin, and the grammars, and include it in each release.
- Release notes explain that binaries are unsigned and how to run them: on macOS, remove the quarantine attribute with `xattr -d com.apple.quarantine mdsharp`; on Windows, accept the SmartScreen prompt.

**Verify:**

- The grammar audit result is recorded in the notices file.
- Each release artifact includes `THIRD-PARTY-NOTICES.md` and `LICENSE`.
- The downloaded macOS binary runs after following the release-notes instructions.

**Done when:**

- The PROJECT.md "Definition of done" checklist holds on the downloaded release binaries.
- The first non-draft release (`v0.1.0`) is published, unsigned.

**Result:**
- `THIRD-PARTY-NOTICES.md` lists every package compiled into the binary (including the transitive AngleSharp, AngleSharp.Css, GregsEx, Sugiyama, Onigwrap and Microsoft.Extensions.ObjectPool, and the .NET runtime) and records the grammar audit. All 51 grammars in TextMateSharp.Grammars 3.0.1 are permissively licensed (MIT, BSD-3-Clause, Apache-2.0, TextMate Bundle License), so none is excluded.
- The draft release notes are in `docs/release-notes/v0.1.0.md`. The release workflow uses them as the body of the draft release for the matching tag.
- Locally, the osx-arm64 archive built with the workflow's publish and package commands contains `mdsharp`, `LICENSE` and `THIRD-PARTY-NOTICES.md`, and passes its `SHA256SUMS` check. After it was given a browser-style quarantine attribute, extracted, and had `xattr -d com.apple.quarantine mdsharp` run before its first launch, it runs and passes `build/smoke.sh`. A copy launched while still quarantined is blocked by Gatekeeper and stays blocked after the attribute is removed, so the release notes tell users to re-extract in that case.

**Not done here, by instruction:** tagging and publishing `v0.1.0`, and confirming the Definition of done on binaries downloaded from GitHub, wait until the GitHub repository exists.

- [x] Done

## Open questions

None.

## Review

One independent review round (2026-12-12), settled with no open disagreements:

- The opener's stdio were pipes to mdsharp, so a browser it started got EPIPE or SIGPIPE after mdsharp exited. On Unix every opener now runs through `/bin/sh` with stdio on `/dev/null` (`b323161`). On Windows a `$BROWSER` started directly still gets pipes, accepted because the alternative would let the browser hold mdsharp's stdout.
- A NUL in a local path crashed the render with exit 70; a Windows drive path was silently stripped as URL scheme `c`. Both now degrade: a placeholder and exit 1 for images, a kept or `file://` href for links (`9ec403f`).
- The per-change CI benchmark compared against a local-Mac baseline. CI now checks only the 300 ms budget; the 20% regression check runs in the release workflow (`c3eb1b6`).

Follow-up (2026-12-13): CI moved to Linux runners for speed and cost. Shared runners then failed the 300 ms budget on unchanged code (281–459 ms across runs), so CI and the release workflow now only report the benchmark (`--report-only`), and both checks run locally on an Apple Silicon Mac before a release.

Follow-up (2026-12-13): macOS x64 was dropped from the release matrix. Intel Macs are being retired, and the `macos-15-intel` build failed at the Native AOT link step.
