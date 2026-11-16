using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Material.Icons;
using Material.Icons.Avalonia;

namespace XwaInstallerLibCore;

public partial class MessageDialog : Window
{
    private bool _result;

    public MessageDialog()
    {
        InitializeComponent();
    }

    public MessageDialog(string title, string message, MessageBoxKind kind)
        : this()
    {
        Title = title;
        titleText.Text = title;
        messageText.Text = message;

        (MaterialIconKind iconKind, IBrush brush) = kind switch
        {
            MessageBoxKind.Error => (MaterialIconKind.AlertCircle, Brushes.IndianRed),
            MessageBoxKind.Warning => (MaterialIconKind.Alert, Brushes.Orange),
            MessageBoxKind.Question => (MaterialIconKind.HelpCircle, Brushes.DodgerBlue),
            _ => (MaterialIconKind.Information, Brushes.DodgerBlue)
        };

        icon.Kind = iconKind;
        icon.Foreground = brush;

        if (kind == MessageBoxKind.Question)
        {
            yesButton.IsVisible = true;
            noButton.IsVisible = true;
            okButton.IsVisible = false;
        }
    }

    public bool ShowDialogSync(Window? owner = null)
    {
        // Never block the UI thread with GetResult() here: the dialog can only be
        // painted by that same thread, so blocking deadlocks and the app freezes.
        Task? dialogTask = WindowExtensions.ShowDialogOrShowAsync(this, owner);

        if (dialogTask is null)
        {
            // No owner available (e.g. headless): do not block.
            return _result;
        }

        WindowExtensions.PumpUntilComplete(dialogTask);
        return _result;
    }

    private void OnOkClick(object? sender, RoutedEventArgs e)
    {
        _result = true;
        Close();
    }

    private void OnYesClick(object? sender, RoutedEventArgs e)
    {
        _result = true;
        Close();
    }

    private void OnNoClick(object? sender, RoutedEventArgs e)
    {
        _result = false;
        Close();
    }
}
