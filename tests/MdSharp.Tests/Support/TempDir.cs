namespace MdSharp.Tests.Support;

/// <summary>A unique temporary directory, deleted on dispose.</summary>
public sealed class TempDir : IDisposable
{
    public TempDir()
    {
        // Resolve symlinks (e.g. /var -> /private/var on macOS) so paths compare equal to canonical ones.
        var root = Directory.CreateTempSubdirectory("mdsharp-test-").FullName;
        Path = new DirectoryInfo(root).ResolveLinkTarget(true)?.FullName ?? Realpath(root);
    }

    public string Path { get; }

    public string File(string relative, string content)
    {
        var path = Combine(relative);
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
        System.IO.File.WriteAllText(path, content);
        return path;
    }

    public string File(string relative, byte[] content)
    {
        var path = Combine(relative);
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
        System.IO.File.WriteAllBytes(path, content);
        return path;
    }

    public string Combine(string relative) => System.IO.Path.Combine(Path, relative);

    public void Dispose()
    {
        try
        {
            foreach (var entry in new DirectoryInfo(Path).EnumerateFileSystemInfos("*", SearchOption.AllDirectories))
            {
                if (!OperatingSystem.IsWindows() && entry.LinkTarget is null)
                {
                    entry.UnixFileMode |= UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;
                }
            }

            Directory.Delete(Path, recursive: true);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    // Resolves a symlink in any parent directory, e.g. macOS /var -> /private/var.
    private static string Realpath(string path)
    {
        var parts = new List<string>();
        var current = new DirectoryInfo(path);
        while (current is not null)
        {
            var target = current.ResolveLinkTarget(true);
            if (target is not null)
            {
                parts.Reverse();
                return System.IO.Path.Combine([target.FullName, .. parts]);
            }

            parts.Add(current.Name);
            current = current.Parent;
        }

        return path;
    }
}
