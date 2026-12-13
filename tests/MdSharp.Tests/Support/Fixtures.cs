namespace MdSharp.Tests.Support;

public static class Fixtures
{
    public static string Directory { get; } = System.IO.Path.Combine(AppContext.BaseDirectory, "fixtures");

    public static string Path(string name) => System.IO.Path.Combine(Directory, name);

    public static string Text(string name) => File.ReadAllText(Path(name));
}
