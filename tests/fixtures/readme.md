---
title: Fixture README
lang: en
---

# md-sharp fixture

A representative README with **strong**, *emphasis*, ~~strikethrough~~, `inline code`, and an emoji :rocket:.
Links go to [the spec](#markdown) or <https://example.com>, and www.example.org autolinks too.

## Markdown

> A blockquote with a second line
> that continues here.

- Bullet one
- Bullet two
  - Nested bullet
1. First
2. Second

- [x] Done task
- [ ] Open task

Term
: Its definition.

| Feature | Status | Notes |
|:--------|:------:|------:|
| Tables | ✓ | right-aligned |
| A very long cell that makes the table wider than a narrow window so it must scroll horizontally | ✓ | more text here to widen |

> [!NOTE]
> Useful information.

> [!TIP]
> Helpful advice.

> [!IMPORTANT]
> Key information.

> [!WARNING]
> Urgent information.

> [!CAUTION]
> Risky actions.

Footnote reference[^1].

<details>
<summary>Click to expand</summary>

Hidden content with <kbd>Ctrl</kbd>+<kbd>C</kbd>, H<sub>2</sub>O and x<sup>2</sup>.

</details>

## Images

![Logo](images/logo.svg) ![Pixel](images/pixel.png "A PNG")

See [the license](../../LICENSE) and [the security fixtures](security/protocols.md#protocols).

## Code

```csharp
public static class Greeter
{
    public static string Greet(string name) => $"Hello, {name}!";
}
```

```bash
for f in *.md; do mdsharp --no-open "$f"; done
```

```text
plain text that is very long and should scroll horizontally rather than wrap in the code block at narrow widths, ok
```

---

[^1]: The footnote text.
