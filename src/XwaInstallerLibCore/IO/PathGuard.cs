using XwaInstallerLibCore.Platform;

namespace XwaInstallerLibCore.IO;

/// <summary>
/// Keeps paths supplied by a mod package inside the folder they belong to.
/// </summary>
public static class PathGuard
{
    /// <summary>
    /// Throws unless <paramref name="path"/>, resolved against <paramref name="root"/>,
    /// is <paramref name="root"/> itself or something below it.
    /// </summary>
    /// <param name="root">Folder the path must stay in.</param>
    /// <param name="path">Relative or absolute path to check.</param>
    /// <param name="original">The path as the package wrote it, for the error message.</param>
    /// <remarks>
    /// The check is on the path text, so a symlink the user placed in the game folder
    /// is still followed. Packages cannot create symlinks themselves.
    /// </remarks>
    /// <exception cref="IOException">The path resolves outside <paramref name="root"/>.</exception>
    public static void EnsureInside(string root, string path, string original)
    {
        string fullRoot = Path.TrimEndingDirectorySeparator(Path.GetFullPath(root));

        // Packages are written on Windows, and path resolution splits on both
        // separators, so "..\" has to count as a parent folder on every platform.
        string fullPath = Path.GetFullPath(Path.Combine(fullRoot, path.Replace('\\', '/')));

        // Ignoring case on Linux would treat a sibling "GAME" as being inside "game".
        StringComparison comparison = PlatformInfo.IsLinux ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;

        string rootPrefix = Path.EndsInDirectorySeparator(fullRoot) ? fullRoot : fullRoot + Path.DirectorySeparatorChar;

        if (!fullPath.StartsWith(rootPrefix, comparison)
            && !string.Equals(Path.TrimEndingDirectorySeparator(fullPath), fullRoot, comparison))
        {
            throw new IOException($"The package path '{original}' points outside of the game folder: {fullPath}");
        }
    }
}
