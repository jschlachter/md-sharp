using MdSharp.Browser;

namespace MdSharp.Tests.Browser;

public class FileUrlTests
{
    [Theory]
    [InlineData("/a/b.html", "file:///a/b.html")]
    [InlineData("/a b/c#d?.html", "file:///a%20b/c%23d%3F.html")]
    [InlineData("/ü/日本.html", "file:///%C3%BC/%E6%97%A5%E6%9C%AC.html")]
    [InlineData(@"C:\Users\a b\x.html", "file:///C:/Users/a%20b/x.html")]
    [InlineData(@"\\wsl.localhost\Ubuntu\home\u\x.html", "file://wsl.localhost/Ubuntu/home/u/x.html")]
    public void Builds(string path, string url) => Assert.Equal(url, FileUrl.From(path));
}
