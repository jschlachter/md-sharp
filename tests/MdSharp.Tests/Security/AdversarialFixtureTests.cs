using MdSharp.Tests.Support;

namespace MdSharp.Tests.Security;

/// <summary>Every adversarial fixture renders to a page with no executable content.</summary>
public class AdversarialFixtureTests
{
    public static TheoryData<string> Files() =>
        [.. Directory.GetFiles(Path.Combine(Fixtures.Directory, "security"), "*.md").Select(f => Path.GetFileName(f)!).Order()];

    [Theory]
    [MemberData(nameof(Files))]
    public void NoExecutableContent(string file) =>
        Safety.AssertNoExecutableContent(Render.Html(Fixtures.Text(Path.Combine("security", file)), Fixtures.Path(Path.Combine("security", file))));

    [Fact]
    public void ThereAreFixtures() => Assert.True(Files().Count >= 7);
}
