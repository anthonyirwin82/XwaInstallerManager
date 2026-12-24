using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Xunit;
using XwaInstallerLibCore;
using XwaInstallerLibCore.Controls;

namespace XwaInstallerManager.Tests;

/// <summary>
/// The controls on a wizard page must actually be drawn, not just constructed.
/// </summary>
public class WizardPageRenderingTests
{
    [AvaloniaFact]
    public void DestinationPage_ShowsPathBoxAndButtons()
    {
        var factory = new WizardPageFactory();
        WizardPage page = CreateDestinationPage(factory);

        var window = new Window { Width = 820, Height = 640, Content = factory.BuildPageVisual(page) };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        List<double> boxWidths = window.GetVisualDescendants().OfType<TextBox>().Select(box => box.Bounds.Width).ToList();
        List<string?> buttons = window.GetVisualDescendants().OfType<Button>().Select(button => button.Content?.ToString()).ToList();

        window.Close();

        Assert.True(Assert.Single(boxWidths) > 100, "The path box should be drawn wide enough to use.");
        Assert.Contains("Browse...", buttons);
        Assert.Contains("Copy...", buttons);
    }

    [AvaloniaFact]
    public void Page_CanBeShownAgainAfterGoingBack()
    {
        var factory = new WizardPageFactory();
        WizardPage page = CreateDestinationPage(factory);

        var window = new Window { Width = 820, Height = 640, Content = factory.BuildPageVisual(page) };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        window.Content = factory.BuildPageVisual(page);
        Dispatcher.UIThread.RunJobs();

        int boxes = window.GetVisualDescendants().OfType<TextBox>().Count();

        window.Close();

        Assert.Equal(1, boxes);
    }

    private static WizardPage CreateDestinationPage(WizardPageFactory factory)
        => factory.CreateDestinationFolderPage(
            "Install",
            "install",
            "Test Mod",
            new FolderSelection(_ => FolderValidation.Valid),
            _ => Task.CompletedTask,
            () => Task.CompletedTask,
            () => { });
}
