using System.Diagnostics;
using System.IO.Compression;
using System.Text;
using XwaInstallerLibCore.IO;
using XwaInstallerLibCore.Platform;

namespace XwaInstallerLibCore;

public static class XwaSettings
{
    private static readonly Encoding _encoding = Encodings.Windows1252;

    private const string XWingSettingsFileName = "xwing_settings.txt";
    private const string TieFighterSettingsFileName = "tie_settings.txt";
    private const string XWingVsTieFighterSettingsFileName = "xvt_settings.txt";

    private static string? _installerPath;

    private static readonly string[] _xwaRequiredFiles =
    {
        "XWingAlliance.exe",
        "Strings.txt",
        "Fronttxt.txt",
        "Specdesc.txt",
        "Shiplist.txt",
        "FlightModels/Spacecraft0.lst",
        "FlightModels/Equipment0.lst"
    };

    private const long XWingExeSignatureOffset = 906268L;

    private static readonly byte[] _xWingExeSignature =
    {
        88, 45, 87, 105, 110, 103, 32, 87, 105, 110, 57, 53, 0
    };

    private const long TieFighterExeSignatureOffset = 990960L;

    private static readonly byte[] _tieFighterExeSignature =
    {
        84, 73, 69, 32, 70, 105, 103, 104, 116, 101, 114, 32, 87, 105, 110, 57, 53, 0
    };

    private static readonly byte[] _xWingVsTieFighterExeSignature =
    {
        88, 45, 87, 105, 110, 103, 32, 118, 115, 46, 32, 84, 73, 69, 32, 70, 105, 103, 104, 116, 101, 114, 0
    };

    public static string? GetInstallerPath()
    {
        if (MainCore.HasPackagePath)
        {
            return null;
        }

        if (string.IsNullOrEmpty(_installerPath))
        {
            _installerPath = PlatformInfo.GetExecutablePath();
        }

        return _installerPath;
    }

    public static string? GetInstallerName()
    {
        if (MainCore.HasPackagePath)
        {
            return null;
        }

        return Path.GetFileNameWithoutExtension(GetInstallerPath());
    }

    public static string? GetInstallerDirectory()
    {
        if (MainCore.HasPackagePath)
        {
            return null;
        }

        return Path.GetDirectoryName(GetInstallerPath());
    }

    public static long GetInstallerLength()
    {
        IPackageSource source = PackageSource.FromMainCore();

        if (source.IsAvailable)
        {
            if (source.Entries is { } entries)
            {
                return entries.Where(entry => !entry.IsDirectory()).Sum(entry => entry.Length);
            }

            long folderLength = 0L;

            foreach (string item in Directory.EnumerateFiles(MainCore.PackagePath!))
            {
                folderLength += new FileInfo(item).Length;
            }

            return folderLength;
        }

        string? installerPath = GetInstallerPath();

        if (string.IsNullOrEmpty(installerPath))
        {
            return 0L;
        }

        return new FileInfo(installerPath).Length;
    }

    public static long GetInstallerExtractedLength()
    {
        IPackageSource source = PackageSource.FromMainCore();

        if (source.IsAvailable)
        {
            if (source.Entries is { } entries)
            {
                return entries
                    .Where(entry => !entry.IsDirectory() && entry.FullName.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                    .Sum(entry => entry.Length);
            }

            long folderExtractedLength = 0L;

            foreach (string item in Directory.EnumerateFiles(MainCore.PackagePath!, "*.zip"))
            {
                using ZipArchive zipArchive = ZipFile.OpenRead(item);

                foreach (ZipArchiveEntry entry in zipArchive.Entries)
                {
                    if (!entry.IsDirectory())
                    {
                        folderExtractedLength += entry.Length;
                    }
                }
            }

            return folderExtractedLength;
        }

        long num = 0L;

        foreach (string item in Directory.EnumerateFiles(Directory.GetCurrentDirectory(), "*.zip"))
        {
            if (!File.Exists(item))
            {
                continue;
            }

            using ZipArchive zipArchive = ZipFile.OpenRead(item);

            foreach (ZipArchiveEntry entry in zipArchive.Entries)
            {
                if (!entry.IsDirectory())
                {
                    num += entry.Length;
                }
            }
        }

        return num;
    }

    public static long GetInstallerExtractedLength(List<Tuple<string, string>> selectedPackageItems)
    {
        IPackageSource source = PackageSource.FromMainCore();
        long num = 0L;

        foreach (Tuple<string, string> item in selectedPackageItems)
        {
            string text = item.Item1 + ".zip";

            if (source.IsAvailable)
            {
                ZipArchiveEntry? entry = source.Entries is null ? null : source.FindEntry(text);

                if (entry is not null)
                {
                    num += entry.Length;
                }

                continue;
            }

            if (!File.Exists(text))
            {
                continue;
            }

            using ZipArchive zipArchive = ZipFile.OpenRead(text);

            foreach (ZipArchiveEntry entry in zipArchive.Entries)
            {
                num += entry.Length;
            }
        }

        return num;
    }

    public static string? ReadDestinationFolder()
    {
        if (MainCore.HasPackagePath)
        {
            return MainCore.PackageDefaultInstallPath;
        }

        return ReadDestinationFolderFromCurrentDirectory();
    }

    public static string? ReadDestinationFolderFromCurrentDirectory()
    {
        if (MainCore.HasPackagePath)
        {
            return MainCore.PackageDefaultInstallPath;
        }

        return GetUpperXwaDirectory(GetInstallerPath());
    }

    public static string? GetUpperXwaDirectory(string? path)
    {
        for (int i = 0; i < 2; i++)
        {
            if (path is null)
            {
                break;
            }

            path = Path.GetDirectoryName(path);

            if (path is null)
            {
                break;
            }

            if (IsXWADirectory(path) && IsXWAExeVersion202(path))
            {
                return path;
            }
        }

        return null;
    }

    public static string? ReadDestinationFolderFromRegistry()
    {
        // The registry only exists on Windows. Use OperatingSystem.IsWindows()
        // (not PlatformInfo.IsWindows) so the platform analyzer recognises the
        // guard and does not flag the Windows-only call below.
        if (!OperatingSystem.IsWindows())
        {
            return null;
        }

        string? text = RegistryHelpers.ReadXwaInstallPath();

        if (string.IsNullOrEmpty(text))
        {
            return null;
        }

        return IsXWADirectory(text) && IsXWAExeVersion202(text) ? text : null;
    }

    public static bool IsXWADirectory(string? directory)
    {
        if (string.IsNullOrEmpty(directory) || !Directory.Exists(directory))
        {
            return false;
        }

        return _xwaRequiredFiles.All(path => ResolvePathIgnoringCase(directory, path) is not null);
    }

    /// <summary>
    /// Resolves a path relative to <paramref name="root"/> by matching each
    /// segment case-insensitively, returning the real on-disk path.
    /// </summary>
    /// <remarks>
    /// Windows is case-insensitive, but Linux and macOS are not, so a GOG/Steam
    /// install (e.g. "XWINGALLIANCE.EXE", "FLIGHTMODELS/SPACECRAFT0.LST") would
    /// otherwise fail validation and patching. This never renames or writes
    /// anything: it only reports where the file actually lives.
    /// </remarks>
    /// <returns>The existing path, or null when no case-insensitive match exists.</returns>
    public static string? ResolvePathIgnoringCase(string root, string relativePath)
    {
        if (string.IsNullOrEmpty(root) || string.IsNullOrEmpty(relativePath))
        {
            return null;
        }

        string path = ResolveTargetIgnoringCase(root, relativePath);
        return File.Exists(path) ? path : null;
    }

    /// <summary>
    /// Like <see cref="ResolvePathIgnoringCase"/>, but for a file or folder that may not
    /// exist yet: the part that exists keeps its on-disk spelling and the rest is added
    /// as written.
    /// </summary>
    /// <remarks>
    /// Without this, installing "FlightModels/New.opt" into a game that has
    /// "FLIGHTMODELS" would create a second folder next to it.
    /// </remarks>
    public static string ResolveTargetIgnoringCase(string root, string relativePath)
    {
        string current = root;

        foreach (string segment in relativePath.Split('/', '\\'))
        {
            if (segment.Length == 0)
            {
                continue;
            }

            // Prefer an exact match so a case-sensitive volume keeps its own
            // casing; only fall back to a case-insensitive match.
            string exact = Path.Combine(current, segment);

            if (File.Exists(exact) || Directory.Exists(exact) || !Directory.Exists(current))
            {
                current = exact;
                continue;
            }

            current = Directory
                .EnumerateFileSystemEntries(current)
                .FirstOrDefault(entry => string.Equals(Path.GetFileName(entry), segment, StringComparison.OrdinalIgnoreCase))
                ?? exact;
        }

        return current;
    }

    /// <summary>
    /// Enumerates files whose name matches <paramref name="fileName"/>
    /// case-insensitively, recursively. <see cref="Directory.EnumerateFiles(string, string, SearchOption)"/>
    /// is case-sensitive on Linux/macOS, so an exact-case pattern misses files.
    /// </summary>
    private static IEnumerable<string> EnumerateFilesIgnoringCase(string directory, string fileName)
    {
        IEnumerable<string> files;

        try
        {
            files = Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories);
        }
        catch
        {
            yield break;
        }

        foreach (string file in files)
        {
            if (string.Equals(Path.GetFileName(file), fileName, StringComparison.OrdinalIgnoreCase))
            {
                yield return file;
            }
        }
    }

    public static bool IsXWAExeVersion202(string? directory)
    {
        if (string.IsNullOrEmpty(directory) || !Directory.Exists(directory))
        {
            return false;
        }

        string? exePath = ResolvePathIgnoringCase(directory, "XWingAlliance.exe");

        if (exePath is null)
        {
            return false;
        }

        try
        {
            // FileVersionInfo finds no version in a native program outside Windows.
            string? version = PlatformInfo.IsWindows
                ? FileVersionInfo.GetVersionInfo(exePath).ProductVersion
                : ExeVersion.ReadProductVersion(exePath);

            return version == "2.02.00";
        }
        catch
        {
            // Unreadable or damaged: treat the version as unknown.
            return false;
        }
    }

    public static bool IsSteamDirectory(string? directory)
    {
        if (string.IsNullOrEmpty(directory))
        {
            return false;
        }

        bool flag = directory.IndexOf(Path.DirectorySeparatorChar + "Steam" + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) != -1;
        bool flag2 = directory.IndexOf(Path.DirectorySeparatorChar + "steamapps" + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) != -1;
        return flag || flag2;
    }

    public static bool DoesXWADirectoryReferenceValidXWingDirectory(string xwaDirectory)
    {
        string? text = ReadXWingDirectorySetting(xwaDirectory);
        return text is not null && IsXWingDirectory(text);
    }

    public static string? ReadXWingDirectorySetting(string xwaDirectory)
    {
        string[] array = ReadCompanionSetting(xwaDirectory, XWingSettingsFileName);
        return array.Length < 1 ? null : array[0];
    }

    public static string[] ReadXWingSettings(string xwaDirectory)
        => ReadCompanionSetting(xwaDirectory, XWingSettingsFileName);

    public static void WriteXWingSettings(string xwaDirectory, string? xwingDirectory)
        => WriteCompanionSetting(xwaDirectory, XWingSettingsFileName, xwingDirectory);

    public static bool IsXWingDirectory(string? directory)
        => IsGameDirectory(directory, "XWing95.exe", XWingExeSignatureOffset, _xWingExeSignature);

    public static bool DoesXWADirectoryReferenceValidTieFighterDirectory(string xwaDirectory)
    {
        string? text = ReadTieFighterDirectorySetting(xwaDirectory);
        return text is not null && IsTieFighterDirectory(text);
    }

    public static string? ReadTieFighterDirectorySetting(string xwaDirectory)
    {
        string[] array = ReadCompanionSetting(xwaDirectory, TieFighterSettingsFileName);
        return array.Length < 1 ? null : array[0];
    }

    public static string[] ReadTieFighterSettings(string xwaDirectory)
        => ReadCompanionSetting(xwaDirectory, TieFighterSettingsFileName);

    public static void WriteTieFighterSettings(string xwaDirectory, string? tieDirectory)
        => WriteCompanionSetting(xwaDirectory, TieFighterSettingsFileName, tieDirectory);

    public static bool IsTieFighterDirectory(string? directory)
        => IsGameDirectory(directory, "Tie95.exe", TieFighterExeSignatureOffset, _tieFighterExeSignature);

    public static bool DoesXWADirectoryReferenceValidXWingVsTieFighterDirectory(string xwaDirectory)
    {
        string? text = ReadXWingVsTieFighterDirectorySetting(xwaDirectory);
        return text is not null && IsXWingVsTieFighterDirectory(text);
    }

    public static string? ReadXWingVsTieFighterDirectorySetting(string xwaDirectory)
    {
        string[] array = ReadCompanionSetting(xwaDirectory, XWingVsTieFighterSettingsFileName);
        return array.Length < 1 ? null : array[0];
    }

    public static string[] ReadXWingVsTieFighterSettings(string xwaDirectory)
        => ReadCompanionSetting(xwaDirectory, XWingVsTieFighterSettingsFileName);

    public static void WriteXWingVsTieFighterSettings(string xwaDirectory, string? xvtDirectory)
        => WriteCompanionSetting(xwaDirectory, XWingVsTieFighterSettingsFileName, xvtDirectory);

    /// <summary>
    /// X-Wing Vs. TIE Fighter only has a loose signature (no fixed offset), so it
    /// is scanned for rather than read at an offset. The exe lives anywhere in the
    /// tree, so this is a recursive search.
    /// </summary>
    public static bool IsXWingVsTieFighterDirectory(string? directory)
    {
        if (string.IsNullOrEmpty(directory) || !Directory.Exists(directory))
        {
            return false;
        }

        foreach (string item in EnumerateFilesIgnoringCase(directory, "z_xvt__.exe"))
        {
            try
            {
                if (Helpers.Search(File.ReadAllBytes(item), _xWingVsTieFighterExeSignature) != -1)
                {
                    return true;
                }
            }
            catch
            {
                // Unreadable file: treat as "not a match".
            }
        }

        return false;
    }

    /// <summary>
    /// True when <paramref name="directory"/> contains <paramref name="exeName"/>
    /// (case-insensitively, recursively) and that file carries the game's version
    /// signature at the expected offset.
    /// </summary>
    private static bool IsGameDirectory(string? directory, string exeName, long offset, byte[] signature)
    {
        if (string.IsNullOrEmpty(directory) || !Directory.Exists(directory))
        {
            return false;
        }

        foreach (string item in EnumerateFilesIgnoringCase(directory, exeName))
        {
            if (IsExeWithSignature(item, offset, signature))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsExeWithSignature(string filename, long offset, byte[] signature)
    {
        try
        {
            var fileInfo = new FileInfo(filename);

            if (fileInfo.Length < offset + signature.Length)
            {
                return false;
            }

            using FileStream fileStream = fileInfo.OpenRead();
            fileStream.Seek(offset, SeekOrigin.Begin);
            byte[] array = new byte[signature.Length];
            fileStream.ReadExactly(array, 0, signature.Length);
            return array.SequenceEqual(signature);
        }
        catch
        {
            return false;
        }
    }

    private static string[] ReadCompanionSetting(string xwaDirectory, string fileName)
    {
        string path = Path.Combine(xwaDirectory, fileName);
        return File.Exists(path) ? File.ReadAllLines(path, _encoding) : Array.Empty<string>();
    }

    private static void WriteCompanionSetting(string xwaDirectory, string fileName, string? value)
    {
        string path = Path.Combine(xwaDirectory, fileName);
        File.WriteAllLines(path, new[] { value ?? string.Empty }, _encoding);
    }
}
