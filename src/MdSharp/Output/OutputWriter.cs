using System.Text;
using MdSharp.Cli;

namespace MdSharp.Output;

internal static class OutputWriter
{
    public static readonly TimeSpan MaxAge = TimeSpan.FromDays(30);

    private const UnixFileMode DirectoryMode = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;
    private const UnixFileMode FileMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;

    /// <summary>Writes <paramref name="html"/> to <paramref name="outputFile"/> atomically, creating private directories.</summary>
    public static void Write(string root, string outputFile, string html)
    {
        EnsurePrivateDirectory(root);
        var directory = Path.GetDirectoryName(outputFile)!;
        EnsurePrivateDirectory(directory);

        var temp = Path.Combine(directory, $".{Path.GetFileName(outputFile)}.{Guid.NewGuid():N}.tmp");
        var options = new FileStreamOptions { Mode = System.IO.FileMode.CreateNew, Access = FileAccess.Write };
        if (!OperatingSystem.IsWindows())
        {
            options.UnixCreateMode = FileMode;
        }

        try
        {
            using (var stream = new FileStream(temp, options))
            {
                stream.Write(Encoding.UTF8.GetBytes(html));
                stream.Flush(flushToDisk: true);
            }

            File.Move(temp, outputFile, overwrite: true);
        }
        catch
        {
            File.Delete(temp);
            throw;
        }
    }

    /// <summary>
    /// Creates the directory if needed. On Unix it must not be a symlink and must be owned by the
    /// current user (checked by setting its mode to 0700, which only the owner can do).
    /// </summary>
    public static void EnsurePrivateDirectory(string path)
    {
        var info = new DirectoryInfo(path);
        if (info.LinkTarget is not null)
        {
            throw new InputException($"refusing to use cache directory '{path}': it is a symlink");
        }

        if (OperatingSystem.IsWindows())
        {
            Directory.CreateDirectory(path);
            return;
        }

        if (!info.Exists)
        {
            if (File.Exists(path))
            {
                throw new InputException($"refusing to use cache directory '{path}': it is not a directory");
            }

            Directory.CreateDirectory(path, DirectoryMode);
        }

        try
        {
            File.SetUnixFileMode(path, DirectoryMode);
        }
        catch (UnauthorizedAccessException)
        {
            throw new InputException($"refusing to use cache directory '{path}': it is owned by another user");
        }
    }

    /// <summary>Deletes cache entries not modified within <see cref="MaxAge"/>. Failures are ignored.</summary>
    public static void Prune(string root, string keep, DateTime nowUtc)
    {
        try
        {
            foreach (var entry in new DirectoryInfo(root).EnumerateDirectories())
            {
                if (entry.FullName == keep || entry.LinkTarget is not null || nowUtc - entry.LastWriteTimeUtc < MaxAge)
                {
                    continue;
                }

                try
                {
                    entry.Delete(recursive: true);
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException)
                {
                }
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
        }
    }
}
