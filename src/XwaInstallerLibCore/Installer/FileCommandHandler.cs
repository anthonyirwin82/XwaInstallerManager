using XwaInstallerLibCore.IO;

namespace XwaInstallerLibCore.Installer;

/// <summary>Script commands that copy, move, delete or patch whole files.</summary>
internal sealed class FileCommandHandler
{
    /// <summary>Matches ".OPT" for "opt" on every platform, as Windows does.</summary>
    private static readonly EnumerationOptions _anyCase = new()
    {
        MatchCasing = MatchCasing.CaseInsensitive,
        MatchType = MatchType.Win32,
        AttributesToSkip = 0,
        IgnoreInaccessible = false
    };

    private readonly PackageInstallerContext _context;

    public FileCommandHandler(PackageInstallerContext context)
    {
        _context = context;
    }

    public void ApplyPatch(string[] lineParts, IReadOnlyDictionary<string, byte[]> patchFiles)
    {
        ScriptArgs.Require(lineParts, 3);

        string key = lineParts[1];
        string targetFilename = lineParts[2];

        // A bare indexer would throw KeyNotFoundException, which surfaces as an
        // opaque "given key was not present" message. Name the missing member
        // instead: a ".202" that is not at the archive root never gets loaded.
        if (!patchFiles.TryGetValue(key, out byte[]? patchData))
        {
            throw new InvalidOperationException(
                $"Patch '{key}' was not found in the package. Patch files must be at the archive root.");
        }

        _context.GetOrAddBinaryFile(targetFilename).ApplyPatch(patchData);
    }

    public void RenameFile(string[] lineParts)
    {
        ScriptArgs.Require(lineParts, 3);

        string from = lineParts[1];
        string to = lineParts[2];
        string source = _context.GetXwaFilename(from);
        string destination = _context.GetXwaFilename(to);

        if (!File.Exists(source))
        {
            return;
        }

        if (!string.Equals(from, to, StringComparison.OrdinalIgnoreCase))
        {
            _context.BackupFileIfExist(from);
            _context.BackupFileIfExist(to);
        }

        IOHelpers.RenameDirectoryFile(_context.XwaDirectory, source, destination);
    }

    public void CopyFile(string[] lineParts)
    {
        ScriptArgs.Require(lineParts, 3);

        string from = lineParts[1];
        string to = lineParts[2];
        string source = _context.GetXwaFilename(from);
        string destination = _context.GetXwaFilename(to);
        _context.BackupFileIfExist(to);
        FileSystemSafe.CopyFilePreservingTimes(source, destination);
    }

    public void DeleteFile(string[] lineParts)
    {
        ScriptArgs.Require(lineParts, 2);

        string filename = lineParts[1];
        string target = _context.GetXwaFilename(filename);
        _context.BackupFileIfExist(filename);
        File.Delete(target);
    }

    public void CopyFilesWithExtension(string[] lineParts)
    {
        ScriptArgs.Require(lineParts, 4);

        string from = lineParts[1];
        string to = lineParts[2];
        string extension = ScriptArgs.Extension(lineParts[3]);
        string sourceDirectory = _context.GetXwaFilename(from);

        foreach (string? name in Directory.EnumerateFiles(sourceDirectory, "*" + extension, _anyCase)
                     .Select(Path.GetFileName).ToList())
        {
            if (name is null)
            {
                continue;
            }

            string source = _context.GetXwaFilename(Path.Combine(from, name));
            string destination = _context.GetXwaFilename(Path.Combine(to, name));
            _context.BackupFileIfExist(Path.Combine(to, name));
            FileSystemSafe.CopyFilePreservingTimes(source, destination);
        }
    }

    public void MoveFilesWithExtension(string[] lineParts)
    {
        ScriptArgs.Require(lineParts, 4);

        string from = lineParts[1];
        string to = lineParts[2];
        string extension = ScriptArgs.Extension(lineParts[3]);
        string sourceDirectory = _context.GetXwaFilename(from);
        string destinationDirectory = _context.GetXwaFilename(to);

        if (string.Equals(sourceDirectory, destinationDirectory, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        foreach (string? name in Directory.EnumerateFiles(sourceDirectory, "*" + extension, _anyCase)
                     .Select(Path.GetFileName).ToList())
        {
            if (name is null)
            {
                continue;
            }

            string relativeFrom = Path.Combine(from, name);
            string relativeTo = Path.Combine(to, name);
            string source = _context.GetXwaFilename(relativeFrom);
            string destination = _context.GetXwaFilename(relativeTo);

            if (!File.Exists(source))
            {
                continue;
            }

            _context.BackupFileIfExist(relativeFrom);
            _context.BackupFileIfExist(relativeTo);

            DateTime creationTime = File.GetCreationTime(source);
            DateTime lastWriteTime = File.GetLastWriteTime(source);
            File.Delete(destination);
            File.Move(source, destination);
            File.SetCreationTime(destination, creationTime);
            File.SetLastWriteTime(destination, lastWriteTime);
        }
    }

    public void DeleteFilesWithExtension(string[] lineParts)
    {
        ScriptArgs.Require(lineParts, 3);

        string directory = lineParts[1];
        string extension = ScriptArgs.Extension(lineParts[2]);

        foreach (string? name in Directory.EnumerateFiles(_context.GetXwaFilename(directory), "*" + extension, SearchOption.TopDirectoryOnly)
                     .Select(Path.GetFileName).ToList())
        {
            if (name is null)
            {
                continue;
            }

            _context.BackupFileIfExist(name);
            File.Delete(_context.GetXwaFilename(name));
        }
    }
}
