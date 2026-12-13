using System.Net;

namespace MdSharp.Rendering;

internal static class HtmlShell
{
    public const string ContentSecurityPolicy = "default-src 'none'; img-src data: https:; style-src 'unsafe-inline'";

    public static readonly string ProductCss = Resources.Text("mdsharp.css");

    public static string Build(string title, string lang, string body, string extraCss) => $"""
        <!DOCTYPE html>
        <html lang="{WebUtility.HtmlEncode(lang)}">
        <head>
        <meta charset="utf-8">
        <meta http-equiv="Content-Security-Policy" content="{ContentSecurityPolicy}">
        <meta name="viewport" content="width=device-width, initial-scale=1">
        <meta name="color-scheme" content="light dark">
        <meta name="generator" content="mdsharp">
        <title>{WebUtility.HtmlEncode(title)}</title>
        <style>
        {ProductCss}{extraCss}</style>
        </head>
        <body>
        <main class="markdown-body">
        {body}</main>
        </body>
        </html>

        """;
}
