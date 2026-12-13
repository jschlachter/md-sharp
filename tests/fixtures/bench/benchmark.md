# Acme Widget Toolkit

> A fictional README used as the md-sharp benchmark document: about 500 lines with several code blocks and two Mermaid diagrams.

[![build](https://example.com/badge.svg)](https://example.com/ci) [![license](https://example.com/mit.svg)](LICENSE)

## Contents

- [Installation](#installation)
- [Quick start](#quick-start)
- [Configuration](#configuration)
- [Architecture](#architecture)
- [API](#api)
- [Command line](#command-line)
- [Performance](#performance)
- [FAQ](#faq)
- [Contributing](#contributing)
- [Changelog](#changelog)

## Installation

The toolkit renders widgets on every platform with a single code path. It favors small, composable pieces over large frameworks, and every public API has a test. Configuration is plain text, errors name the file and line, and nothing runs in the background.

The toolkit renders widgets on every platform with a single code path. It favors small, composable pieces over large frameworks, and every public API has a test. Configuration is plain text, errors name the file and line, and nothing runs in the background.

```bash
# macOS and Linux
curl -fsSL https://example.com/install.sh | sh

# Windows
winget install Acme.Widgets

# from source
git clone https://example.com/acme/widgets.git
cd widgets && make install
```

| Platform | Minimum version | Notes |
|:--|:--:|--:|
| macOS | 13 | arm64 and x64 |
| Windows | 10 22H2 | x64 and arm64 |
| Ubuntu | 22.04 | x64 and arm64 |
| Fedora | 39 | x64 |
| Debian | 12 | x64 and arm64 |
| Alpine | 3.19 | musl builds |

## Quick start

The toolkit renders widgets on every platform with a single code path. It favors small, composable pieces over large frameworks, and every public API has a test. Configuration is plain text, errors name the file and line, and nothing runs in the background.

The toolkit renders widgets on every platform with a single code path. It favors small, composable pieces over large frameworks, and every public API has a test. Configuration is plain text, errors name the file and line, and nothing runs in the background.

```csharp
using Acme.Widgets;

var app = new WidgetApp("demo");
app.Add(new Button("Click me") { OnClick = () => Console.WriteLine("clicked") });
app.Add(new Label("Hello, world!"));

// Run until the window closes.
await app.RunAsync();

public sealed record Settings(string Theme, int Width, int Height)
{
    public static Settings Default { get; } = new("latte", 800, 600);
}
```

```javascript
import { createApp, Button } from '@acme/widgets';

const app = createApp({ title: 'demo' });
app.add(new Button('Click me', () => console.log('clicked')));

export async function main() {
  const result = await app.run();
  return result.exitCode ?? 0;
}
```

## Configuration

The toolkit renders widgets on every platform with a single code path. It favors small, composable pieces over large frameworks, and every public API has a test. Configuration is plain text, errors name the file and line, and nothing runs in the background.

The toolkit renders widgets on every platform with a single code path. It favors small, composable pieces over large frameworks, and every public API has a test. Configuration is plain text, errors name the file and line, and nothing runs in the background.

```yaml
# acme.yml
theme: mocha
window:
  width: 1024
  height: 768
  resizable: true
plugins:
  - name: telemetry
    enabled: false
  - name: spellcheck
    languages: [en, de, fr]
```

```json
{
  "theme": "latte",
  "window": { "width": 1024, "height": 768 },
  "plugins": [
    { "name": "telemetry", "enabled": false },
    { "name": "spellcheck", "languages": ["en", "de"] }
  ]
}
```

> [!NOTE]
> Settings in `acme.yml` override the defaults; environment variables override both.

> [!WARNING]
> Changing `window.resizable` requires a restart.

## Architecture

The toolkit renders widgets on every platform with a single code path. It favors small, composable pieces over large frameworks, and every public API has a test. Configuration is plain text, errors name the file and line, and nothing runs in the background.

```mermaid
flowchart LR
  accTitle: Widget pipeline
  accDescr: Source flows through the parser, layout engine and renderer to the screen.
  Source[Widget tree] --> Parser
  Parser --> Layout[Layout engine]
  Layout --> Renderer
  Renderer --> Screen((Screen))
  Layout -.->|invalidate| Parser
  subgraph Core
    Parser
    Layout
  end
```

The toolkit renders widgets on every platform with a single code path. It favors small, composable pieces over large frameworks, and every public API has a test. Configuration is plain text, errors name the file and line, and nothing runs in the background.

```mermaid
sequenceDiagram
  participant U as User
  participant A as App
  participant W as Widget
  U->>A: click
  A->>W: dispatch(event)
  W-->>A: handled
  A-->>U: redraw
```

## API

The toolkit renders widgets on every platform with a single code path. It favors small, composable pieces over large frameworks, and every public API has a test. Configuration is plain text, errors name the file and line, and nothing runs in the background.

### Button

`Button` is a widget. The toolkit renders widgets on every platform with a single code path. It favors small, composable pieces over large frameworks, and every public API has a test. Configuration is plain text, errors name the file and line, and nothing runs in the background.

- **Constructor:** `new Button(string id)`
- **Events:** `OnChanged`, `OnFocus`, `OnBlur`
- **Since:** 1.0

```python
from acme.widgets import Button

w = Button("example")
w.on_changed(lambda value: print(f"Button changed to {value}"))
for i in range(3):
    w.update(i)
```

### Label

`Label` is a widget. The toolkit renders widgets on every platform with a single code path. It favors small, composable pieces over large frameworks, and every public API has a test. Configuration is plain text, errors name the file and line, and nothing runs in the background.

- **Constructor:** `new Label(string id)`
- **Events:** `OnChanged`, `OnFocus`, `OnBlur`
- **Since:** 1.0

```python
from acme.widgets import Label

w = Label("example")
w.on_changed(lambda value: print(f"Label changed to {value}"))
for i in range(3):
    w.update(i)
```

### TextBox

`TextBox` is a widget. The toolkit renders widgets on every platform with a single code path. It favors small, composable pieces over large frameworks, and every public API has a test. Configuration is plain text, errors name the file and line, and nothing runs in the background.

- **Constructor:** `new TextBox(string id)`
- **Events:** `OnChanged`, `OnFocus`, `OnBlur`
- **Since:** 1.0

```python
from acme.widgets import TextBox

w = TextBox("example")
w.on_changed(lambda value: print(f"TextBox changed to {value}"))
for i in range(3):
    w.update(i)
```

### CheckBox

`CheckBox` is a widget. The toolkit renders widgets on every platform with a single code path. It favors small, composable pieces over large frameworks, and every public API has a test. Configuration is plain text, errors name the file and line, and nothing runs in the background.

- **Constructor:** `new CheckBox(string id)`
- **Events:** `OnChanged`, `OnFocus`, `OnBlur`
- **Since:** 1.0

```python
from acme.widgets import CheckBox

w = CheckBox("example")
w.on_changed(lambda value: print(f"CheckBox changed to {value}"))
for i in range(3):
    w.update(i)
```

### Slider

`Slider` is a widget. The toolkit renders widgets on every platform with a single code path. It favors small, composable pieces over large frameworks, and every public API has a test. Configuration is plain text, errors name the file and line, and nothing runs in the background.

- **Constructor:** `new Slider(string id)`
- **Events:** `OnChanged`, `OnFocus`, `OnBlur`
- **Since:** 1.0

```python
from acme.widgets import Slider

w = Slider("example")
w.on_changed(lambda value: print(f"Slider changed to {value}"))
for i in range(3):
    w.update(i)
```

### ListView

`ListView` is a widget. The toolkit renders widgets on every platform with a single code path. It favors small, composable pieces over large frameworks, and every public API has a test. Configuration is plain text, errors name the file and line, and nothing runs in the background.

- **Constructor:** `new ListView(string id)`
- **Events:** `OnChanged`, `OnFocus`, `OnBlur`
- **Since:** 1.0

```python
from acme.widgets import ListView

w = ListView("example")
w.on_changed(lambda value: print(f"ListView changed to {value}"))
for i in range(3):
    w.update(i)
```

### TreeView

`TreeView` is a widget. The toolkit renders widgets on every platform with a single code path. It favors small, composable pieces over large frameworks, and every public API has a test. Configuration is plain text, errors name the file and line, and nothing runs in the background.

- **Constructor:** `new TreeView(string id)`
- **Events:** `OnChanged`, `OnFocus`, `OnBlur`
- **Since:** 1.0

```python
from acme.widgets import TreeView

w = TreeView("example")
w.on_changed(lambda value: print(f"TreeView changed to {value}"))
for i in range(3):
    w.update(i)
```

### Canvas

`Canvas` is a widget. The toolkit renders widgets on every platform with a single code path. It favors small, composable pieces over large frameworks, and every public API has a test. Configuration is plain text, errors name the file and line, and nothing runs in the background.

- **Constructor:** `new Canvas(string id)`
- **Events:** `OnChanged`, `OnFocus`, `OnBlur`
- **Since:** 1.0

```python
from acme.widgets import Canvas

w = Canvas("example")
w.on_changed(lambda value: print(f"Canvas changed to {value}"))
for i in range(3):
    w.update(i)
```

## Command line

The toolkit renders widgets on every platform with a single code path. It favors small, composable pieces over large frameworks, and every public API has a test. Configuration is plain text, errors name the file and line, and nothing runs in the background.

```bash
acme new my-app --template minimal
acme run --watch
acme build --release --target osx-arm64
for f in src/*.acme; do
  acme check "$f" || exit 1
done
```

| Command | Description |
|---|---|
| `acme new` | Create a project |
| `acme run` | Run the app |
| `acme build` | Build release artifacts |
| `acme check` | Validate files |
| `acme fmt` | Format sources |
| `acme test` | Run tests |

## Performance

The toolkit renders widgets on every platform with a single code path. It favors small, composable pieces over large frameworks, and every public API has a test. Configuration is plain text, errors name the file and line, and nothing runs in the background.

The toolkit renders widgets on every platform with a single code path. It favors small, composable pieces over large frameworks, and every public API has a test. Configuration is plain text, errors name the file and line, and nothing runs in the background.

- [x] Startup under 100 ms
- [x] 60 fps scrolling
- [ ] GPU text rendering
- [ ] Incremental layout

## FAQ

The toolkit renders widgets on every platform with a single code path. It favors small, composable pieces over large frameworks, and every public API has a test. Configuration is plain text, errors name the file and line, and nothing runs in the background.

<details>
<summary>Does it need a server?</summary>

The toolkit renders widgets on every platform with a single code path. It favors small, composable pieces over large frameworks, and every public API has a test. Configuration is plain text, errors name the file and line, and nothing runs in the background.

</details>

<details>
<summary>Can I theme it?</summary>

The toolkit renders widgets on every platform with a single code path. It favors small, composable pieces over large frameworks, and every public API has a test. Configuration is plain text, errors name the file and line, and nothing runs in the background.

</details>

<details>
<summary>Is it accessible?</summary>

The toolkit renders widgets on every platform with a single code path. It favors small, composable pieces over large frameworks, and every public API has a test. Configuration is plain text, errors name the file and line, and nothing runs in the background.

</details>

<details>
<summary>Where are logs written?</summary>

The toolkit renders widgets on every platform with a single code path. It favors small, composable pieces over large frameworks, and every public API has a test. Configuration is plain text, errors name the file and line, and nothing runs in the background.

</details>

<details>
<summary>How do I report a bug?</summary>

The toolkit renders widgets on every platform with a single code path. It favors small, composable pieces over large frameworks, and every public API has a test. Configuration is plain text, errors name the file and line, and nothing runs in the background.

</details>

## Contributing

The toolkit renders widgets on every platform with a single code path. It favors small, composable pieces over large frameworks, and every public API has a test. Configuration is plain text, errors name the file and line, and nothing runs in the background.

The toolkit renders widgets on every platform with a single code path. It favors small, composable pieces over large frameworks, and every public API has a test. Configuration is plain text, errors name the file and line, and nothing runs in the background.

1. Fork the repository
2. Create a branch
3. Run `make test`
4. Open a pull request

Term
: A definition list entry used in the glossary.

## Changelog

The toolkit renders widgets on every platform with a single code path. It favors small, composable pieces over large frameworks, and every public API has a test. Configuration is plain text, errors name the file and line, and nothing runs in the background.

### 1.10.0

- Fixed rendering of nested widgets :bug:
- Improved layout performance :rocket:
- Updated dependencies

### 1.9.0

- Fixed rendering of nested widgets :bug:
- Improved layout performance :rocket:
- Updated dependencies

### 1.8.0

- Fixed rendering of nested widgets :bug:
- Improved layout performance :rocket:
- Updated dependencies

### 1.7.0

- Fixed rendering of nested widgets :bug:
- Improved layout performance :rocket:
- Updated dependencies

### 1.6.0

- Fixed rendering of nested widgets :bug:
- Improved layout performance :rocket:
- Updated dependencies

### 1.5.0

- Fixed rendering of nested widgets :bug:
- Improved layout performance :rocket:
- Updated dependencies

### 1.4.0

- Fixed rendering of nested widgets :bug:
- Improved layout performance :rocket:
- Updated dependencies

### 1.3.0

- Fixed rendering of nested widgets :bug:
- Improved layout performance :rocket:
- Updated dependencies

### 1.2.0

- Fixed rendering of nested widgets :bug:
- Improved layout performance :rocket:
- Updated dependencies

### 1.1.0

- Fixed rendering of nested widgets :bug:
- Improved layout performance :rocket:
- Updated dependencies

### 0.9.0

- Early preview release 9
- Bug fixes
- Documentation updates

### 0.8.0

- Early preview release 8
- Bug fixes
- Documentation updates

### 0.7.0

- Early preview release 7
- Bug fixes
- Documentation updates

### 0.6.0

- Early preview release 6
- Bug fixes
- Documentation updates

### 0.5.0

- Early preview release 5
- Bug fixes
- Documentation updates

### 0.4.0

- Early preview release 4
- Bug fixes
- Documentation updates

### 0.3.0

- Early preview release 3
- Bug fixes
- Documentation updates

### 0.2.0

- Early preview release 2
- Bug fixes
- Documentation updates

### 0.1.0

- Early preview release 1
- Bug fixes
- Documentation updates

---

Made with :heart: by the Acme team. See the footnote[^1].

[^1]: This document is fictional.
