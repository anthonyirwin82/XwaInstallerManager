using System.Collections.ObjectModel;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;

namespace XwaInstallerLibCore;

/// <summary>
/// Model for one row in the installer log.
/// </summary>
/// <remarks>
/// The old console stored live Avalonia <c>Control</c> instances in its log
/// collection and mutated them by hand. Keeping plain data here means the log can
/// be produced (and asserted on) without a window.
/// </remarks>
public abstract class InstallerLogEntry : ObservableObject
{
    private string _text = string.Empty;

    /// <summary>Human-readable text. For a progress row this is the label.</summary>
    public string Text
    {
        get => _text;
        set => SetProperty(ref _text, value);
    }

    public abstract override string ToString();
}

/// <summary>A plain text line.</summary>
public sealed class InstallerLogText : InstallerLogEntry
{
    public InstallerLogText(string text)
    {
        Text = text;
    }

    public override string ToString() => Text;
}

/// <summary>A text label plus a determinate progress bar.</summary>
public sealed class InstallerLogProgress : InstallerLogEntry
{
    private int _position;
    private int _count;

    public InstallerLogProgress(string text, int position, int count)
    {
        Text = text;
        _position = position;
        _count = count;
    }

    public int Position
    {
        get => _position;
        set
        {
            if (SetProperty(ref _position, value))
            {
                OnPropertyChanged(nameof(PercentText));
                OnPropertyChanged(nameof(DisplayText));
            }
        }
    }

    public int Count
    {
        get => _count;
        set
        {
            if (SetProperty(ref _count, value))
            {
                OnPropertyChanged(nameof(PercentText));
                OnPropertyChanged(nameof(DisplayText));
            }
        }
    }

    public string PercentText => $"{(Count <= 0 ? 0f : (float)Position * 100f / Count):F1} % [{Position}/{Count}]";

    public string DisplayText => Text + ": " + PercentText;

    public override string ToString() => DisplayText;
}

/// <summary>
/// The installer's job-progress log, independent of any window.
/// </summary>
public interface IInstallerLog
{
    void AddText(string text);

    void AddProgress(string left, int position, int count);

    void UpdateLastText(string text);

    void UpdateLastProgress(string left, int position, int count);

    void RemoveLastItem();
}

/// <summary>
/// Observable log model. Implements <see cref="IInstallerLog"/> so installer code
/// can log to it without referencing <see cref="ConsoleWindow"/>.
/// </summary>
/// <remarks>
/// Mutations are marshalled to the UI thread; outside a UI session (unit tests) they
/// run inline. Unlike the old <c>ConsoleWindow</c> helpers, which always queued with
/// <c>Dispatcher.UIThread.Post</c>, a call already on the UI thread is applied
/// immediately. Both orderings are equivalent for the log's content.
/// </remarks>
public sealed class InstallerLog : ObservableObject, IInstallerLog
{
    public ObservableCollection<InstallerLogEntry> Entries { get; } = new();

    public void AddText(string text)
        => Post(() => Entries.Add(new InstallerLogText(text)));

    public void AddProgress(string left, int position, int count)
        => Post(() => Entries.Add(new InstallerLogProgress(left, position, count)));

    public void UpdateLastText(string text)
        => Post(() =>
        {
            if (Entries.Count == 0)
            {
                return;
            }

            if (Entries[^1] is InstallerLogText entry)
            {
                entry.Text = text;
            }
            else
            {
                Entries[^1] = new InstallerLogText(text);
            }
        });

    public void UpdateLastProgress(string left, int position, int count)
        => Post(() =>
        {
            if (Entries.Count == 0)
            {
                return;
            }

            if (Entries[^1] is InstallerLogProgress entry)
            {
                entry.Text = left;
                entry.Position = position;
                entry.Count = count;
            }
            else
            {
                Entries[^1] = new InstallerLogProgress(left, position, count);
            }
        });

    public void RemoveLastItem()
        => Post(() =>
        {
            if (Entries.Count != 0)
            {
                Entries.RemoveAt(Entries.Count - 1);
            }
        });

    /// <summary>
    /// Applies <paramref name="action"/> to <see cref="Entries"/>.
    /// </summary>
    /// <remarks>
    /// The result is the same on any thread, but the work is done on the UI thread
    /// when it is called from elsewhere. The old <c>ConsoleWindow</c> always queued
    /// with <c>Dispatcher.UIThread.Post</c>, which deferred updates to the next frame
    /// even when already on the UI thread; that made progress rows surface after the
    /// text row that preceded them. Applying immediately when already on the UI thread
    /// keeps entry order deterministic (and keeps the log readable from unit tests
    /// without pumping the dispatcher).
    /// </remarks>
    private static void Post(Action action)
    {
        Dispatcher dispatcher = Dispatcher.UIThread;

        if (dispatcher.CheckAccess())
        {
            action();
            return;
        }

        dispatcher.Post(action);
    }
}

/// <summary>An <see cref="IInstallerLog"/> that discards everything.</summary>
public sealed class NullInstallerLog : IInstallerLog
{
    public static readonly NullInstallerLog Instance = new();

    public void AddText(string text)
    {
    }

    public void AddProgress(string left, int position, int count)
    {
    }

    public void UpdateLastText(string text)
    {
    }

    public void UpdateLastProgress(string left, int position, int count)
    {
    }

    public void RemoveLastItem()
    {
    }
}

/// <summary>Adapts a <see cref="ConsoleWindow"/> to <see cref="IInstallerLog"/>.</summary>
public sealed class WindowInstallerLog : IInstallerLog
{
    private readonly ConsoleWindow _window;

    public WindowInstallerLog(ConsoleWindow window)
    {
        _window = window;
    }

    public void AddText(string text) => _window.LogAddText(text);

    public void AddProgress(string left, int position, int count) => _window.LogAddProgress(left, position, count);

    public void UpdateLastText(string text) => _window.LogUpdateLastText(text);

    public void UpdateLastProgress(string left, int position, int count) => _window.LogUpdateLastProgress(left, position, count);

    public void RemoveLastItem() => _window.LogRemoveLastItem();
}
