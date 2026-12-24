using System.IO.Compression;
using Xunit;
using XwaInstallerLibCore;

namespace XwaInstallerManager.Tests;

/// <summary>
/// A mod package must not be able to write, move or delete anything outside the
/// game folder it is being installed into.
/// </summary>
public class PackagePathGuardTests : IDisposable
{
    private const string EnvironmentVariable = "XWA_TEST_OUTSIDE";

    private readonly string _root = TestPaths.CreateTempDirectory();
    private readonly string _game;
    private readonly string _outside;
    private readonly string _victim;

    public PackagePathGuardTests()
    {
        _game = Path.Combine(_root, "game");
        _outside = Path.Combine(_root, "outside");
        _victim = Path.Combine(_outside, "victim.txt");

        Directory.CreateDirectory(_game);
        Directory.CreateDirectory(_outside);
        File.WriteAllText(_victim, "original");
        File.WriteAllText(Path.Combine(_game, "inside.txt"), "inside");

        Environment.SetEnvironmentVariable(EnvironmentVariable, _outside);
    }

    public void Dispose()
    {
        Environment.SetEnvironmentVariable(EnvironmentVariable, null);
        TestPaths.TryDelete(_root);
    }

    [Theory]
    [InlineData("OverwriteOn/../outside/victim.txt")]
    [InlineData("FlightModels/../../outside/victim.txt")]
    [InlineData("OverwriteOn/%XWA_TEST_OUTSIDE%/victim.txt")]
    public void InstalledFile_CannotLeaveGameFolder(string entryName)
    {
        string package = CreatePackage(("Readme.txt", "ok"), (entryName, "overwritten"));

        Assert.Throws<IOException>(() => CreateInstaller().InstallPackage(package));

        AssertOutsideUntouched();

        // Every entry is checked before the first one is copied.
        Assert.False(File.Exists(Path.Combine(_game, "Readme.txt")));
    }

    [Theory]
    [InlineData("DeleteFile \"../outside/victim.txt\"")]
    [InlineData("DeleteFile \"..\\outside\\victim.txt\"")]
    [InlineData("DeleteFile \"%XWA_TEST_OUTSIDE%/victim.txt\"")]
    [InlineData("DeleteDirectory \"../outside\"")]
    [InlineData("ReplaceDirectory \"FlightModels\" \"../outside\"")]
    [InlineData("CreateDirectory \"../outside/created\"")]
    [InlineData("CopyFile \"inside.txt\" \"../outside/victim.txt\"")]
    [InlineData("CopyFile \"../outside/victim.txt\" \"stolen.txt\"")]
    [InlineData("RenameFile \"inside.txt\" \"../outside/victim.txt\"")]
    [InlineData("CopyDirectory \"FlightModels\" \"../outside/copied\"")]
    [InlineData("CopyFilesWithExtension \".\" \"../outside\" \"txt\"")]
    [InlineData("MoveFilesWithExtension \"../outside\" \"FlightModels\" \"txt\"")]
    [InlineData("AppendLine \"../outside/victim.txt\" \"added\"")]
    [InlineData("SetConfigLine \"../outside/victim.txt\" \"key\" \"value\"")]
    public void ScriptCommand_CannotLeaveGameFolder(string command)
    {
        Directory.CreateDirectory(Path.Combine(_game, "FlightModels"));

        PackageInstaller installer = CreateInstaller();
        string package = CreatePackage(("script.txt", command));

        var ex = Assert.Throws<InvalidOperationException>(() =>
        {
            installer.InstallPackage(package);
            installer.Close();
        });

        Assert.Contains("outside of the game folder", ex.Message);
        AssertOutsideUntouched();
        Assert.False(File.Exists(Path.Combine(_game, "stolen.txt")));
    }

    [Fact]
    public void SiblingFolderSharingThePrefix_IsOutside()
    {
        // "game2" starts with "game", so a bare prefix comparison would let it through.
        string sibling = Path.Combine(_root, "game2");
        Directory.CreateDirectory(sibling);

        Assert.Throws<IOException>(() => CreateInstaller().Context.GetXwaFilename("../game2/file.txt"));
    }

    [Fact]
    public void SiblingFolderDifferingInCase_IsOutsideOnLinux()
    {
        // Only Linux reliably treats "game" and "GAME" as two folders.
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        Assert.Throws<IOException>(() => CreateInstaller().Context.GetXwaFilename("../GAME/file.txt"));
    }

    [Fact]
    public void EnvironmentVariablePointingInsideGameFolder_StillWorks()
    {
        Environment.SetEnvironmentVariable(EnvironmentVariable, _game);

        CreateInstaller().InstallPackage(CreatePackage(("script.txt", "DeleteFile \"%XWA_TEST_OUTSIDE%/inside.txt\"")));

        Assert.False(File.Exists(Path.Combine(_game, "inside.txt")));
    }

    [Fact]
    public void ParentSegmentsThatStayInside_StillWork()
    {
        string expected = Path.Combine(_game, "inside.txt");

        Assert.Equal(expected, Path.GetFullPath(CreateInstaller().Context.GetXwaFilename("FlightModels/../inside.txt")));
    }

    [Fact]
    public void BackupPath_CannotLeaveBackupFolder()
    {
        // Expands to a folder three levels down, so the game path stays inside, but the
        // unexpanded backup path would climb out.
        Environment.SetEnvironmentVariable(EnvironmentVariable, "a/b/c");

        PackageInstallerContext context = CreateInstaller(disableBackup: false).Context;

        Assert.Throws<IOException>(() => context.GetBackupFilename("%XWA_TEST_OUTSIDE%/../../file.txt"));
    }

    [Fact]
    public void ShortcutInsideGameFolder_IsCreated()
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        RunWithSandboxedDesktop(home =>
        {
            PackageInstaller installer = CreateInstaller();
            installer.CreateDesktopShortcuts = true;
            installer.InstallPackage(CreatePackage(("script.txt", "CreateDesktopShortcut \"My Mod\" \"INSIDE.TXT\" \"-x\" \"icon.ico\"")));

            string contents = File.ReadAllText(Path.Combine(home, "My Mod.desktop"));
            Assert.Contains(Path.Combine(_game, "inside.txt"), contents);
        });
    }

    [Fact]
    public void FolderTheUserSymlinked_IsFollowed()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        // A package cannot create symlinks, so one inside the game folder is the
        // user's own choice (e.g. movies kept on another drive).
        string target = Path.Combine(_root, "movies");
        Directory.CreateDirectory(target);
        Directory.CreateSymbolicLink(Path.Combine(_game, "Movies"), target);

        CreateInstaller().InstallPackage(CreatePackage(("Movies/intro.txt", "movie")));

        Assert.Equal("movie", File.ReadAllText(Path.Combine(target, "intro.txt")));
    }

    [Fact]
    public void OrdinaryPackage_InstallsAndBacksUp()
    {
        PackageInstaller installer = CreateInstaller(disableBackup: false);

        // Backups only cover files that predate the install.
        File.SetLastWriteTime(Path.Combine(_game, "inside.txt"), DateTime.Now.AddDays(-1));
        installer.InstallPackage(CreatePackage(
            ("OverwriteOn/inside.txt", "updated"),
            ("FlightModels/New.opt", "model"),
            ("script.txt", "CreateDirectory \"Added\"\nCopyFile \"FlightModels/New.opt\" \"Added/Copy.opt\"")));
        installer.Close();

        Assert.Equal("updated", File.ReadAllText(Path.Combine(_game, "inside.txt")));
        Assert.Equal("model", File.ReadAllText(Path.Combine(_game, "Added", "Copy.opt")));
        Assert.Equal("inside", File.ReadAllText(Path.Combine(installer.Context.BackupDirectory, "inside.txt")));
    }

    [Theory]
    [InlineData("../evil")]
    [InlineData("..\\evil")]
    [InlineData("{root}/evil")]
    public void ShortcutName_CannotContainAPath(string name)
    {
        name = name.Replace("{root}", _root);
        AssertShortcutRejected($"CreateDesktopShortcut \"{name}\" \"inside.txt\" \"-\" \"icon.ico\"");
    }

    [Theory]
    [InlineData("/bin/sh")]
    [InlineData("../outside/victim.txt")]
    [InlineData("%XWA_TEST_OUTSIDE%/victim.txt")]
    public void ShortcutTarget_CannotLeaveGameFolder(string target)
    {
        AssertShortcutRejected($"CreateDesktopShortcut \"Mod\" \"{target}\" \"-\" \"icon.ico\"");
    }

    private void AssertShortcutRejected(string command)
    {
        // Point the desktop and menu folders at the sandbox in case the guard fails.
        // Only Linux honours HOME here; see ShortcutHelpers_CreatesPlatformShortcut.
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        RunWithSandboxedDesktop(_ =>
        {
            PackageInstaller installer = CreateInstaller();
            installer.CreateDesktopShortcuts = true;

            Assert.Throws<InvalidOperationException>(() => installer.InstallPackage(CreatePackage(("script.txt", command))));
            Assert.Empty(Directory.GetFiles(_root, "*.desktop", SearchOption.AllDirectories));
        });
    }

    private void RunWithSandboxedDesktop(Action<string> test)
    {
        string? originalHome = Environment.GetEnvironmentVariable("HOME");
        string? originalData = Environment.GetEnvironmentVariable("XDG_DATA_HOME");
        string home = Path.Combine(_root, "home");
        Directory.CreateDirectory(home);

        try
        {
            Environment.SetEnvironmentVariable("HOME", home);
            Environment.SetEnvironmentVariable("XDG_DATA_HOME", Path.Combine(home, "data"));
            test(home);
        }
        finally
        {
            Environment.SetEnvironmentVariable("HOME", originalHome);
            Environment.SetEnvironmentVariable("XDG_DATA_HOME", originalData);
        }
    }

    private void AssertOutsideUntouched()
    {
        Assert.Equal("original", File.ReadAllText(_victim));
        Assert.Single(Directory.GetFiles(_outside, "*", SearchOption.AllDirectories));
        Assert.False(Directory.Exists(Path.Combine(_outside, "created")));
        Assert.False(Directory.Exists(Path.Combine(_outside, "copied")));
    }

    private PackageInstaller CreateInstaller(bool disableBackup = true)
        => new(NullInstallerLog.Instance, PackageSource.From(_root), "Test", _game, disableBackup);

    private string CreatePackage(params (string Name, string Content)[] entries)
    {
        string path = Path.Combine(_root, "component.zip");

        using ZipArchive archive = ZipFile.Open(path, ZipArchiveMode.Create);

        foreach ((string name, string content) in entries)
        {
            using var writer = new StreamWriter(archive.CreateEntry(name).Open());
            writer.Write(content);
        }

        return path;
    }
}
