using XwaInstallerManager.Services;

namespace XwaInstallerManager;

/// <summary>
/// Downloads a package URL into the installer-packages folder.
/// </summary>
/// <remarks>
/// The download body used to live in <c>XwaPackage.Download</c> together with its
/// error-recovery prompt. Progress is reported through callbacks so the service
/// has no view-model dependency.
/// </remarks>
public sealed class PackageDownloadService
{
    private readonly IDialogs _dialogs;

    public PackageDownloadService(IDialogs dialogs)
    {
        _dialogs = dialogs;
    }

    /// <summary>
    /// Downloads <paramref name="url"/> to <paramref name="destination"/>.
    /// </summary>
    /// <returns>True when the file exists afterwards.</returns>
    public async Task<bool> DownloadAsync(
        string url,
        string destination,
        string displayName,
        Action<string>? progress = null,
        CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(destination)!);

        try
        {
            progress?.Invoke("Downloading...");

            await HttpDownloadHelpers.DownloadFileAsync(url, destination, message => progress?.Invoke(message), cancellationToken);

            if (!cancellationToken.IsCancellationRequested)
            {
                _dialogs.ShowInformation("Downloaded:\n" + displayName);
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            XwaInstallerLibCore.IO.FileSystemSafe.TryDeleteFile(destination);
            _dialogs.ShowError(ex.ToString(), "Error");

            if (_dialogs.ShowYesNo(
                    displayName + "\nThis will open the download link in your browser. Once the download is complete, place the downloaded file in the InstallerPackages folder (accessible via the Open button).\nDo you want to proceed?",
                    "Download manually."))
            {
                XwaInstallerLibCore.Platform.ShellOpen.Url(url);
            }
        }

        if (cancellationToken.IsCancellationRequested)
        {
            XwaInstallerLibCore.IO.FileSystemSafe.TryDeleteFile(destination);
        }

        return File.Exists(destination);
    }
}
