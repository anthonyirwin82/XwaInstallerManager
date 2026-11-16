using XwaInstallerLibCore;
using XwaInstallerLibCore.Platform;

namespace XwaInstallerManager.Services;

/// <summary>
/// Works out which folder a full/update/add-on package should install into,
/// including the "pick a folder" fallbacks.
/// </summary>
/// <remarks>
/// Moved out of <c>XwaPackage</c>. The folder picker is injected so the decision
/// logic can be exercised without an Avalonia storage provider.
/// </remarks>
public sealed class InstallDirectoryResolver
{
    private readonly IDialogs _dialogs;
    private readonly Func<string, string?, Task<string?>> _pickFolder;

    /// <param name="dialogs">User prompts.</param>
    /// <param name="pickFolder">
    /// Picks a folder given (title, start path). Defaults to the Avalonia-based
    /// <see cref="FolderPicker"/>.
    /// </param>
    public InstallDirectoryResolver(IDialogs dialogs, Func<string, string?, Task<string?>>? pickFolder = null)
    {
        _dialogs = dialogs;
        _pickFolder = pickFolder ?? ((_, start) => FolderPicker.PickFolderAsync("Select a folder", start));
    }

    /// <summary>
    /// Prompts for a fresh (empty) install folder under <paramref name="installPath"/>.
    /// Returns null to abort.
    /// </summary>
    public async Task<string?> GetNewInstallDirectoryAsync(string baseName, string basePath, string installPath)
    {
        string folder = string.Empty;

        if (!Directory.Exists(installPath))
        {
            if (_dialogs.ShowYesNo($"Do you want to install the mod into the default directory \"{installPath}\" ?\nIf not, you will be able to select a folder where the mod will be installed into.",
                    "Create a X-Wing: Alliance folder."))
            {
                Directory.CreateDirectory(installPath);
                folder = installPath;
            }
        }

        if (string.IsNullOrEmpty(folder))
        {
            string? selected = await SelectFolderAsync(Path.GetDirectoryName(installPath) ?? installPath);

            if (!string.IsNullOrEmpty(selected))
            {
                folder = selected;
            }
        }

        if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder))
        {
            return null;
        }

        if (!FolderHelpers.IsDirectoryEmpty(folder))
        {
            _dialogs.ShowWarning("The selected folder is not empty.\nFolder is " + folder);
            return null;
        }

        if (!string.IsNullOrEmpty(basePath) && (folder + Path.DirectorySeparatorChar).StartsWith(basePath + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
        {
            _dialogs.ShowWarning($"The selected directory is a subdirectory of your {baseName} X-Wing: Alliance directory. Do NOT select the folder where your {baseName} XWA is installed.", "Select mod directory");
            return null;
        }

        return folder;
    }

    /// <summary>
    /// Prompts for an existing mod folder to patch, refusing a subdirectory of the
    /// vanilla install.
    /// </summary>
    public async Task<string?> SelectInstallDirectoryAsync(string baseName, string installPath)
    {
        string? folder = await SelectFolderAsync(installPath);

        if (string.IsNullOrEmpty(folder))
        {
            return null;
        }

        string vanillaXwaDirectory = ManagerSettings.Default.VanillaXwaDirectory;

        if (!string.IsNullOrEmpty(vanillaXwaDirectory) &&
            (folder + Path.DirectorySeparatorChar).StartsWith(vanillaXwaDirectory + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
        {
            _dialogs.ShowWarning("The selected directory is a subdirectory of your vanilla X-Wing: Alliance directory. Do NOT select the folder where your vanilla XWA is installed.", "Select mod directory");
            return null;
        }

        return folder;
    }

    /// <summary>Most recently modified directory that looks like an XWA install.</summary>
    public static string GetMostRecentDirectoryInDirectory(string path)
    {
        if (string.IsNullOrEmpty(path) || !Directory.Exists(path))
        {
            return string.Empty;
        }

        DirectoryInfo? directoryInfo = new DirectoryInfo(path).GetDirectories()
            .Where(d => XwaSettings.IsXWADirectory(d.FullName))
            .OrderByDescending(d => d.LastWriteTimeUtc)
            .FirstOrDefault();

        return directoryInfo?.FullName ?? path;
    }

    private async Task<string?> SelectFolderAsync(string startPath)
    {
        try
        {
            return await _pickFolder("Select a folder", startPath);
        }
        catch
        {
            return null;
        }
    }
}
