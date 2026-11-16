using XwaInstallerLibCore;
using XwaInstallerLibCore.Platform;

namespace XwaInstallerManager.Services;

/// <summary>
/// Decides how a package is installed and drives the right strategy:
/// standalone executable, plain zip, or the NSIS-like wizard flow.
/// </summary>
/// <remarks>
/// This is the orchestration that used to sit in <c>XwaPackage.Install</c>. All the
/// view-model state it needs (`IsPlainZip` and friends) is passed in as plain
/// values, so it does not need a package row to run.
/// </remarks>
public sealed class PackageInstallService
{
    private readonly IDialogs _dialogs;
    private readonly InstallDirectoryResolver _directoryResolver;
    private readonly PlainZipInstaller _plainZipInstaller;
    private readonly StandaloneExecutableInstaller _standaloneInstaller;

    public PackageInstallService(
        IDialogs dialogs,
        InstallDirectoryResolver? directoryResolver = null,
        PlainZipInstaller? plainZipInstaller = null,
        StandaloneExecutableInstaller? standaloneInstaller = null)
    {
        _dialogs = dialogs;
        _directoryResolver = directoryResolver ?? new InstallDirectoryResolver(dialogs);
        _plainZipInstaller = plainZipInstaller ?? new PlainZipInstaller(dialogs);
        _standaloneInstaller = standaloneInstaller ?? new StandaloneExecutableInstaller(dialogs);
    }

    /// <summary>What the installer needs to know about the package row.</summary>
    public sealed class Request
    {
        public required string PackagePath { get; init; }

        public required string PackageBaseName { get; init; }

        public required XwaModVersion? ModVersion { get; init; }

        public required bool IsPlainZip { get; init; }

        public required bool IsFullPackage { get; init; }

        public required bool HasPrerequisite { get; init; }

        public required string? Prerequisite { get; init; }
    }

    /// <summary>Runs the install. Returns true when the wizard/installer completed.</summary>
    public async Task<bool> InstallAsync(Request request)
    {
        string packagePath = request.PackagePath;

        if (string.IsNullOrEmpty(ManagerSettings.Default.MainXwaDirectory) || !Directory.Exists(ManagerSettings.Default.MainXwaDirectory))
        {
            _dialogs.ShowWarning("A mod directory was not selected. You can do it in the manager settings.");
            return false;
        }

        // A bare executable is installed by copying it into its own folder.
        if (PackageFileInspector.IsStandaloneExecutable(packagePath))
        {
            await _standaloneInstaller.InstallAsync(packagePath, request.PackageBaseName);
            return true;
        }

        // A plain zip is extracted into its own folder (no NSIS installer).
        if (request.IsPlainZip && PackageFileInspector.IsZipArchive(packagePath))
        {
            await _plainZipInstaller.InstallAsync(packagePath, request.PackageBaseName);
            return true;
        }

        string? installPath = await ResolveInstallPathAsync(request);

        if (installPath is null)
        {
            return false;
        }

        MainCore.InstallerMode = InstallerMode.Manager;
        MainCore.SetWindowPropertiesCallback = null;

        using var packageArchive = System.IO.Compression.ZipFile.OpenRead(packagePath);
        MainCore.PackageArchive = packageArchive;
        MainCore.PackagePath = packagePath;
        MainCore.PackageDefaultInstallPath = request.ModVersion is null ? null : installPath;
        MainCore.PackageSuggestedInstallPath = installPath;

        try
        {
            if (MainCore.Config() != 0)
            {
                return false;
            }

            MainCore.Install();
            return true;
        }
        finally
        {
            MainCore.SetWindowPropertiesCallback = null;
            MainCore.PackageArchive = null;
            MainCore.PackagePath = null;
            MainCore.PackageDefaultInstallPath = null;
        }
    }

    private async Task<string?> ResolveInstallPathAsync(Request request)
    {
        string installPath = ManagerSettings.Default.MainXwaDirectory;

        if (request.ModVersion is null)
        {
            return installPath;
        }

        if (request.IsFullPackage)
        {
            return await ResolveFullPackagePathAsync(request);
        }

        return await ResolvePatchPathAsync(request);
    }

    private async Task<string?> ResolveFullPackagePathAsync(Request request)
    {
        if (!request.HasPrerequisite)
        {
            string vanillaXwaDirectory = ManagerSettings.Default.VanillaXwaDirectory;

            if (string.IsNullOrEmpty(vanillaXwaDirectory) || !Directory.Exists(vanillaXwaDirectory))
            {
                _dialogs.ShowWarning("A vanilla X-Wing: Alliance directory was not selected. You can do it in the manager settings.");
                return null;
            }

            string? newInstallPath = await _directoryResolver.GetNewInstallDirectoryAsync(
                "vanilla", vanillaXwaDirectory, Path.Combine(ManagerSettings.Default.MainXwaDirectory, request.PackageBaseName));

            if (string.IsNullOrEmpty(newInstallPath))
            {
                return null;
            }

            FolderHelpers.CopyFolderDialog(vanillaXwaDirectory, newInstallPath, null, action => action());
            return newInstallPath;
        }

        string prerequisitePath = Path.Combine(ManagerSettings.Default.MainXwaDirectory, request.Prerequisite!);

        if (Directory.Exists(prerequisitePath) &&
            !_dialogs.ShowYesNo($"The mod requires {request.Prerequisite}. It has been detected in \"{prerequisitePath}\".\nDo you want to use it?\nIf not, you will be able to select one.",
                "Install " + request.PackageBaseName + " package."))
        {
            string? selected = await _directoryResolver.SelectInstallDirectoryAsync(
                request.Prerequisite!, ManagerSettings.Default.MainXwaDirectory);
            prerequisitePath = selected ?? prerequisitePath;
        }

        string? path = await _directoryResolver.GetNewInstallDirectoryAsync(
            request.Prerequisite!, prerequisitePath, Path.Combine(ManagerSettings.Default.MainXwaDirectory, request.PackageBaseName));

        if (string.IsNullOrEmpty(path))
        {
            return null;
        }

        FolderHelpers.CopyFolderDialog(prerequisitePath, path, null, action => action());
        return path;
    }

    private async Task<string?> ResolvePatchPathAsync(Request request)
    {
        string folderName = request.HasPrerequisite ? request.Prerequisite! : request.PackageBaseName;
        string installPath = Path.Combine(ManagerSettings.Default.MainXwaDirectory, folderName);
        string title = request.HasPrerequisite ? request.Prerequisite! : request.PackageBaseName;

        if (!Directory.Exists(installPath) ||
            _dialogs.ShowYesNo($"{title} has been detected in \"{installPath}\".\nDo you want to install the patch into this folder?\nIf not, you will be able to select one.",
                "Install " + request.PackageBaseName + " package."))
        {
            return installPath;
        }

        string mostRecent = InstallDirectoryResolver.GetMostRecentDirectoryInDirectory(ManagerSettings.Default.MainXwaDirectory);

        if (string.Equals(mostRecent, ManagerSettings.Default.MainXwaDirectory, StringComparison.OrdinalIgnoreCase))
        {
            mostRecent = Path.Combine(mostRecent, folderName);
        }

        return await _directoryResolver.SelectInstallDirectoryAsync(folderName, mostRecent);
    }
}
