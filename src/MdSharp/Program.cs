namespace MdSharp;

internal static class Program
{
    private static int Main(string[] args) =>
        new App(Console.Out, Console.Error, Environment.CurrentDirectory).Run(args);
}
