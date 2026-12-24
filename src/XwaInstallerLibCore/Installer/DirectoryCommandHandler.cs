namespace XwaInstallerLibCore.Installer;

/// <summary>Directory-touching script commands.</summary>
internal sealed class DirectoryCommandHandler
{
    private readonly PackageInstallerContext _context;

    public DirectoryCommandHandler(PackageInstallerContext context)
    {
        _context = context;
    }

    public void CreateDirectory(string[] lineParts)
    {
        ScriptArgs.Require(lineParts, 2);
        Directory.CreateDirectory(_context.GetXwaFilename(lineParts[1]));
    }

    public void RenameDirectory(string[] lineParts)
    {
        ScriptArgs.Require(lineParts, 3);

        string source = _context.GetXwaFilename(lineParts[1]);
        string destination = _context.GetXwaFilename(lineParts[2]);

        if (Directory.Exists(source))
        {
            IOHelpers.RenameDirectory(_context.XwaDirectory, source, destination);
        }
    }

    public void ReplaceDirectory(string[] lineParts)
    {
        ScriptArgs.Require(lineParts, 3);

        string source = _context.GetXwaFilename(lineParts[1]);
        string destination = _context.GetXwaFilename(lineParts[2]);

        // Names that differ only in case resolve to one folder, and replacing it with
        // itself would delete it.
        if (string.Equals(source, destination, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        if (Directory.Exists(source))
        {
            if (Directory.Exists(destination))
            {
                Directory.Delete(destination, true);
            }

            IOHelpers.RenameDirectory(_context.XwaDirectory, source, destination);
        }
    }

    public void CopyDirectory(string[] lineParts)
    {
        ScriptArgs.Require(lineParts, 3);

        string relativeDestination = lineParts[2];
        string source = _context.GetXwaFilename(lineParts[1]);
        string destination = _context.GetXwaFilename(relativeDestination);
        _context.BackupDirectoryIfExist(relativeDestination);

        if (!Directory.Exists(source))
        {
            return;
        }

        if (!Directory.Exists(destination))
        {
            Directory.CreateDirectory(destination);
        }

        foreach (string item in Directory.EnumerateDirectories(source, "*", SearchOption.AllDirectories))
        {
            Directory.CreateDirectory(XwaSettings.ResolveTargetIgnoringCase(destination, item[(source.Length + 1)..]));
        }

        foreach (string item in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
        {
            string target = XwaSettings.ResolveTargetIgnoringCase(destination, item[(source.Length + 1)..]);

            if (Path.GetDirectoryName(target) is { Length: > 0 } parent)
            {
                Directory.CreateDirectory(parent);
            }

            File.Copy(item, target, true);
        }
    }

    public void DeleteDirectory(string[] lineParts)
    {
        ScriptArgs.Require(lineParts, 2);

        string relative = lineParts[1];
        string target = _context.GetXwaFilename(relative);

        if (Directory.Exists(target))
        {
            _context.BackupDirectoryIfExist(relative);
            Directory.Delete(target, true);
        }
    }
}
