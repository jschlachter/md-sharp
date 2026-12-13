namespace MdSharp;

internal enum OsKind
{
    MacOS,
    Linux,
    Windows,
}

/// <summary>The operating system facts that output and browser handling depend on.</summary>
internal sealed record Platform(OsKind Os, bool IsWsl, Func<string, string?> GetEnv)
{
    public static Platform Current { get; } = Detect();

    public string Home => GetEnv(Os == OsKind.Windows ? "USERPROFILE" : "HOME") is { Length: > 0 } home
        ? home
        : Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

    private static Platform Detect()
    {
        var os = OperatingSystem.IsWindows() ? OsKind.Windows : OperatingSystem.IsMacOS() ? OsKind.MacOS : OsKind.Linux;
        return new Platform(os, os == OsKind.Linux && DetectWsl(), Environment.GetEnvironmentVariable);
    }

    private static bool DetectWsl()
    {
        if (Environment.GetEnvironmentVariable("WSL_DISTRO_NAME") is { Length: > 0 })
        {
            return true;
        }

        try
        {
            return File.ReadAllText("/proc/sys/kernel/osrelease").Contains("microsoft", StringComparison.OrdinalIgnoreCase);
        }
        catch (IOException)
        {
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }
}
