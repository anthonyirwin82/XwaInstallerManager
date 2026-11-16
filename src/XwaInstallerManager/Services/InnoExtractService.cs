using System.Diagnostics;

namespace XwaInstallerManager.Services;

/// <summary>Runs the external <c>innoextract</c> tool to unpack GOG installers.</summary>
public sealed class InnoExtractService
{
    /// <summary>
    /// True when innoextract can be found on the PATH (it starts and exits).
    /// </summary>
    public bool IsAvailable()
    {
        try
        {
            using Process? process = Process.Start(CreateStartInfo());

            if (process is null)
            {
                return false;
            }

            process.WaitForExit(5000);
            return true;
        }
        catch
        {
            // Win32Exception "The system cannot find the file specified" when the
            // executable is not on the PATH.
            return false;
        }
    }

    /// <summary>
    /// Extracts <paramref name="installerFile"/> into
    /// <paramref name="destinationDirectory"/>, streaming both output streams to
    /// <paramref name="onOutput"/> as they arrive.
    /// </summary>
    /// <returns>The process exit code, or null when it could not be started.</returns>
    public async Task<int?> ExtractAsync(
        string installerFile,
        string destinationDirectory,
        Action<string>? onOutput = null,
        CancellationToken cancellationToken = default)
    {
        ProcessStartInfo startInfo = CreateStartInfo();
        startInfo.ArgumentList.Add("-d");
        startInfo.ArgumentList.Add(destinationDirectory);
        startInfo.ArgumentList.Add(installerFile);

        using Process? process = Process.Start(startInfo);

        if (process is null)
        {
            return null;
        }

        Task stdoutTask = PumpAsync(process.StandardOutput, onOutput, cancellationToken);
        Task stderrTask = PumpAsync(process.StandardError, onOutput, cancellationToken);

        await Task.WhenAll(stdoutTask, stderrTask, process.WaitForExitAsync(cancellationToken)).ConfigureAwait(false);

        return process.ExitCode;
    }

    private static ProcessStartInfo CreateStartInfo()
    {
        return new ProcessStartInfo("innoextract")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
    }

    /// <summary>
    /// Reads a process stream line by line, invoking <paramref name="onLine"/>
    /// for each line as it arrives.
    /// </summary>
    private static async Task PumpAsync(StreamReader reader, Action<string>? onLine, CancellationToken cancellationToken)
    {
        string? line;

        while ((line = await reader.ReadLineAsync(cancellationToken).ConfigureAwait(false)) is not null)
        {
            onLine?.Invoke(line);
        }
    }
}
