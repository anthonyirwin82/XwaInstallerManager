using System.IO.Compression;
using Xunit;
using XwaInstallerLibCore;

namespace XwaInstallerManager.Tests;

/// <summary>
/// Packages are written on Windows. Their spelling of a folder ("FlightModels") and
/// their "\" separators must land in the folder the game already has ("FLIGHTMODELS").
/// </summary>
public class PackagePathCaseTests : IDisposable
{
    private readonly string _root = TestPaths.CreateTempDirectory();
    private readonly string _game;

    public PackagePathCaseTests()
    {
        _game = Path.Combine(_root, "game");
        Write("FLIGHTMODELS/OLD.OPT", "old");
        Write("STRINGS.TXT", "strings");
    }

    public void Dispose() => TestPaths.TryDelete(_root);

    [Fact]
    public void NewFile_GoesIntoTheExistingFolder()
    {
        Install("", ("FlightModels/New.opt", "new"));

        AssertFiles("FLIGHTMODELS/New.opt", "FLIGHTMODELS/OLD.OPT", "STRINGS.TXT");
    }

    [Fact]
    public void NewSubfolder_GoesIntoTheExistingFolder()
    {
        Install("", ("FlightModels/Effects/New.dat", "new"));

        AssertFiles("FLIGHTMODELS/Effects/New.dat", "FLIGHTMODELS/OLD.OPT", "STRINGS.TXT");
    }

    [Fact]
    public void ScriptCanUseGameFiles_AfterThePackageAddedItsOwn()
    {
        Install("CopyFile \"FlightModels/Old.opt\" \"FlightModels/Copy.opt\"", ("FlightModels/New.opt", "new"));

        AssertFiles("FLIGHTMODELS/Copy.opt", "FLIGHTMODELS/New.opt", "FLIGHTMODELS/OLD.OPT", "STRINGS.TXT");
        Assert.Equal("old", Read("FLIGHTMODELS/Copy.opt"));
    }

    [Theory]
    [InlineData("CopyFile \"FlightModels\\Old.opt\" \"FlightModels\\Sub\\Copy.opt\"")]
    [InlineData("CreateDirectory \"FlightModels\\Sub\"\nCopyFile \"FlightModels\\Old.opt\" \"FlightModels\\Sub\\Copy.opt\"")]
    public void Backslash_IsAFolderSeparator(string script)
    {
        Install(script);

        AssertFiles("FLIGHTMODELS/OLD.OPT", "FLIGHTMODELS/Sub/Copy.opt", "STRINGS.TXT");
    }

    [Fact]
    public void BackslashInArchiveEntry_IsAFolderSeparator()
    {
        Install("", ("OverwriteOn\\Empty\\", ""), ("OverwriteOn\\FlightModels\\New.opt", "new"));

        AssertFiles("FLIGHTMODELS/New.opt", "FLIGHTMODELS/OLD.OPT", "STRINGS.TXT");
    }

    [Fact]
    public void DeleteDirectory_FindsTheExistingFolder()
    {
        Install("DeleteDirectory \"FlightModels\"");

        AssertFiles("STRINGS.TXT");
    }

    [Fact]
    public void RenameDirectory_FindsTheExistingFolder()
    {
        Install("RenameDirectory \"FlightModels\" \"Renamed\"");

        AssertFiles("Renamed/OLD.OPT", "STRINGS.TXT");
    }

    [Theory]
    [InlineData("RenameDirectory \"FLIGHTMODELS\" \"FlightModels\"")]
    [InlineData("ReplaceDirectory \"FLIGHTMODELS\" \"FlightModels\"")]
    public void FolderReplacedByItself_KeepsItsFiles(string script)
    {
        Install(script);

        AssertFiles("FLIGHTMODELS/OLD.OPT", "STRINGS.TXT");
        Assert.Equal("old", Read("FLIGHTMODELS/OLD.OPT"));
    }

    [Fact]
    public void CopyDirectory_OverwritesFilesThatDifferInCase()
    {
        Install("CopyDirectory \"Source\" \"FlightModels\"", ("Source/Old.opt", "updated"), ("Source/Sub/a.txt", "a"));

        AssertFiles("FLIGHTMODELS/OLD.OPT", "FLIGHTMODELS/Sub/a.txt", "STRINGS.TXT", "Source/Old.opt", "Source/Sub/a.txt");
        Assert.Equal("updated", Read("FLIGHTMODELS/OLD.OPT"));
    }

    [Fact]
    public void CopyFilesWithExtension_IgnoresCase()
    {
        Install("CopyFilesWithExtension \"FlightModels\" \"Copied\" \"opt\"");

        AssertFiles("Copied/OLD.OPT", "FLIGHTMODELS/OLD.OPT", "STRINGS.TXT");
    }

    [Fact]
    public void MoveFilesWithExtension_IgnoresCase()
    {
        Install("CreateDirectory \"Moved\"\nMoveFilesWithExtension \"FlightModels\" \"Moved\" \"opt\"");

        AssertFiles("Moved/OLD.OPT", "STRINGS.TXT");
    }

    [Fact]
    public void Backup_IsNotReplacedWhenALaterStepSpellsThePathDifferently()
    {
        // Backups only cover files that predate the install.
        File.SetLastWriteTime(Path.Combine(_game, "STRINGS.TXT"), DateTime.Now.AddDays(-2));

        var installer = new PackageInstaller(NullInstallerLog.Instance, PackageSource.From(_root), "Test", _game, disableBackup: false);
        installer.Context.BackupFileIfExist("Strings.txt");
        File.WriteAllText(Path.Combine(_game, "STRINGS.TXT"), "modified");
        File.SetLastWriteTime(Path.Combine(_game, "STRINGS.TXT"), DateTime.Now.AddDays(-1));
        installer.Context.BackupFileIfExist("strings.TXT");

        string backup = Assert.Single(Directory.GetFiles(installer.Context.BackupDirectory));
        Assert.Equal("strings", File.ReadAllText(backup));
    }

    private void Install(string script, params (string Name, string Content)[] files)
    {
        string path = Path.Combine(_root, "component.zip");

        using (ZipArchive archive = ZipFile.Open(path, ZipArchiveMode.Create))
        {
            foreach ((string name, string content) in files.Append(("script.txt", script)))
            {
                using var writer = new StreamWriter(archive.CreateEntry(name).Open());
                writer.Write(content);
            }
        }

        var installer = new PackageInstaller(NullInstallerLog.Instance, PackageSource.From(_root), "Test", _game, disableBackup: true);
        installer.InstallPackage(path);
        installer.Close();
    }

    private void Write(string relative, string content)
    {
        string path = Path.Combine(_game, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
    }

    private string Read(string relative) => File.ReadAllText(Path.Combine(_game, relative));

    private void AssertFiles(params string[] expected)
    {
        string[] actual = Directory.EnumerateFiles(_game, "*", SearchOption.AllDirectories)
            .Select(path => Path.GetRelativePath(_game, path).Replace(Path.DirectorySeparatorChar, '/'))
            .Order(StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(expected, actual);
    }
}
