using MdSharp.Rendering;
using MdSharp.Tests.Support;
using Xunit.Sdk;

namespace MdSharp.Tests.Security;

/// <summary>The safety checker used by the security tests must itself catch unsafe pages.</summary>
public class SafetyCheckerTests
{
    [Theory]
    [InlineData("<script>alert(1)</script>")]
    [InlineData("<img src=x onerror=alert(1)>")]
    [InlineData("<a href=\"javascript:alert(1)\">x</a>")]
    [InlineData("<img src=\"data:image/svg+xml,<svg onload=alert(1)>\">")]
    [InlineData("<a href=\"data:text/html,x\">x</a>")]
    [InlineData("<iframe></iframe>")]
    [InlineData("<div style=\"background:url(https://x.test/a.png)\">x</div>")]
    [InlineData("<meta http-equiv=\"refresh\" content=\"0\">")]
    [InlineData("<img srcset=\"javascript:alert(1) 1x\">")]
    [InlineData("<svg><use href=\"https://x.test/a.svg#a\"/></svg>")]
    [InlineData("<svg><style>rect { fill: url(https://x.test/p.svg) }</style></svg>")]
    [InlineData("<svg><rect fill=\"url('https://x.test/p.svg')\"/></svg>")]
    public void DetectsUnsafeContent(string body) =>
        Assert.ThrowsAny<XunitException>(() => Safety.AssertNoExecutableContent(HtmlShell.Build("t", "en", body, "")));

    [Fact]
    public void AcceptsSafePage() =>
        Safety.AssertNoExecutableContent(HtmlShell.Build("t", "en", "<p><a href=\"https://x.test\">x</a><img src=\"data:image/png;base64,AAAA\"></p>", ""));
}
