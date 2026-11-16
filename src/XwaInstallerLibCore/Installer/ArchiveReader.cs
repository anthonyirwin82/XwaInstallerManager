using System.IO.Compression;
using XwaInstallerLibCore.Platform;

namespace XwaInstallerLibCore.Installer;

/// <summary>
/// Reads a package component archive (one of the ".zip" entries) and classifies
/// each entry into the three buckets the installer needs: script lines, ".202"
/// patch payloads, and files to copy.
/// </summary>
internal sealed class ArchiveReader
{
    /// <summary>Files larger than this report progress to the console.</summary>
    public const long ProgressThreshold = 33554432;

    /// <summary>Overwrite marker folder: always replace the existing file.</summary>
    private const string OverwriteOnRoot = "OverwriteOn";

    /// <summary>Overwrite marker folder: replace only when the package file is newer.</summary>
    private const string OverwriteIfNewerRoot = "OverwriteIfNewer";

    /// <summary>Folder names that are not part of the installed path.</summary>
    public static readonly string[] FileRoots = { OverwriteOnRoot, OverwriteIfNewerRoot };

    private readonly IPackageSource _packageSource;
    private readonly PackageInstallerContext _context;
    private readonly IInstallerLog _log;

    public ArchiveReader(IPackageSource packageSource, PackageInstallerContext context, IInstallerLog log)
    {
        _packageSource = packageSource;
        _context = context;
        _log = log;
    }

    /// <summary>
    /// Reads the component archive once and returns the script lines, the patch
    /// files and the list of entries that need copying.
    /// </summary>
    public ArchiveContents Read(string componentPath)
    {
        var contents = new ArchiveContents();

        // One open for both the entry count and the processing pass: opening the
        // component again would re-read its central directory (and, for a nested
        // component, re-inflate the inner stream).
        using ZipArchive archive = _packageSource.OpenZip(componentPath);

        int total = archive.Entries.Count(entry => !entry.IsDirectory());

        _log.AddText("Archive progress");

        int index = 0;

        foreach (ZipArchiveEntry entry in archive.Entries)
        {
            if (entry.IsDirectory())
            {
                continue;
            }

            _log.UpdateLastProgress("Archive", index, total);
            index++;

            string fullName = entry.FullName;
            string? directoryName = Path.GetDirectoryName(fullName);
            string extension = Path.GetExtension(fullName);

            if (string.Equals(fullName, "script.txt", StringComparison.OrdinalIgnoreCase))
            {
                contents.ScriptLines.AddRange(ReadScriptFileEntry(entry));
            }
            else if (string.IsNullOrEmpty(directoryName) && string.Equals(extension, ".202", StringComparison.OrdinalIgnoreCase))
            {
                contents.PatchFiles[fullName] = ReadBinaryEntry(entry);
            }
            else if (IsNewFile(entry))
            {
                contents.InstallFiles.Add(fullName);
            }
        }

        _log.UpdateLastProgress("Archive", total, total);
        _log.RemoveLastItem();

        return contents;
    }

    /// <summary>
    /// Removes a leading <c>OverwriteOn</c>/<c>OverwriteIfNewer</c> folder from an
    /// entry path, since those markers control overwrite behaviour, not location.
    /// </summary>
    public static string FilePathRemoveRoot(string fileRoot, string filename)
    {
        foreach (string root in FileRoots)
        {
            if (string.Equals(fileRoot, root, StringComparison.OrdinalIgnoreCase))
            {
                return filename;
            }
        }

        return Path.Combine(fileRoot, filename);
    }

    private bool IsNewFile(ZipArchiveEntry entry)
    {
        Tuple<string, string> tuple = Helpers.SplitPath(entry.FullName);
        string item = tuple.Item1;
        string filename = FilePathRemoveRoot(item, tuple.Item2);
        DateTime? dateTime = entry.LastWriteTime.UtcDateTime;
        string xwaFilename = _context.GetXwaFilename(filename);
        bool flag;

        if (File.Exists(xwaFilename))
        {
            if (string.Equals(item, OverwriteOnRoot, StringComparison.OrdinalIgnoreCase))
            {
                flag = true;
            }
            else if (string.Equals(item, OverwriteIfNewerRoot, StringComparison.OrdinalIgnoreCase))
            {
                DateTime lastWriteTimeUtc = File.GetLastWriteTimeUtc(xwaFilename);
                flag = dateTime is not null ? lastWriteTimeUtc < dateTime.Value : true;
            }
            else
            {
                flag = true;
            }
        }
        else
        {
            flag = true;
        }

        if (flag && File.Exists(xwaFilename))
        {
            bool reportProgress = entry.Length > ProgressThreshold;

            if (entry.Length != 0L)
            {
                using Stream a = entry.Open();
                using FileStream a2 = File.OpenRead(xwaFilename);

                if (reportProgress)
                {
                    _log.AddText("Read file");
                }

                if (Helpers.StreamsEqual(a, a2, progress))
                {
                    flag = false;
                }

                if (reportProgress)
                {
                    _log.RemoveLastItem();
                }
            }
            else
            {
                using FileStream fileStream = File.OpenRead(xwaFilename);

                if (fileStream.Length == 0L)
                {
                    flag = false;
                }
            }

            void progress(long length)
            {
                if (reportProgress)
                {
                    _log.UpdateLastText("Read file " + Helpers.StrFormatByteSize(length) + " / " + Helpers.StrFormatByteSize(entry.Length));
                }
            }
        }

        return flag;
    }

    private static IList<string> ReadScriptFileEntry(ZipArchiveEntry entry)
    {
        var list = new List<string>();

        if (entry.Length == 0L)
        {
            return list;
        }

        // Scripts are legacy Windows-1252 text, like every other XWA data file; the
        // StreamReader default of UTF-8 would turn non-ASCII path arguments into
        // replacement characters and break the commands that use them.
        using var streamReader = new StreamReader(entry.Open(), Encodings.Windows1252);

        while (!streamReader.EndOfStream)
        {
            string? text = streamReader.ReadLine();

            if (!string.IsNullOrEmpty(text) &&
                !text.StartsWith(';') &&
                !text.StartsWith('#') &&
                !text.StartsWith("//", StringComparison.Ordinal))
            {
                list.Add(text);
            }
        }

        return list;
    }

    private static byte[] ReadBinaryEntry(ZipArchiveEntry entry)
    {
        if (entry.Length == 0L)
        {
            return Array.Empty<byte>();
        }

        using var memoryStream = new MemoryStream();
        using (Stream stream = entry.Open())
        {
            stream.CopyTo(memoryStream);
        }

        return memoryStream.ToArray();
    }
}

/// <summary>The result of reading one component archive.</summary>
internal sealed class ArchiveContents
{
    public List<string> ScriptLines { get; } = new();

    public Dictionary<string, byte[]> PatchFiles { get; } = new(StringComparer.OrdinalIgnoreCase);

    public List<string> InstallFiles { get; } = new();
}
