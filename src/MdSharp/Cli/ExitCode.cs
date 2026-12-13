namespace MdSharp.Cli;

internal enum ExitCode
{
    Success = 0,
    ContentError = 1,
    InputError = 2,
    OpenFailed = 3,
    InternalError = 70,
}

internal static class ExitCodes
{
    /// <summary>Returns the higher-priority code. Priority: 70 > 2 > 3 > 1 > 0.</summary>
    public static ExitCode Combine(ExitCode a, ExitCode b) => Rank(a) >= Rank(b) ? a : b;

    private static int Rank(ExitCode code) => code switch
    {
        ExitCode.Success => 0,
        ExitCode.ContentError => 1,
        ExitCode.OpenFailed => 2,
        ExitCode.InputError => 3,
        ExitCode.InternalError => 4,
        _ => throw new ArgumentOutOfRangeException(nameof(code)),
    };
}
