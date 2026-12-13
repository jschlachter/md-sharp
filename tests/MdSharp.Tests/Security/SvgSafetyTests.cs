using MdSharp.Rendering;

namespace MdSharp.Tests.Security;

public class SvgSafetyTests
{
    [Theory]
    [InlineData("<svg><script>alert(1)</script></svg>", "forbidden element <script>")]
    [InlineData("<svg><foreignObject><div/></foreignObject></svg>", "forbidden element <foreignObject>")]
    [InlineData("<svg onload=\"alert(1)\"></svg>", "event handler")]
    [InlineData("<svg><rect onclick=\"x\"/></svg>", "event handler")]
    [InlineData("<svg><image href=\"https://x.test/a.png\"/></svg>", "forbidden element <image>")]
    [InlineData("<svg><use href=\"https://x.test/a.svg#x\"/></svg>", "forbidden element <use>")]
    [InlineData("<svg><a href=\"javascript:alert(1)\"><text>x</text></a></svg>", "forbidden element <a>")]
    [InlineData("<svg><set attributeName=\"href\" to=\"javascript:x\"/></svg>", "forbidden element <set>")]
    [InlineData("<svg><linearGradient xlink:href=\"https://x.test/g\" xmlns:xlink=\"http://www.w3.org/1999/xlink\"/></svg>", "external reference")]
    [InlineData("<svg><rect style=\"fill:url(https://x.test/p)\"/></svg>", "external url()")]
    [InlineData("<svg><rect fill=\"url('https://x.test/p')\"/></svg>", "external url()")]
    [InlineData("<svg><style>@import url(https://x.test/a.css);</style></svg>", "unsafe CSS")]
    [InlineData("<svg><style>rect { fill: url(https://x.test/p) }</style></svg>", "external url()")]
    [InlineData("<?xml-stylesheet href=\"https://x.test/a.css\"?><svg/>", "processing instruction")]
    [InlineData("<!DOCTYPE svg [<!ENTITY x SYSTEM \"file:///etc/passwd\">]><svg>&x;</svg>", "malformed SVG")]
    [InlineData("<svg><rect", "malformed SVG")]
    public void Rejects(string svg, string problem) => Assert.Contains(problem, SvgSafety.Check(svg), StringComparison.Ordinal);

    [Fact]
    public void AcceptsInternalReferences() =>
        Assert.Null(SvgSafety.Check("<svg><defs><linearGradient id=\"g\"/></defs><rect fill=\"url(#g)\" style=\"stroke:url( '#g')\"/><style>rect{fill:url(#g)}</style></svg>"));
}
