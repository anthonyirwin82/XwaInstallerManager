using System.IO.Compression;
using System.Security.Cryptography;
using XwaInstallerLibCore.Platform;

namespace XwaInstallerManager.Services;

/// <summary>
/// Answers "what kind of file is this package, and is it intact?" without any
/// view-model or UI state.
/// </summary>
public static class PackageFileInspector
{
    private static readonly string[] _osTokens =
    {
        "windows", "win", "linux", "macos", "mac", "osx", "darwin", "freebsd"
    };

    private static readonly string[] _archTokens =
    {
        "amd64", "x86_64", "x64", "arm64", "aarch64", "arm", "x86", "i386", "i686", "386", "riscv64"
    };

    /// <summary>True when the file is a zip archive (starts with "PK").</summary>
    public static bool IsZipArchive(string path) => ExecutableFiles.IsZip(path);

    /// <summary>True when the package is a single executable file rather than a zip.</summary>
    public static bool IsStandaloneExecutable(string path) => ExecutableFiles.IsStandaloneExecutable(path);

    /// <summary>
    /// True when the zip contains both <c>script.nsi</c> and <c>Package.json</c>,
    /// i.e. it is an XWA installer package rather than a plain archive.
    /// </summary>
    public static bool HasInstallerScript(string zipPath)
    {
        try
        {
            using ZipArchive archive = ZipFile.OpenRead(zipPath);

            return HasInstallerScript(archive);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>Overload for an already-open archive.</summary>
    public static bool HasInstallerScript(ZipArchive archive)
    {
        bool hasScript = false;
        bool hasPackageJson = false;

        foreach (ZipArchiveEntry entry in archive.Entries)
        {
            if (entry.FullName.Length < 1 || entry.FullName[^1] is '/' or '\\')
            {
                continue;
            }

            if (string.Equals(entry.FullName, "script.nsi", StringComparison.OrdinalIgnoreCase))
            {
                hasScript = true;
            }
            else if (string.Equals(entry.FullName, "Package.json", StringComparison.OrdinalIgnoreCase))
            {
                hasPackageJson = true;
            }
        }

        return hasScript && hasPackageJson;
    }

    /// <summary>Computes the SHA-256 of a file, or null when it cannot be read.</summary>
    public static string? ComputeSha256(string path)
    {
        try
        {
            using SHA256 sha = SHA256.Create();
            using Stream input = new BufferedStream(File.OpenRead(path), 1048576);
            return Convert.ToHexString(sha.ComputeHash(input));
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Strips a trailing "-os-arch" suffix from a binary name, keeping any
    /// extension: "xwa-pilot-linux-amd64" -> "xwa-pilot",
    /// "xwa-pilot-windows-amd64.exe" -> "xwa-pilot.exe".
    /// </summary>
    public static string GetInstalledFileName(string packagePath)
    {
        string fileName = Path.GetFileName(packagePath);
        string extension = Path.GetExtension(fileName);
        string stem = extension.Length > 0 ? fileName[..^extension.Length] : fileName;

        return StripOsArchSuffix(stem) + extension;
    }

    private static string StripOsArchSuffix(string stem)
    {
        // Walk back over trailing "-<token>" segments while they are a known
        // architecture and/or OS, so "name-linux-amd64" and "name-amd64" both work.
        string result = stem;
        bool removedOs = false;
        bool removedArch = false;

        while (true)
        {
            int dash = result.LastIndexOf('-');

            if (dash <= 0)
            {
                break;
            }

            string token = result[(dash + 1)..].ToLowerInvariant();

            bool isArch = !removedArch && _archTokens.Contains(token);
            bool isOs = !removedOs && _osTokens.Contains(token);

            if (!isArch && !isOs)
            {
                break;
            }

            removedArch |= isArch;
            removedOs |= isOs;
            result = result[..dash];
        }

        // Never reduce the name to nothing.
        return string.IsNullOrEmpty(result) ? stem : result;
    }
}
