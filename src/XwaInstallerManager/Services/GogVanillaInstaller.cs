using XwaInstallerLibCore;
using XwaInstallerLibCore.IO;

namespace XwaInstallerManager.Services;

/// <summary>
/// Extracts X-Wing Alliance from a GOG installer with innoextract, renames the
/// extracted app directory to "xwa-original" and reports where it landed.
/// </summary>
/// <remarks>
/// The window keeps the progress window and the prompts; this service owns the
/// extraction, the "is it really XWA?" check and the cleanup of the directories
/// innoextract creates around the app folder.
/// </remarks>
public sealed class GogVanillaInstaller
{
    private readonly InnoExtractService _innoExtract;

    public GogVanillaInstaller(InnoExtractService? innoExtract = null)
    {
        _innoExtract = innoExtract ?? new InnoExtractService();
    }

    /// <summary>Outcome of an extraction attempt.</summary>
    public sealed record Result(
        GogInstallStatus Status,
        string? VanillaDirectory = null,
        int? ExitCode = null);

    public bool IsInnoExtractAvailable() => _innoExtract.IsAvailable();

    /// <summary>
    /// Extracts <paramref name="installerFile"/> into <paramref name="modDirectory"/>.
    /// </summary>
    /// <param name="overwriteAnswer">
    /// Asked when <c>xwa-original</c> already exists. Returning false aborts.
    /// </param>
    public async Task<Result> ExtractAsync(
        string installerFile,
        string modDirectory,
        Action<string>? onOutput = null,
        Func<string, bool>? overwriteAnswer = null,
        CancellationToken cancellationToken = default)
    {
        string[] before = GetDirectories(modDirectory);

        int? exitCode = await _innoExtract.ExtractAsync(installerFile, modDirectory, onOutput, cancellationToken).ConfigureAwait(false);

        if (exitCode is null)
        {
            return new Result(GogInstallStatus.CouldNotStart);
        }

        if (exitCode != 0)
        {
            return new Result(GogInstallStatus.Failed, ExitCode: exitCode);
        }

        // innoextract creates several directories (e.g. "app" and "tmp").
        string[] created = GetDirectories(modDirectory)
            .Except(before, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        // The game lives in the "app" directory.
        string? appDirectory = created.FirstOrDefault(
            d => string.Equals(Path.GetFileName(d), "app", StringComparison.OrdinalIgnoreCase));

        // Confirm it really is an X-Wing Alliance installation.
        if (appDirectory is null || !XwaSettings.IsXWADirectory(appDirectory))
        {
            foreach (string directory in created)
            {
                FileSystemSafe.TryDeleteDirectory(directory);
            }

            return new Result(GogInstallStatus.NotXwa);
        }

        string target = Path.Combine(modDirectory, "xwa-original");

        try
        {
            if (Directory.Exists(target))
            {
                if (overwriteAnswer is not null && !overwriteAnswer(target))
                {
                    return new Result(GogInstallStatus.Cancelled);
                }

                Directory.Delete(target, true);
            }

            Directory.Move(appDirectory, target);
        }
        catch
        {
            return new Result(GogInstallStatus.Failed, ExitCode: exitCode);
        }

        // Remove the remaining directories innoextract created (e.g. "tmp").
        foreach (string leftover in created)
        {
            if (string.Equals(leftover, appDirectory, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            FileSystemSafe.TryDeleteDirectory(leftover);
        }

        return new Result(GogInstallStatus.Success, target);
    }

    private static string[] GetDirectories(string path)
    {
        try
        {
            return Directory.GetDirectories(path);
        }
        catch
        {
            return Array.Empty<string>();
        }
    }
}

/// <summary>How a GOG extraction ended.</summary>
public enum GogInstallStatus
{
    Success,
    CouldNotStart,
    Failed,
    NotXwa,
    Cancelled
}
