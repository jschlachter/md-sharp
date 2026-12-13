using System.Security.Cryptography;
using Markdig.Renderers;
using Markdig.Renderers.Html;
using Markdig.Syntax;

namespace MdSharp.Rendering;

/// <summary>
/// Renders each code block as an opaque token so that the sanitizer never sees, and can never
/// strip or be fooled by, generated code and diagram markup. After sanitizing, each token is
/// replaced with the block's trusted rendering. The token holds a random nonce, so authored
/// content cannot forge one.
/// </summary>
internal sealed class CodeBlockSlots : HtmlObjectRenderer<CodeBlock>
{
    private readonly string nonce = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(16));

    public List<CodeBlock> Blocks { get; } = [];

    // Terminated, so that the token for block 1 is not a prefix of the token for block 10.
    public string Token(int index) => $"mdsharp-slot-{nonce}-{index}-end";

    /// <summary>Replaces each slot token in <paramref name="html"/> with the trusted HTML for its block.</summary>
    public string Fill(string html, Func<CodeBlock, string> render)
    {
        for (var i = 0; i < Blocks.Count; i++)
        {
            html = html.Replace(Token(i), render(Blocks[i]), StringComparison.Ordinal);
        }

        return html;
    }

    protected override void Write(HtmlRenderer renderer, CodeBlock obj)
    {
        renderer.EnsureLine();
        renderer.Write(Token(Blocks.Count)).WriteLine();
        Blocks.Add(obj);
    }
}
