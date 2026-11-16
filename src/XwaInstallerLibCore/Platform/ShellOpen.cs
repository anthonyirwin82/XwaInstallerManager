using System.Diagnostics;

namespace XwaInstallerLibCore.Platform;

/// <summary>
/// Opens a folder or URL in the platform's default handler.
/// </summary>
/// <remarks>
/// The three-way <c>Windows / macOS / else</c> branch used to be copy-pasted into
/// every caller. Both methods are best effort: they never throw, because a failed
/// launch (no handler registered, headless session) is not something the caller
/// can recover from.
/// </remarks>
public static class ShellOpen
{
    /// <summary>Opens a folder in the file manager.</summary>
    public static void Folder(string path)
    {
        try
        {
            if (PlatformInfo.IsWindows)
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = path,
                    UseShellExecute = true
                });
            }
            else if (PlatformInfo.IsMacOS)
            {
                Process.Start("open", new[] { path });
            }
            else
            {
                Process.Start("xdg-open", new[] { path });
            }
        }
        catch
        {
            // Best effort.
        }
    }

    /// <summary>Opens a URL in the default browser.</summary>
    public static void Url(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out Uri? uri))
        {
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = uri.AbsoluteUri,
                UseShellExecute = true
            });
        }
        catch
        {
            // Best effort.
        }
    }
}
