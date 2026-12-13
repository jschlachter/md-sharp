using MdSharp.Rendering;

namespace MdSharp.Tests.Security;

public class UrlPolicyTests
{
    [Theory]
    [InlineData("https://example.com")]
    [InlineData("HTTP://example.com")]
    [InlineData("mailto:a@example.com")]
    [InlineData("docs/guide.md")]
    [InlineData("../up.png")]
    [InlineData("/abs/path.png")]
    [InlineData("#fragment")]
    [InlineData("?query=javascript:x")]
    [InlineData("a/b:c")]
    [InlineData("")]
    [InlineData("javascript%3Aalert(1)")]
    [InlineData("C:/img/a.png")]
    [InlineData("c:\\img\\a.png")]
    public void Allowed(string url) => Assert.True(UrlPolicy.IsAllowed(url));

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("JavaScript:alert(1)")]
    [InlineData("  javascript:alert(1)")]
    [InlineData("\u0001javascript:alert(1)")]
    [InlineData("java\tscript:alert(1)")]
    [InlineData("java\nscript:alert(1)")]
    [InlineData("java\r\nscript:alert(1)")]
    [InlineData("vbscript:msgbox(1)")]
    [InlineData("data:text/html,<script>")]
    [InlineData("data:image/png;base64,AAAA")]
    [InlineData("file:///etc/passwd")]
    [InlineData("ftp://example.com")]
    public void Rejected(string url) => Assert.False(UrlPolicy.IsAllowed(url));
}
