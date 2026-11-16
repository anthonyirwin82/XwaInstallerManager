using XwaInstallerLibCore;

namespace XwaInstallerManager.Services;

/// <summary>
/// The user-facing prompts the package services need.
/// </summary>
/// <remarks>
/// Extracted so the download/install services can be tested without an Avalonia
/// window; the default implementation forwards to <see cref="MessageService"/>.
/// </remarks>
public interface IDialogs
{
    void ShowError(string message, string title = "Error");

    void ShowInformation(string message, string title = "Information");

    void ShowWarning(string message, string title = "Warning");

    bool ShowYesNo(string message, string title = "Question");
}

/// <summary>Default <see cref="IDialogs"/> backed by <see cref="MessageService"/>.</summary>
public sealed class MessageServiceDialogs : IDialogs
{
    public static readonly MessageServiceDialogs Instance = new();

    public void ShowError(string message, string title = "Error") => MessageService.ShowError(message, title);

    public void ShowInformation(string message, string title = "Information") => MessageService.ShowInformation(message, title);

    public void ShowWarning(string message, string title = "Warning") => MessageService.ShowWarning(message, title);

    public bool ShowYesNo(string message, string title = "Question") => MessageService.ShowYesNo(message, title);
}
