using MdSharp.Rendering;

namespace MdSharp.Tests.Security;

public class HtmlTextTests
{
    [Theory]
    [InlineData("plain", "plain")]
    [InlineData("<script>", "&lt;script&gt;")]
    [InlineData("a & b", "a &amp; b")]
    [InlineData("\" onerror=\"x", "&quot; onerror=&quot;x")]
    [InlineData("it's", "it&#39;s")]
    [InlineData("&amp;", "&amp;amp;")]
    [InlineData("ünï 日本", "ünï 日本")]
    public void Escapes(string text, string expected) => Assert.Equal(expected, HtmlText.Escape(text));
}
