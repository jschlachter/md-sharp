using MdSharp.Rendering;
using MdSharp.Tests.Support;
using Mermaider.Models;

namespace MdSharp.Tests.Rendering;

public class MermaidTests
{
    private static readonly string Dir = Path.Combine(Fixtures.Directory, "mermaid");

    public static TheoryData<string> Common() =>
        [.. Directory.GetFiles(Dir, "*.mmd").Select(f => Path.GetFileNameWithoutExtension(f)).Order()];

    public static TheoryData<string> Others() =>
        [.. Directory.GetFiles(Path.Combine(Dir, "smoke"), "*.mmd").Select(f => Path.GetFileNameWithoutExtension(f)).Order()];

    private static RenderResult Diagram(string source, string before = "# Doc\n\n") =>
        Render.Page($"{before}```mermaid\n{source}```\n\nAfter the diagram.\n");

    private static void AssertRendered(RenderResult result)
    {
        Assert.Empty(result.Diagnostics);
        var main = Render.Parse(result.Html).QuerySelector("main")!;
        var svg = main.QuerySelector(".mdsharp-diagram > svg")!;
        Assert.Equal("img", svg.GetAttribute("role"));
        Assert.False(string.IsNullOrWhiteSpace(svg.GetAttribute("aria-label")));
        Assert.Null(main.QuerySelector(".mdsharp-error"));
        Safety.AssertNoExecutableContent(result.Html);
    }

    [Theory]
    [MemberData(nameof(Common))]
    public void CommonTypesRender(string name) => AssertRendered(Diagram(File.ReadAllText(Path.Combine(Dir, name + ".mmd"))));

    [Theory]
    [MemberData(nameof(Others))]
    public void OtherSupportedTypesRender(string name) => AssertRendered(Diagram(File.ReadAllText(Path.Combine(Dir, "smoke", name + ".mmd"))));

    [Fact]
    public void FixturesCoverEveryTypeOfThePinnedVersion()
    {
        Assert.Equal(11, Common().Count);
        Assert.Equal(Enum.GetValues<DiagramType>().Length, Common().Count + Others().Count);
    }

    [Fact]
    public void AccessibleNameAndDescriptionFromAccTitleAndAccDescr()
    {
        var svg = Render.Parse(Diagram(File.ReadAllText(Path.Combine(Dir, "flowchart.mmd"))).Html).QuerySelector("svg")!;
        Assert.Equal("Build pipeline", svg.GetAttribute("aria-label"));
        Assert.Equal("Markdown is parsed, rendered and written.", svg.QuerySelector("desc")!.TextContent);
    }

    [Theory]
    [InlineData("sequenceDiagram\n  A->>B: hi\n", "Sequence diagram")]
    [InlineData("graph TD\n  A --> B\n", "Flowchart diagram")]
    [InlineData("%% comment\n\nerDiagram\n  A ||--o{ B : has\n", "Entity relationship diagram")]
    [InlineData("pie\n  \"a\" : 1\n", "Pie diagram")]
    [InlineData("xychart-beta\n  x-axis [a, b]\n  bar [1, 2]\n", "XY chart diagram")]
    public void FallbackAccessibleName(string source, string name)
    {
        var svg = Render.Parse(Diagram(source).Html).QuerySelector("svg")!;
        Assert.Equal("img", svg.GetAttribute("role"));
        Assert.Equal(name, svg.GetAttribute("aria-label"));
    }

    [Fact]
    public void InvalidDiagramShowsErrorBlockAndKeepsTheRest()
    {
        var result = Diagram("flowchart LR\n  A --> B -->>> ]]\n");
        var diagnostic = Assert.Single(result.Diagnostics);
        Assert.Equal("doc.md", diagnostic.File);
        Assert.Equal(5, diagnostic.Line); // "# Doc", blank, fence on 3, "flowchart" on 4, bad line on 5
        Assert.StartsWith("invalid Mermaid diagram: ", diagnostic.Message, StringComparison.Ordinal);

        var main = Render.Parse(result.Html).QuerySelector("main")!;
        var error = main.QuerySelector(".mdsharp-error")!;
        Assert.Contains("line 5", error.QuerySelector(".mdsharp-error-title")!.TextContent, StringComparison.Ordinal);
        Assert.Contains("A --> B -->>> ]]", error.QuerySelector("pre code")!.TextContent, StringComparison.Ordinal);
        Assert.Null(main.QuerySelector("svg"));
        Assert.NotNull(main.QuerySelector("h1"));
        Assert.Contains("After the diagram.", main.TextContent, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("notADiagram\n  x\n")]
    [InlineData("\n")]
    public void UnsupportedOrEmptyDiagramIsAnError(string source)
    {
        var result = Diagram(source);
        Assert.Single(result.Diagnostics);
        Assert.Equal(3, result.Diagnostics[0].Line); // the fence, when no better line is known
        Assert.NotNull(Render.Parse(result.Html).QuerySelector(".mdsharp-error"));
    }

    [Fact]
    public void ErrorBlockEscapesTheSource()
    {
        var result = Diagram("notADiagram <script>alert(1)</script>\n");
        Safety.AssertNoExecutableContent(result.Html);
        Assert.Contains("<script>alert(1)</script>", Render.Parse(result.Html).QuerySelector(".mdsharp-error pre")!.TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void OneBadDiagramDoesNotAffectAnother()
    {
        var result = Render.Page("```mermaid\nbad\n```\n\n```mermaid\ngraph TD\n  A --> B\n```\n");
        Assert.Single(result.Diagnostics);
        var main = Render.Parse(result.Html).QuerySelector("main")!;
        Assert.Single(main.QuerySelectorAll(".mdsharp-error"));
        Assert.Single(main.QuerySelectorAll(".mdsharp-diagram svg"));
    }

    [Theory]
    [InlineData("flowchart LR\n  A[\"<script>alert(1)</script>\"] --> B[\"<img src=x onerror=alert(1)>\"]\n")]
    [InlineData("flowchart LR\n  A --> B\n  click A \"javascript:alert(1)\"\n  click B call alert(1)\n")]
    [InlineData("flowchart LR\n  A[\"<a href='javascript:alert(1)'>x</a>\"] --> B[\"</text><script>alert(1)</script>\"]\n")]
    [InlineData("sequenceDiagram\n  A->>B: <svg onload=alert(1)>\n  Note over A: <foreignObject><iframe src=javascript:alert(1)></iframe></foreignObject>\n")]
    [InlineData("classDiagram\n  class A[\"x\\\" onclick=\\\"alert(1)\"]\n")]
    [InlineData("flowchart LR\n  A --> B\n  style A fill:url(https://evil.example/x.svg),stroke:#f00\n  classDef c background:url(https://evil.example/y.png)\n")]
    public void LabelInjectionProducesNoExecutableContent(string source) =>
        Safety.AssertNoExecutableContent(Diagram(source).Html);

    [Fact]
    public void ColorsSwitchWithTheTheme()
    {
        var svg = Render.Parse(Diagram(File.ReadAllText(Path.Combine(Dir, "pie.mmd"))).Html).QuerySelector("svg")!.OuterHtml;
        Assert.Contains("--bg:var(--base)", svg, StringComparison.Ordinal);
        Assert.Contains("--fg:var(--text)", svg, StringComparison.Ordinal);
        Assert.Contains("var(--mauve)", svg, StringComparison.Ordinal);
        Assert.DoesNotContain("#eff1f5", svg, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("--mauve: #cba6f7", HtmlShell.ProductCss, StringComparison.Ordinal);
    }

    [Fact]
    public void NoMermaidRuntime()
    {
        var html = Render.Html(Fixtures.Text("bench/benchmark.md"));
        Assert.Equal(2, Render.Parse(html).QuerySelectorAll(".mdsharp-diagram svg").Length);
        Assert.DoesNotContain("mermaid.initialize", html, StringComparison.Ordinal);
        Assert.DoesNotContain("mermaid.min.js", html, StringComparison.Ordinal);
        Assert.DoesNotContain("<script", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("class=\"mermaid\"", html, StringComparison.Ordinal);
    }

    [Fact]
    public void ResponsiveContainer() =>
        Assert.Contains(".mdsharp-diagram svg { max-width: 100%; height: auto; }", HtmlShell.ProductCss, StringComparison.Ordinal);

    [Fact]
    public void Deterministic() =>
        Assert.Equal(Render.Html(Fixtures.Text("bench/benchmark.md")), Render.Html(Fixtures.Text("bench/benchmark.md")));

    [Fact]
    public void FenceInfoIsCaseInsensitive() =>
        Assert.NotNull(Render.Dom("```Mermaid\ngraph TD\n  A --> B\n```\n").QuerySelector(".mdsharp-diagram svg"));
}
