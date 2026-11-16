namespace XwaInstallerLibCore.IO;

/// <summary>
/// Best-effort filesystem helpers shared by the installer and the manager.
/// </summary>
/// <remarks>
/// Every method swallows its exception: these are called from cleanup paths
/// where the caller has nothing useful to do with a failure, and reporting it
/// would be noise. Call sites must not rely on them having succeeded.
/// </remarks>
public static class FileSystemSafe
{
    /// <summary>Deletes a file if it exists, ignoring failures.</summary>
    public static void TryDeleteFile(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch
        {
            // Best effort.
        }
    }

    /// <summary>
    /// Deletes a directory tree, clearing read-only attributes first (Windows
    /// refuses to delete read-only files). Ignores failures.
    /// </summary>
    public static void TryDeleteDirectory(string path)
    {
        try
        {
            if (!Directory.Exists(path))
            {
                return;
            }

            foreach (string file in Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories))
            {
                try
                {
                    File.SetAttributes(file, FileAttributes.Normal);
                }
                catch
                {
                    // Best effort.
                }
            }

            Directory.Delete(path, true);
        }
        catch
        {
            // Best effort: leave it if it cannot be removed.
        }
    }

    /// <summary>
    /// Copies <paramref name="source"/> over <paramref name="destination"/> and
    /// restores the source timestamps and attributes, so installed files keep their
    /// dates and their read-only flag.
    /// </summary>
    public static void CopyFilePreservingTimes(string source, string destination)
    {
        string? destinationDirectory = Path.GetDirectoryName(destination);

        if (!string.IsNullOrEmpty(destinationDirectory))
        {
            Directory.CreateDirectory(destinationDirectory);
        }

        File.Copy(source, destination, overwrite: true);

        DateTime lastWriteTime = File.GetLastWriteTime(source);
        File.SetLastWriteTime(destination, lastWriteTime);

        DateTime creationTime = File.GetCreationTime(source);
        File.SetCreationTime(destination, creationTime);

        // Restore attributes last: setting the read-only flag earlier would make
        // the timestamp writes above fail.
        File.SetAttributes(destination, File.GetAttributes(source));
    }
}
