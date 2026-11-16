using System.IO.Compression;
using XwaInstallerLibCore.Installer;

namespace XwaInstallerLibCore;

internal class PackageInstaller
{
    private readonly IInstallerLog _log;

    private readonly IPackageSource _packageSource;

    private readonly ArchiveReader _archiveReader;

    private readonly PackageInstallerServices _services;

    public PackageInstallerContext Context { get; }

    public bool CreateDesktopShortcuts { get; set; }

    public IPackageSource PackageSource => _packageSource;

    public PackageInstaller(ConsoleWindow? setupConsole, string name, string xwaDirectory, bool disableBackup)
        : this(setupConsole is null ? NullInstallerLog.Instance : new WindowInstallerLog(setupConsole), XwaInstallerLibCore.PackageSource.FromMainCore(), name, xwaDirectory, disableBackup)
    {
    }

    public PackageInstaller(IInstallerLog log, IPackageSource packageSource, string name, string xwaDirectory, bool disableBackup)
    {
        if (string.IsNullOrEmpty(name))
        {
            throw new ArgumentNullException(nameof(name));
        }

        if (string.IsNullOrEmpty(xwaDirectory))
        {
            throw new ArgumentNullException(nameof(xwaDirectory));
        }

        _log = log;
        _packageSource = packageSource;
        Context = new PackageInstallerContext(name, xwaDirectory, disableBackup);
        _archiveReader = new ArchiveReader(packageSource, Context, log);

        _services = new PackageInstallerServices(
            Context,
            new DirectoryCommandHandler(Context),
            new TextFileCommandHandler(Context),
            new IniCommandHandler(Context),
            new FileCommandHandler(Context),
            new ShortcutCommandHandler(Context));
    }

    public void Close()
    {
        Context.Close();
    }

    public void InstallPackage(string packagePath)
    {
        ArchiveContents contents = _archiveReader.Read(packagePath);

        InstallFiles(packagePath, contents.InstallFiles);
        InstallScript(contents.ScriptLines, contents.PatchFiles);
    }

    private void InstallFiles(string packagePath, List<string> installFiles)
    {
        if (installFiles.Count == 0)
        {
            return;
        }

        int index = 0;
        _log.AddText("Files progress");

        using (ZipArchive archive = _packageSource.OpenZip(packagePath))
        {
            foreach (ZipArchiveEntry entry in archive.Entries)
            {
                if (entry.IsDirectory()
                    || !string.Equals(entry.FullName, installFiles[index], StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                _log.UpdateLastProgress("Files", index, installFiles.Count);
                InstallFile(entry);
                index++;

                if (index >= installFiles.Count)
                {
                    break;
                }
            }
        }

        _log.UpdateLastProgress("Files", installFiles.Count, installFiles.Count);
        _log.RemoveLastItem();
    }

    private void InstallFile(ZipArchiveEntry entry)
    {
        Tuple<string, string> tuple = Helpers.SplitPath(entry.FullName);
        string filename = ArchiveReader.FilePathRemoveRoot(tuple.Item1, tuple.Item2);
        string xwaFilename = Context.GetXwaFilename(filename);
        Context.BackupFileIfExist(filename);
        Directory.CreateDirectory(Path.GetDirectoryName(xwaFilename)!);

        bool reportProgress = entry.Length > ArchiveReader.ProgressThreshold;

        using (FileStream destination = File.Open(xwaFilename, FileMode.Create, FileAccess.Write))
        {
            if (entry.Length != 0L)
            {
                using Stream source = entry.Open();

                if (reportProgress)
                {
                    _log.AddText("Copy file");
                }

                Helpers.CopyStream(source, destination, progress);

                if (reportProgress)
                {
                    _log.RemoveLastItem();
                }
            }
        }

        File.SetLastWriteTimeUtc(xwaFilename, entry.LastWriteTime.UtcDateTime);

        void progress(long length)
        {
            if (reportProgress)
            {
                _log.UpdateLastText("Copy file " + Helpers.StrFormatByteSize(length) + " / " + Helpers.StrFormatByteSize(entry.Length));
            }
        }
    }

    private void InstallScript(List<string> scriptLines, Dictionary<string, byte[]> patchFiles)
    {
        var dispatcher = new ScriptDispatcher(_services, _log, patchFiles, CreateDesktopShortcuts);
        dispatcher.Run(scriptLines);
    }
}
