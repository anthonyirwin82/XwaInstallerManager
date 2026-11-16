using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Threading;

namespace XwaInstallerLibCore;

public static class WindowExtensions
{
    /// <summary>
    /// Shows a window modally and blocks the calling thread until it is closed.
    /// Avalonia's <see cref="Window.ShowDialog(Window)"/> is async; the installer
    /// logic expects a synchronous call, so this pumps a nested dispatcher frame
    /// to completion.
    /// </summary>
    /// <remarks>
    /// Do NOT use <c>GetAwaiter().GetResult()</c> here: the dialog can only be
    /// painted by the UI thread, so blocking that thread deadlocks and the app
    /// freezes with an empty, unresponsive window.
    /// </remarks>
    public static void ShowDialogSync(this Window window, Window? owner = null)
    {
        Task? dialogTask = ShowDialogOrShowAsync(window, owner);

        if (dialogTask is null)
        {
            return;
        }

        PumpUntilComplete(dialogTask);
    }

    /// <summary>
    /// Shows <paramref name="window"/> modally when an owner exists, otherwise
    /// non-modally.
    /// </summary>
    /// <remarks>
    /// Shared by every dialog/utility window (progress, input, message) that used
    /// to carry its own copy of this "pick the owner" logic.
    /// </remarks>
    /// <returns>
    /// The dialog task when it was shown modally, or null when it was shown
    /// non-modally (nothing to await).
    /// </returns>
    public static Task? ShowDialogOrShowAsync(Window window, Window? owner = null)
    {
        if (owner is null
            && Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop
            && desktop.MainWindow is not null
            && desktop.MainWindow != window)
        {
            owner = desktop.MainWindow;
        }

        if (owner is not null)
        {
            return window.ShowDialog(owner);
        }

        window.Show();
        return null;
    }

    /// <summary>
    /// Runs a nested dispatcher frame until <paramref name="task"/> completes, so a
    /// modal dialog can be awaited synchronously without deadlocking the UI thread.
    /// </summary>
    public static void PumpUntilComplete(Task task)
    {
        if (!Dispatcher.UIThread.CheckAccess())
        {
            task.GetAwaiter().GetResult();
            return;
        }

        var frame = new DispatcherFrame();
        task.ContinueWith(
            _ => frame.Continue = false,
            CancellationToken.None,
            TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.Default);
        Dispatcher.UIThread.PushFrame(frame);
    }

    public static void ShowSync(this Window window)
    {
        window.Show();
    }

    public static void CloseSync(this Window window)
    {
        window.Close();
    }
}
