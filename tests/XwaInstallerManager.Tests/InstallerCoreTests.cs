using System.IO.Compression;
using Xunit;
using XwaInstallerLibCore;
using XwaInstallerLibCore.IO;

namespace XwaInstallerManager.Tests;

/// <summary>
/// Tests for the installer building blocks: the installer log model, the script
/// dispatcher, the zip extractor and the package-source abstraction.
/// </summary>
public class InstallerCoreTests
{
    [Fact]
    public void InstallerLog_UpdateLastText_ReplacesLastEntry()
    {
        var log = new InstallerLog();

        log.AddText("first");
        log.AddText("second");
        log.UpdateLastText("second (done)");

        Assert.Equal(2, log.Entries.Count);
        Assert.Equal("first", log.Entries[0].Text);
        Assert.Equal("second (done)", log.Entries[1].Text);
    }

    [Fact]
    public void InstallerLog_UpdateLastProgress_UpdatesExistingRow()
    {
        var log = new InstallerLog();

        log.AddProgress("Archive", 0, 10);
        log.UpdateLastProgress("Archive", 5, 10);

        var progress = Assert.IsType<InstallerLogProgress>(Assert.Single(log.Entries));
        Assert.Equal(5, progress.Position);
        Assert.Equal(10, progress.Count);
        Assert.Equal("Archive: 50.0 % [5/10]", progress.ToString());
    }

    [Fact]
    public void InstallerLog_RemoveLastItem_EmptyLogIsSafe()
    {
        var log = new InstallerLog();

        log.RemoveLastItem();

        Assert.Empty(log.Entries);
    }

    [Fact]
    public void ScriptDispatcher_UnknownCommandIsSkipped()
    {
        string root = TestPaths.CreateTempDirectory();

        try
        {
            string packagePath = CreateScriptPackage(root, "NotARealCommand \"x\"", "CreateDirectory \"created\"");

            var installer = CreateInstaller(root);
            installer.InstallPackage(packagePath);

            Assert.True(Directory.Exists(Path.Combine(installer.Context.XwaDirectory, "created")));
        }
        finally
        {
            TestPaths.TryDelete(root);
        }
    }

    [Fact]
    public void ScriptDispatcher_ReportsBadLineNumberInError()
    {
        string root = TestPaths.CreateTempDirectory();

        try
        {
            // CreateDirectory expects one argument.
            string packagePath = CreateScriptPackage(root, "CreateDirectory");

            var installer = CreateInstaller(root);

            var ex = Assert.Throws<InvalidOperationException>(() => installer.InstallPackage(packagePath));
            Assert.Contains("line 1", ex.Message);
            Assert.Contains("CreateDirectory", ex.Message);
        }
        finally
        {
            TestPaths.TryDelete(root);
        }
    }

    [Fact]
    public void ScriptDispatcher_IfExistVariantSkipsMissingFile()
    {
        string root = TestPaths.CreateTempDirectory();

        try
        {
            string packagePath = CreateScriptPackage(root, "AppendLineIfExist \"missing.txt\" \"line\"");

            var installer = CreateInstaller(root);
            installer.InstallPackage(packagePath);
            installer.Close();

            Assert.False(File.Exists(Path.Combine(installer.Context.XwaDirectory, "missing.txt")));
        }
        finally
        {
            TestPaths.TryDelete(root);
        }
    }

    [Fact]
    public void ZipExtractor_RejectsZipSlipEntry()
    {
        string root = TestPaths.CreateTempDirectory();

        try
        {
            string zipPath = Path.Combine(root, "slip.zip");

            using (var stream = File.Create(zipPath))
            using (var archive = new ZipArchive(stream, ZipArchiveMode.Create))
            {
                ZipArchiveEntry entry = archive.CreateEntry("../escaped.txt");
                using var writer = new StreamWriter(entry.Open());
                writer.Write("escaped");
            }

            using ZipArchive read = ZipFile.OpenRead(zipPath);

            Assert.Throws<IOException>(() => ZipExtractor.Extract(read, Path.Combine(root, "out")));
            Assert.False(File.Exists(Path.Combine(root, "escaped.txt")));
        }
        finally
        {
            TestPaths.TryDelete(root);
        }
    }

    [Fact]
    public void ZipExtractor_StripsSingleRootFolder()
    {
        string root = TestPaths.CreateTempDirectory();

        try
        {
            string zipPath = Path.Combine(root, "tool.zip");

            using (var stream = File.Create(zipPath))
            using (var archive = new ZipArchive(stream, ZipArchiveMode.Create))
            {
                ZipArchiveEntry entry = archive.CreateEntry("tool/readme.txt");
                using var writer = new StreamWriter(entry.Open());
                writer.Write("hello");
            }

            string destination = Path.Combine(root, "out");
            using ZipArchive read = ZipFile.OpenRead(zipPath);

            int files = ZipExtractor.Extract(read, destination, new ExtractOptions { StripSingleRoot = true });

            Assert.Equal(1, files);
            Assert.Equal("hello", File.ReadAllText(Path.Combine(destination, "readme.txt")));
        }
        finally
        {
            TestPaths.TryDelete(root);
        }
    }

    [Fact]
    public void PackageSource_FolderBackedExistsAndReads()
    {
        string root = TestPaths.CreateTempDirectory();

        try
        {
            File.WriteAllText(Path.Combine(root, "Package.json"), "{\"name\":\"x\"}");

            IPackageSource source = PackageSource.From(root);

            Assert.True(source.IsAvailable);
            Assert.True(source.Exists("Package.json"));
            Assert.False(source.Exists("missing.json"));
            Assert.Equal("{\"name\":\"x\"}", source.ReadAllText("Package.json"));
        }
        finally
        {
            TestPaths.TryDelete(root);
        }
    }

    [Fact]
    public void ScriptFile_IsReadAsWindows1252()
    {
        string root = TestPaths.CreateTempDirectory();

        try
        {
            // 0xE9 is 'é' in Windows-1252 but an invalid lone UTF-8 byte, so a
            // UTF-8 read would turn it into U+FFFD and the directory name would miss.
            string zipPath = Path.Combine(root, "component.zip");

            using (var stream = File.Create(zipPath))
            using (var archive = new ZipArchive(stream, ZipArchiveMode.Create))
            {
                ZipArchiveEntry entry = archive.CreateEntry("script.txt");
                using var writer = new StreamWriter(entry.Open(), System.Text.Encoding.Latin1);
                writer.Write("CreateDirectory \"caf\u00e9\"");
            }

            var installer = CreateInstaller(root);
            installer.InstallPackage(zipPath);

            Assert.True(Directory.Exists(Path.Combine(installer.Context.XwaDirectory, "caf\u00e9")));
        }
        finally
        {
            TestPaths.TryDelete(root);
        }
    }

    [Fact]
    public void ApplyPatch_MissingKey_ReportsThePatchName()
    {
        string root = TestPaths.CreateTempDirectory();

        try
        {
            string zipPath = CreateScriptPackage(root, "ApplyPatch \"missing.202\" \"target.txt\"");
            var installer = CreateInstaller(root);

            var ex = Assert.Throws<InvalidOperationException>(() => installer.InstallPackage(zipPath));

            Assert.Contains("missing.202", ex.Message);
        }
        finally
        {
            TestPaths.TryDelete(root);
        }
    }

    [Fact]
    public void ZipExtractor_HandlesFileDirectoryCollision()
    {
        string root = TestPaths.CreateTempDirectory();

        try
        {
            string zipPath = Path.Combine(root, "collide.zip");

            using (var stream = File.Create(zipPath))
            using (var archive = new ZipArchive(stream, ZipArchiveMode.Create))
            {
                ZipArchiveEntry dir = archive.CreateEntry("bin/");
                using (dir.Open()) { }

                ZipArchiveEntry file = archive.CreateEntry("bin");
                using var writer = new StreamWriter(file.Open());
                writer.Write("content");
            }

            string destination = Path.Combine(root, "out");
            using ZipArchive read = ZipFile.OpenRead(zipPath);

            ZipExtractor.Extract(read, destination, new ExtractOptions { StripSingleRoot = true });

            Assert.Equal("content", File.ReadAllText(Path.Combine(destination, "bin")));
        }
        finally
        {
            TestPaths.TryDelete(root);
        }
    }

    [Fact]
    public void CopyFilePreservingTimes_KeepsReadOnlyAttribute()
    {
        string root = TestPaths.CreateTempDirectory();

        try
        {
            string source = Path.Combine(root, "source.dat");
            string destination = Path.Combine(root, "dest.dat");

            File.WriteAllText(source, "data");
            File.SetAttributes(source, FileAttributes.ReadOnly);

            FileSystemSafe.CopyFilePreservingTimes(source, destination);

            Assert.True(File.GetAttributes(destination).HasFlag(FileAttributes.ReadOnly));

            File.SetAttributes(destination, FileAttributes.Normal);
        }
        finally
        {
            TestPaths.TryDelete(root);
        }
    }

    private static PackageInstaller CreateInstaller(string root)
    {
        string xwa = Path.Combine(root, "xwa");
        Directory.CreateDirectory(xwa);

        return new PackageInstaller(NullInstallerLog.Instance, PackageSource.From(root), "Test", xwa, disableBackup: true);
    }

    /// <summary>
    /// Builds a component zip containing <c>script.txt</c> with the given lines.
    /// The component is written into <paramref name="root"/>.zip that the caller
    /// then installs by path.
    /// </summary>
    private static string CreateScriptPackage(string root, params string[] scriptLines)
    {
        string zipPath = Path.Combine(root, "component.zip");

        using (var stream = File.Create(zipPath))
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create))
        {
            ZipArchiveEntry entry = archive.CreateEntry("script.txt");
            using var writer = new StreamWriter(entry.Open());
            writer.Write(string.Join('\n', scriptLines));
        }

        return zipPath;
    }
}
