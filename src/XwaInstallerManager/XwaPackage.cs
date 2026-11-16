using System.Diagnostics;
using System.IO.Compression;
using System.Security.Cryptography;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using XwaInstallerLibCore;
using XwaInstallerLibCore.IO;
using XwaInstallerLibCore.Platform;
using XwaInstallerManager.Services;

namespace XwaInstallerManager;

public partial class XwaPackage : ObservableObject
{
    public enum DownloadState
    {
        None,
        Download,
        Redownload,
        Downloading
    }

    private CancellationTokenSource? _cts;

    private bool _isValidCheckValidPackageCache;
    private string _packagePathCheckValidPackageCache = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasPackageUrl))]
    [NotifyPropertyChangedFor(nameof(HasPackagePath))]
    [NotifyPropertyChangedFor(nameof(CanCheckHash))]
    [NotifyPropertyChangedFor(nameof(CanCheckHashVisibility))]
    [NotifyPropertyChangedFor(nameof(PackageFileName))]
    [NotifyPropertyChangedFor(nameof(PackageBaseName))]
    [NotifyPropertyChangedFor(nameof(HasPackageFileName))]
    [NotifyPropertyChangedFor(nameof(IsFullPackage))]
    [NotifyPropertyChangedFor(nameof(IsUpdatePackage))]
    [NotifyPropertyChangedFor(nameof(IsAddOnPackage))]
    [NotifyPropertyChangedFor(nameof(IsFullPackageVisibility))]
    [NotifyPropertyChangedFor(nameof(IsUpdatePackageVisibility))]
    [NotifyPropertyChangedFor(nameof(IsAddOnPackageVisibility))]
    [NotifyPropertyChangedFor(nameof(IsPatchPackageVisibility))]
    [NotifyPropertyChangedFor(nameof(PackageViewName))]
    [NotifyCanExecuteChangedFor(nameof(DownloadCommand))]
    private string? _packageUrl;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsPackageDateRecent))]
    [NotifyPropertyChangedFor(nameof(PackageDateRecentFontWeight))]
    [NotifyPropertyChangedFor(nameof(PackageDateRecentVisibility))]
    private DateTime _packageDate;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PackageViewName))]
    [NotifyPropertyChangedFor(nameof(PackageViewDefaultSort))]
    [NotifyPropertyChangedFor(nameof(CanLaunchUrl))]
    private XwaMod? _mod;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanCheckHash))]
    [NotifyPropertyChangedFor(nameof(CanCheckHashVisibility))]
    [NotifyPropertyChangedFor(nameof(PackageViewVersion))]
    [NotifyPropertyChangedFor(nameof(PackageViewPrerequisite))]
    [NotifyPropertyChangedFor(nameof(PackageViewPrerequisiteWithVersion))]
    [NotifyPropertyChangedFor(nameof(PackageViewDefaultSort))]
    [NotifyPropertyChangedFor(nameof(Prerequisite))]
    [NotifyPropertyChangedFor(nameof(HasPrerequisite))]
    [NotifyPropertyChangedFor(nameof(IsFullPackage))]
    [NotifyPropertyChangedFor(nameof(IsUpdatePackage))]
    [NotifyPropertyChangedFor(nameof(IsAddOnPackage))]
    [NotifyPropertyChangedFor(nameof(IsFullPackageVisibility))]
    [NotifyPropertyChangedFor(nameof(IsUpdatePackageVisibility))]
    [NotifyPropertyChangedFor(nameof(IsAddOnPackageVisibility))]
    [NotifyPropertyChangedFor(nameof(IsPatchPackageVisibility))]
    [NotifyPropertyChangedFor(nameof(CanLaunchChangeLog))]
    [NotifyCanExecuteChangedFor(nameof(InstallCommand))]
    private XwaModVersion? _modVersion;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasPackageUrl))]
    [NotifyPropertyChangedFor(nameof(HasPackagePath))]
    [NotifyPropertyChangedFor(nameof(CanCheckHash))]
    [NotifyPropertyChangedFor(nameof(CanCheckHashVisibility))]
    [NotifyPropertyChangedFor(nameof(PackageFileName))]
    [NotifyPropertyChangedFor(nameof(PackageBaseName))]
    [NotifyPropertyChangedFor(nameof(HasPackageFileName))]
    [NotifyPropertyChangedFor(nameof(IsFullPackage))]
    [NotifyPropertyChangedFor(nameof(IsUpdatePackage))]
    [NotifyPropertyChangedFor(nameof(IsAddOnPackage))]
    [NotifyPropertyChangedFor(nameof(IsFullPackageVisibility))]
    [NotifyPropertyChangedFor(nameof(IsUpdatePackageVisibility))]
    [NotifyPropertyChangedFor(nameof(IsAddOnPackageVisibility))]
    [NotifyPropertyChangedFor(nameof(IsPatchPackageVisibility))]
    [NotifyPropertyChangedFor(nameof(IsPackageValid))]
    [NotifyPropertyChangedFor(nameof(PackageViewName))]
    [NotifyCanExecuteChangedFor(nameof(InstallCommand))]
    private string? _packagePath;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DownloadButtonVisibility))]
    [NotifyPropertyChangedFor(nameof(RedownloadButtonVisibility))]
    [NotifyPropertyChangedFor(nameof(DownloadCancelButtonVisibility))]
    [NotifyCanExecuteChangedFor(nameof(DownloadCommand))]
    private DownloadState _downloadVisibilityState;

    [ObservableProperty]
    private string? _downloadProgressMessage;

    public bool IsPackageDateRecent => DownloadVisibilityState == DownloadState.Download && PackageDate >= DateTime.Now.AddMonths(-1);

    public bool PackageDateRecentFontWeight => IsPackageDateRecent;

    public bool PackageDateRecentVisibility => IsPackageDateRecent;

    public bool DownloadButtonVisibility => DownloadVisibilityState == DownloadState.Download;

    public bool RedownloadButtonVisibility => DownloadVisibilityState == DownloadState.Redownload;

    public bool DownloadCancelButtonVisibility => DownloadVisibilityState == DownloadState.Downloading;

    public bool HasPackageFileName => !string.IsNullOrEmpty(PackageFileName);

    public bool HasPackageUrl => !string.IsNullOrEmpty(PackageUrl);

    public bool HasPackagePath => !string.IsNullOrEmpty(PackagePath);

    public bool CanCheckHash => HasPackagePath && !string.IsNullOrEmpty(ModVersion?.InstallerFileSHA256);

    public bool CanCheckHashVisibility => CanCheckHash;

    public string PackageFileName
    {
        get
        {
            if (HasPackagePath)
            {
                return Path.GetFileName(PackagePath!);
            }

            return HasPackageUrl ? Path.GetFileName(PackageUrl!) : string.Empty;
        }
    }

    public string PackageBaseName
    {
        get
        {
            int num = PackageFileName.IndexOf('_');
            string path = num != -1 ? PackageFileName[..num] : PackageFileName;
            return Path.GetFileNameWithoutExtension(path);
        }
    }

    public bool IsFullPackage => PackageFileName.Contains("_Full_", StringComparison.OrdinalIgnoreCase);

    public bool IsUpdatePackage => PackageFileName.Contains("_Upd", StringComparison.OrdinalIgnoreCase);

    public bool IsAddOnPackage => PackageFileName.Contains("_AddOn", StringComparison.OrdinalIgnoreCase);

    public bool IsFullPackageVisibility => IsFullPackage;

    public bool IsUpdatePackageVisibility => IsUpdatePackage;

    public bool IsAddOnPackageVisibility => IsAddOnPackage;

    public bool IsPatchPackageVisibility => !IsFullPackage && !IsUpdatePackage && !IsAddOnPackage;

    public string? Prerequisite => ModVersion?.PrerequisiteModId;

    public bool HasPrerequisite => !string.IsNullOrEmpty(Prerequisite);

    public bool IsPackageValid => CheckValidPackage();

    /// <summary>
    /// True when the mod declares its download as a plain zip to be extracted,
    /// rather than an NSIS installer package.
    /// </summary>
    public bool IsPlainZip => ModVersion?.IsPlainZip == true;

    public string PackageViewName => Mod?.Name ?? PackageFileName;

    public string PackageViewVersion => ModVersion?.Version ?? string.Empty;

    public string PackageViewPrerequisite
    {
        get
        {
            if (ModVersion is null)
            {
                return "Unknown";
            }

            return string.IsNullOrEmpty(ModVersion.PrerequisiteModId) ? "XWA" : ModVersion.PrerequisiteModId;
        }
    }

    public string PackageViewPrerequisiteWithVersion
    {
        get
        {
            if (ModVersion is null)
            {
                return "Unknown";
            }

            return string.IsNullOrEmpty(ModVersion.PrerequisiteModId)
                ? "XWA"
                : ModVersion.PrerequisiteModId + " " + ModVersion.PrerequisiteVersion;
        }
    }

    private string PackageViewPrerequisiteWithVersionForSort
    {
        get
        {
            if (ModVersion is null)
            {
                return "Unknown";
            }

            return string.IsNullOrEmpty(ModVersion.PrerequisiteModId)
                ? "XWA"
                : ModVersion.PrerequisiteModId + (IsAddOnPackage ? "z " : " ") + ModVersion.PrerequisiteVersion;
        }
    }

    public string PackageViewDefaultSort => IsFullPackage ? Mod?.ModId ?? "XWA" : PackageViewPrerequisiteWithVersionForSort;

    public bool CanLaunchUrl => !string.IsNullOrEmpty(Mod?.Url);

    public bool CanLaunchChangeLog => !string.IsNullOrEmpty(ModVersion?.ChangeLog);

    public XwaPackage()
    {
    }

    public XwaPackage(string? url, string? path)
    {
        PackageUrl = url;
        PackagePath = path;
    }

    public override string ToString()
    {
        return PackageFileName;
    }

    public bool CheckValidPackage()
    {
        if (DownloadVisibilityState == DownloadState.Downloading)
        {
            return false;
        }

        if (!HasPackagePath)
        {
            _isValidCheckValidPackageCache = false;
            _packagePathCheckValidPackageCache = string.Empty;
            return false;
        }

        if (string.Equals(PackagePath, _packagePathCheckValidPackageCache, StringComparison.OrdinalIgnoreCase))
        {
            return _isValidCheckValidPackageCache;
        }

        string path = PackagePath!;

        // A bare executable (e.g. a GitHub release asset) is installable too:
        // it is copied into the mod directory and made executable on Unix.
        // A plain zip (IsPlainZip) needs no script.nsi / Package.json.
        _isValidCheckValidPackageCache = PackageFileInspector.HasInstallerScript(path)
            || PackageFileInspector.IsStandaloneExecutable(path)
            || (IsPlainZip && PackageFileInspector.IsZipArchive(path));
        _packagePathCheckValidPackageCache = path;
        return _isValidCheckValidPackageCache;
    }

    /// <summary>
    /// True when the file is a zip archive (starts with "PK").
    /// </summary>
    public static bool IsZipArchive(string path) => PackageFileInspector.IsZipArchive(path);

    /// <summary>
    /// True when the package is a single executable file rather than a zip.
    /// </summary>
    public static bool IsStandaloneExecutable(string path) => PackageFileInspector.IsStandaloneExecutable(path);

    [RelayCommand(CanExecute = nameof(CanCheckHash))]
    public void CheckFileHash()
    {
        if (PackagePath is null || !File.Exists(PackagePath))
        {
            return;
        }

        string? hashString = PackageFileInspector.ComputeSha256(PackagePath);

        if (hashString is null)
        {
            MessageService.ShowError("The file could not be read.", "Check File Hash");
            return;
        }

        string? modHash = ModVersion?.InstallerFileSHA256;
        bool isValid = string.Equals(hashString, modHash, StringComparison.OrdinalIgnoreCase);

        if (isValid)
        {
            MessageService.ShowInformation("The checksum for this package is valid.");
        }
        else
        {
            MessageService.ShowError(
                $"File: {Path.GetFileName(PackagePath)}\nType: SHA256\nLocal: {hashString}\nRemote: {modHash}\nValid: {(string.IsNullOrEmpty(modHash) ? "Unknown" : "No")}",
                "Check File Hash");
        }
    }

    [RelayCommand]
    public void DownloadCancel()
    {
        _cts?.Cancel();
    }

    [RelayCommand(CanExecute = nameof(HasPackageUrl))]
    public async Task Download()
    {
        if (_cts is not null)
        {
            return;
        }

        if (!HasPackageUrl)
        {
            DownloadVisibilityState = DownloadState.None;
            return;
        }

        _cts = new CancellationTokenSource();
        DownloadVisibilityState = DownloadState.Downloading;

        string source = PackageUrl!;
        string destination = Path.Combine(GlobalSettings.InstallerPackagesFolder, PackageFileName);
        var service = new PackageDownloadService(MessageServiceDialogs.Instance);

        bool downloaded = await service.DownloadAsync(
            source,
            destination,
            PackageFileName,
            message => DownloadProgressMessage = message,
            _cts.Token);

        _cts = null;
        PackagePath = null;

        if (downloaded)
        {
            DownloadVisibilityState = DownloadState.Redownload;
            PackagePath = destination;
        }
        else
        {
            DownloadVisibilityState = DownloadState.Download;
        }
    }

    [RelayCommand(CanExecute = nameof(IsPackageValid))]
    public async Task Install()
    {
        if (!IsPackageValid || PackagePath is null)
        {
            return;
        }

        var service = new PackageInstallService(MessageServiceDialogs.Instance);

        await service.InstallAsync(new PackageInstallService.Request
        {
            PackagePath = PackagePath,
            PackageBaseName = PackageBaseName,
            ModVersion = ModVersion,
            IsPlainZip = IsPlainZip,
            IsFullPackage = IsFullPackage,
            HasPrerequisite = HasPrerequisite,
            Prerequisite = Prerequisite
        });
    }

    /// <summary>
    /// Strips a trailing "-os-arch" suffix from a binary name (see
    /// <see cref="PackageFileInspector.GetInstalledFileName"/>).
    /// </summary>
    public static string GetInstalledFileName(string packagePath) => PackageFileInspector.GetInstalledFileName(packagePath);

    [RelayCommand(CanExecute = nameof(CanLaunchUrl))]
    private void LaunchUrl()
    {
        OpenUrl(Mod?.Url);
    }

    [RelayCommand(CanExecute = nameof(CanLaunchChangeLog))]
    private void LaunchChangeLog()
    {
        OpenUrl(ModVersion?.ChangeLog);
    }

    private static void OpenUrl(string? url)
    {
        if (!string.IsNullOrEmpty(url))
        {
            ShellOpen.Url(url);
        }
    }

    partial void OnPackageUrlChanged(string? value)
    {
        DownloadVisibilityState = HasPackagePath ? DownloadState.Redownload : DownloadState.Download;

        if (!string.IsNullOrEmpty(value))
        {
            // RetrieveFileLength performs a blocking HTTP request. Doing it here
            // (on the UI thread, once per package) froze startup for seconds per
            // row, so fetch it in the background and update the display when done.
            _ = LoadFileLengthAsync(value);
        }
    }

    private async Task LoadFileLengthAsync(string url)
    {
        try
        {
            long filesize = await Task.Run(() => HttpDownloadHelpers.RetrieveFileLength(url)).ConfigureAwait(true);

            // Ignore a stale result if the URL changed while we were fetching.
            if (string.Equals(PackageUrl, url, StringComparison.Ordinal))
            {
                DownloadProgressMessage = PlatformInfo.FormatByteSize(filesize);
            }
        }
        catch
        {
            // Size is cosmetic; never fail the package over it.
        }
    }

    partial void OnPackagePathChanged(string? value)
    {
        DownloadVisibilityState = HasPackageUrl ? DownloadState.Redownload : DownloadState.None;

        if (!string.IsNullOrEmpty(value) && File.Exists(value))
        {
            var fileInfo = new FileInfo(value);
            DownloadProgressMessage = PlatformInfo.FormatByteSize(fileInfo.Length);
        }
    }
}
