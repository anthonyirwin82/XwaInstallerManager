using System.IO.Compression;
using XwaInstallerLibCore.Platform;

namespace XwaInstallerLibCore.IO;

/// <summary>Options for <see cref="ZipExtractor.Extract"/>.</summary>
public sealed class ExtractOptions
{
    /// <summary>
    /// When every entry lives under one top-level folder, extract its contents
    /// directly instead of nesting "tool/tool/...".
    /// </summary>
    public bool StripSingleRoot { get; init; }

    /// <summary>Overwrite existing files instead of throwing.</summary>
    public bool Overwrite { get; init; } = true;

    /// <summary>Add the Unix execute bit to files that look like programs.</summary>
    public bool MakeExecutablesExecutable { get; init; }
}

/// <summary>
/// Single zip extraction path, including the zip-slip guard.
/// </summary>
/// <remarks>
/// Previously three variants existed (one in the manager, one extension method,
/// one raw <see cref="ZipFile.ExtractToDirectory(string, string)"/> call), each with
/// its own — or no — protection against entries escaping the destination.
/// </remarks>
public static class ZipExtractor
{
    /// <summary>
    /// Extracts <paramref name="archive"/> into <paramref name="destinationDirectory"/>.
    /// </summary>
    /// <returns>The number of files written.</returns>
    /// <exception cref="IOException">An entry resolves outside the destination folder.</exception>
    public static int Extract(ZipArchive archive, string destinationDirectory, ExtractOptions? options = null)
    {
        options ??= new ExtractOptions();

        string fullRoot = Directory.CreateDirectory(destinationDirectory).FullName;
        string rootWithSeparator = fullRoot + Path.DirectorySeparatorChar;

        string? commonRoot = options.StripSingleRoot ? GetCommonRootDirectory(archive) : null;
        int fileCount = 0;

        foreach (ZipArchiveEntry entry in archive.Entries)
        {
            string relative = entry.FullName;

            if (commonRoot is not null)
            {
                if (relative.Length <= commonRoot.Length)
                {
                    continue;
                }

                relative = relative[commonRoot.Length..];
            }

            if (string.IsNullOrEmpty(relative))
            {
                continue;
            }

            string destination = Path.GetFullPath(Path.Combine(fullRoot, relative));

            // Guard against zip-slip: an entry must stay inside the destination.
            if (!destination.StartsWith(rootWithSeparator, StringComparison.OrdinalIgnoreCase)
                && !string.Equals(destination, fullRoot, StringComparison.OrdinalIgnoreCase))
            {
                throw new IOException("Trying to extract file outside of destination directory.");
            }

            // An entry that normalises to the destination root has nothing to
            // create; the extraction directory already exists.
            if (string.Equals(destination, fullRoot, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (relative.EndsWith('/') || relative.EndsWith('\\') || entry.Name.Length == 0)
            {
                Directory.CreateDirectory(destination);
                continue;
            }

            string? parent = Path.GetDirectoryName(destination);

            if (!string.IsNullOrEmpty(parent))
            {
                Directory.CreateDirectory(parent);
            }

            // A file/directory collision aborts ExtractToFile and leaves a partly
            // extracted tree. Remove the conflicting directory entry first so one
            // odd member cannot fail the whole install.
            if (Directory.Exists(destination))
            {
                Directory.Delete(destination, recursive: true);
            }

            entry.ExtractToFile(destination, options.Overwrite);
            fileCount++;
        }

        if (options.MakeExecutablesExecutable)
        {
            ExecutableFiles.MakeTreeExecutable(fullRoot);
        }

        return fileCount;
    }

    /// <summary>
    /// Returns the single top-level directory shared by every entry ("dir/"),
    /// or null when the archive has files at its root or several top-level folders.
    /// </summary>
    private static string? GetCommonRootDirectory(ZipArchive archive)
    {
        string? root = null;

        foreach (ZipArchiveEntry entry in archive.Entries)
        {
            string name = entry.FullName.Replace('\\', '/');

            if (name.Length == 0)
            {
                continue;
            }

            int slash = name.IndexOf('/');

            if (slash < 0)
            {
                // A file at the archive root: no common folder.
                return null;
            }

            string top = name[..(slash + 1)];

            if (root is null)
            {
                root = top;
            }
            else if (!string.Equals(root, top, StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }
        }

        return root;
    }
}
