namespace XwaInstallerLibCore.Platform;

/// <summary>
/// Detection and permission helpers for runnable files.
/// </summary>
/// <remarks>
/// A package can be a zip or a single binary; the four-byte "PK" header decides
/// which. The Unix execute bit is best effort: Windows has no equivalent and some
/// filesystems (FAT, most network shares) reject the mode change.
/// </remarks>
public static class ExecutableFiles
{
    private static readonly string[] _executableExtensions = { ".sh", ".command" };

    /// <summary>True when the file starts with the zip magic bytes "PK".</summary>
    public static bool IsZip(string path)
    {
        try
        {
            if (!File.Exists(path))
            {
                return false;
            }

            using FileStream stream = File.OpenRead(path);

            if (stream.Length < 4)
            {
                return false;
            }

            Span<byte> header = stackalloc byte[4];
            stream.ReadExactly(header);

            return header[0] == (byte)'P' && header[1] == (byte)'K';
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// True when the file exists, is at least four bytes, and is not a zip —
    /// in which case it is treated as a standalone binary.
    /// </summary>
    public static bool IsStandaloneExecutable(string path)
    {
        if (!File.Exists(path) || IsZip(path))
        {
            return false;
        }

        try
        {
            return new FileInfo(path).Length >= 4;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// True when the file looks like a program by extension: no extension at all,
    /// or a known script extension. Used to decide what to make executable.
    /// </summary>
    public static bool HasExecutableExtension(string path)
    {
        string extension = Path.GetExtension(path);

        if (extension.Length == 0)
        {
            return true;
        }

        return _executableExtensions.Any(
            known => string.Equals(extension, known, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Adds the owner/group/other execute bits to a file on Unix.</summary>
    public static void MakeExecutable(string path)
    {
        // Unix file modes do not exist on Windows.
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        try
        {
            UnixFileMode mode = File.GetUnixFileMode(path);

            mode |= UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute;

            File.SetUnixFileMode(path, mode);
        }
        catch
        {
            // Not supported on this platform/filesystem; ignore.
        }
    }

    /// <summary>
    /// Adds the execute bit to every file under <paramref name="directory"/> that
    /// looks like a program (see <see cref="HasExecutableExtension(string)"/>).
    /// </summary>
    public static void MakeTreeExecutable(string directory)
    {
        try
        {
            foreach (string file in Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories))
            {
                if (HasExecutableExtension(file))
                {
                    MakeExecutable(file);
                }
            }
        }
        catch
        {
            // Best effort.
        }
    }
}
