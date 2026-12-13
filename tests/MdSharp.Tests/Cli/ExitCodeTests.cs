using MdSharp.Cli;

namespace MdSharp.Tests.Cli;

public class ExitCodeTests
{
    // Priority, highest first: 70, 2, 3, 1, then 0.
    private static readonly ExitCode[] Priority =
        [ExitCode.InternalError, ExitCode.InputError, ExitCode.OpenFailed, ExitCode.ContentError, ExitCode.Success];

    [Fact]
    public void HigherPriorityWinsInEitherOrder()
    {
        for (var i = 0; i < Priority.Length; i++)
        {
            for (var j = i; j < Priority.Length; j++)
            {
                Assert.Equal(Priority[i], ExitCodes.Combine(Priority[i], Priority[j]));
                Assert.Equal(Priority[i], ExitCodes.Combine(Priority[j], Priority[i]));
            }
        }
    }

    [Fact]
    public void NumericValues() =>
        Assert.Equal([70, 2, 3, 1, 0], Priority.Select(c => (int)c));
}
