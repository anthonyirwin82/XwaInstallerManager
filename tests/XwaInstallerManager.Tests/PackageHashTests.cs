using System.IO.Compression;
using System.Security.Cryptography;
using Xunit;
using XwaInstallerManager.Services;

namespace XwaInstallerManager.Tests;

/// <summary>
/// When the mod list supplies a SHA-256, a download that does not match it must
/// not be installed.
/// </summary>
public class PackageHashTests : IDisposable
{
    private readonly string _root = TestPaths.CreateTempDirectory();
    private readonly string _previousModDirectory = ManagerSettings.Default.MainXwaDirectory;
    private readonly RecordingDialogs _dialogs = new();
    private readonly string _package;
    private readonly string _installedFile;

    public PackageHashTests()
    {
        string mods = Path.Combine(_root, "mods");
        Directory.CreateDirectory(mods);
        ManagerSettings.Default.MainXwaDirectory = mods;

        _package = Path.Combine(_root, "Tool_1.0.0.zip");
        _installedFile = Path.Combine(mods, "Tool", "readme.txt");

        using ZipArchive archive = ZipFile.Open(_package, ZipArchiveMode.Create);
        using var writer = new StreamWriter(archive.CreateEntry("readme.txt").Open());
        writer.Write("hello");
    }

    public void Dispose()
    {
        ManagerSettings.Default.MainXwaDirectory = _previousModDirectory;
        TestPaths.TryDelete(_root);
    }

    [Fact]
    public async Task MismatchedHash_StopsTheInstall()
    {
        Assert.False(await InstallAsync(new string('0', 64)));

        Assert.False(File.Exists(_installedFile));
        Assert.Contains("does not match", Assert.Single(_dialogs.Errors));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task MatchingHash_Installs(bool lowerCase)
    {
        string hash = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(_package)));

        Assert.True(await InstallAsync(lowerCase ? hash.ToLowerInvariant() : hash));

        Assert.True(File.Exists(_installedFile));
        Assert.Empty(_dialogs.Errors);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public async Task NoHashInTheModList_Installs(string hash)
    {
        Assert.True(await InstallAsync(hash));

        Assert.True(File.Exists(_installedFile));
        Assert.Empty(_dialogs.Errors);
    }

    [Fact]
    public async Task UnreadablePackage_StopsTheInstall()
    {
        File.Delete(_package);

        Assert.False(await InstallAsync(new string('0', 64)));

        Assert.Contains("could not be read", Assert.Single(_dialogs.Errors));
    }

    private Task<bool> InstallAsync(string hash)
        => new PackageInstallService(_dialogs).InstallAsync(new PackageInstallService.Request
        {
            PackagePath = _package,
            PackageBaseName = "Tool",
            ModVersion = new XwaModVersion { InstallerFileSHA256 = hash, IsPlainZip = true },
            IsPlainZip = true,
            IsFullPackage = false,
            HasPrerequisite = false,
            Prerequisite = null
        });

    private sealed class RecordingDialogs : IDialogs
    {
        public List<string> Errors { get; } = new();

        public void ShowError(string message, string title = "Error") => Errors.Add(message);

        public void ShowInformation(string message, string title = "Information")
        {
        }

        public void ShowWarning(string message, string title = "Warning")
        {
        }

        public bool ShowYesNo(string message, string title = "Question") => true;
    }
}
