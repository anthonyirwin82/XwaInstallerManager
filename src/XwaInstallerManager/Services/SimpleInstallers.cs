using XwaInstallerLibCore.IO;
using XwaInstallerLibCore.Platform;
using XwaInstallerManager.Services;

namespace XwaInstallerManager;

/// <summary>Shared plumbing for the two "install into its own folder" strategies.</summary>
internal static class SimpleInstall
{
    /// <summary>
    /// Computes the install folder and asks before overwriting an existing one.
    /// Returns null to abort.
    /// </summary>
    public static string? PrepareInstallDirectory(string baseName, IDialogs dialogs)
    {
        string installDirectory = Path.Combine(ManagerSettings.Default.MainXwaDirectory, baseName);

        if (Directory.Exists(installDirectory) &&
            !dialogs.ShowYesNo(
                $"The folder \"{installDirectory}\" already exists.\nDo you want to overwrite the existing files?",
                "Install " + baseName))
        {
            return null;
        }

        Directory.CreateDirectory(installDirectory);
        return installDirectory;
    }
}

/// <summary>
/// Installs a standalone executable into its own folder under the mod directory.
/// </summary>
public sealed class StandaloneExecutableInstaller
{
    private readonly IDialogs _dialogs;

    public StandaloneExecutableInstaller(IDialogs dialogs)
    {
        _dialogs = dialogs;
    }

    public async Task InstallAsync(string packagePath, string? packageBaseName)
    {
        string baseName = string.IsNullOrEmpty(packageBaseName) ? "Mod" : packageBaseName;

        string? installDirectory = SimpleInstall.PrepareInstallDirectory(baseName, _dialogs);

        if (installDirectory is null)
        {
            return;
        }

        try
        {
            // Drop the "-os-arch" suffix so "xwa-pilot-linux-amd64" installs as
            // "xwa-pilot" (and "xwa-pilot-windows-amd64.exe" as "xwa-pilot.exe").
            string fileName = PackageFileInspector.GetInstalledFileName(packagePath);
            string destination = Path.Combine(installDirectory, fileName);

            await Task.Run(() => File.Copy(packagePath, destination, overwrite: true));

            // Linux/macOS need the executable bit; Windows ignores it.
            if (!PlatformInfo.IsWindows)
            {
                await Task.Run(() => ExecutableFiles.MakeExecutable(destination));
            }

            _dialogs.ShowInformation(
                $"{baseName} has been installed to:\n{installDirectory}",
                "Install " + baseName);
        }
        catch (Exception ex)
        {
            _dialogs.ShowError(ex.ToString(), "Install " + baseName);
        }
    }
}

/// <summary>
/// Installs a plain zip by extracting it into its own folder under the mod
/// directory. Used for software that is not an XWA mod (no NSIS installer).
/// </summary>
public sealed class PlainZipInstaller
{
    private readonly IDialogs _dialogs;

    public PlainZipInstaller(IDialogs dialogs)
    {
        _dialogs = dialogs;
    }

    public async Task InstallAsync(string packagePath, string? packageBaseName)
    {
        string baseName = string.IsNullOrEmpty(packageBaseName) ? "Mod" : packageBaseName;

        string? installDirectory = SimpleInstall.PrepareInstallDirectory(baseName, _dialogs);

        if (installDirectory is null)
        {
            return;
        }

        try
        {
            await Task.Run(() =>
            {
                using var archive = System.IO.Compression.ZipFile.OpenRead(packagePath);

                ZipExtractor.Extract(archive, installDirectory, new ExtractOptions
                {
                    StripSingleRoot = true,
                    Overwrite = true,
                    MakeExecutablesExecutable = !PlatformInfo.IsWindows
                });
            });

            _dialogs.ShowInformation(
                $"{baseName} has been installed to:\n{installDirectory}",
                "Install " + baseName);
        }
        catch (Exception ex)
        {
            _dialogs.ShowError(ex.ToString(), "Install " + baseName);
        }
    }
}
