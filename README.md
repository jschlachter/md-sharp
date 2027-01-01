# md-sharp
 
[![CI](https://github.com/jschlachter/md-sharp/actions/workflows/ci.yml/badge.svg)](https://github.com/jschlachter/md-sharp/actions/workflows/ci.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)
 
Turn a Markdown file into one self-contained HTML page, and open it in your browser.
 
```bash
mdsharp ./README.md
```
 
There is no server to start or stop, and the page needs no JavaScript. `mdsharp` renders the file, opens the result and exits.
 
## Features
 
- **GitHub-style Markdown:** tables, task lists, footnotes, alerts, strikethrough, autolinks and emoji shortcodes.
- **Mermaid diagrams:** rendered to inline SVG when the page is generated, with no Mermaid script in the output.
- **Syntax highlighting:** VS Code's TextMate grammars, with no highlighting script in the page.
- **Light and dark themes:** Catppuccin Latte and Mocha, following your system setting. Print styles are included.
- **One file:** styles and local images are embedded in the page.
- **Safe to open:** raw HTML is sanitized, and a strict Content Security Policy blocks scripts.
- **Fast:** compiled with .NET Native AOT. The benchmark document takes about 180 ms on Apple Silicon.
 
## Install
 
Download the archive for your platform from the [latest release](https://github.com/jschlachter/md-sharp/releases/latest). You don't need .NET installed.
 
| Platform | Archive |
|---|---|
| macOS, Apple Silicon | `mdsharp-<version>-osx-arm64.tar.gz` |
| Linux x64 | `mdsharp-<version>-linux-x64.tar.gz` |
| Linux arm64 | `mdsharp-<version>-linux-arm64.tar.gz` |
| Windows x64 | `mdsharp-<version>-win-x64.zip` |
| Windows arm64 | `mdsharp-<version>-win-arm64.zip` |
 
Check the download against `SHA256SUMS` from the same release:
 
```bash
shasum -a 256 -c SHA256SUMS --ignore-missing    # macOS
sha256sum -c SHA256SUMS --ignore-missing        # Linux
```
 
Then extract it and move `mdsharp` to a folder on your `PATH`, such as `~/.local/bin`.
 
> [!NOTE]
> The binaries aren't code-signed yet, so macOS and Windows warn you about them.
>
> - **macOS:** before the first run, use `xattr -d com.apple.quarantine mdsharp`. If it says there is no such attribute, you can run `mdsharp` as it is.
> - **Windows:** if SmartScreen appears, choose **More info**, then **Run anyway**.
 
## Usage
 
```text
mdsharp [--no-open] <file.md>
mdsharp -h | --help
mdsharp -V | --version
```
 
Use `--no-open` over SSH, in CI or in scripts. It generates the page and prints its path without opening a browser:
 
```bash
mdsharp --no-open docs/guide.md
```
 
Set `$BROWSER` to open pages in something other than your default browser.
 
### Output location
 
Pages are saved in a cache folder for your user account, and removed once they haven't been updated for 30 days:
 
| System | Folder |
|---|---|
| macOS | `~/Library/Caches/mdsharp` |
| Linux | `$XDG_CACHE_HOME/mdsharp`, or `~/.cache/mdsharp` |
| Windows | `%LOCALAPPDATA%\mdsharp\cache` |
 
### Exit codes
 
| Code | Meaning |
|---|---|
| `0` | The page was generated without errors. |
| `1` | The page was generated, but a diagram or local image failed. The page shows where. |
| `2` | The command or input file was invalid. Nothing was generated. |
| `3` | The page was generated, but the browser couldn't be opened. |
| `70` | Internal error. |
 
## Security
 
Markdown from someone else shouldn't be able to run code because you previewed it. Raw HTML goes through an allowlist modeled on GitHub's, unsafe links such as `javascript:` are rejected, and the page's Content Security Policy blocks scripts if anything gets through.
 
Remote `https://` images still load when the page opens, as they do on GitHub, so a document can contain tracking pixels. Plain `http://` images are blocked.
 
## Limitations
 
- It renders one file at a time. Links to other Markdown files open the raw file.
- Math isn't supported.
- There is no watch mode or live reload.
 
## Build from source
 
You need the [.NET 11 SDK](https://dotnet.microsoft.com/download) and the [Native AOT prerequisites](https://learn.microsoft.com/dotnet/core/deploying/native-aot/) for your system.
 
```bash
git clone https://github.com/jschlachter/md-sharp.git
cd md-sharp
dotnet test
dotnet publish src/MdSharp -c Release -r osx-arm64 -o publish
./publish/mdsharp README.md
```
 
Replace `osx-arm64` with your platform: `linux-x64`, `linux-arm64`, `win-x64` or `win-arm64`.
 
[PROJECT.md](PROJECT.md) is the full specification, and the [architecture decision records](adrs) explain the main design choices.
 
## Built with
 
[Markdig](https://github.com/xoofx/markdig), [Mermaider](https://github.com/nullean/mermaider), [TextMateSharp](https://github.com/danipen/TextMateSharp), [HtmlSanitizer](https://github.com/mganss/HtmlSanitizer) and the [Catppuccin](https://catppuccin.com/) themes. [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md) has the details.
 
## License
 
[MIT](LICENSE)
 
