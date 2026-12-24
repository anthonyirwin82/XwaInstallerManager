using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace XwaInstallerLibCore.Controls;

/// <summary>
/// Builds the individual wizard pages.
/// </summary>
/// <remarks>
/// Extracted from <c>WizardWindow</c>, which used to construct every page inline.
/// Pages that need folder text boxes receive <see cref="FolderSelection"/>s so the
/// window keeps ownership of the validation and the pages stay dumb.
/// </remarks>
public sealed class WizardPageFactory
{
    public WizardPage CreatePage(string title, string? description)
    {
        return new WizardPage
        {
            Header = title,
            Description = description
        };
    }

    public WizardPage CreateInfoPage(string title, string subtitle, string line1, string line2, string company)
    {
        var page = CreatePage(title, subtitle);

        var stack = new StackPanel { Spacing = 12, Margin = new Thickness(28, 20, 28, 20) };
        stack.Children.Add(new TextBlock { Text = line1, TextWrapping = TextWrapping.Wrap });
        stack.Children.Add(new TextBlock { Text = line2, TextWrapping = TextWrapping.Wrap });
        stack.Children.Add(new TextBlock
        {
            Text = company,
            Opacity = 0.7,
            Margin = new Thickness(0, 24, 0, 0)
        });

        page.Body = stack;
        return page;
    }

    public WizardPage CreateRichTextPage(string title, string filePath, IPackageSource packageSource)
    {
        var page = CreatePage(title, "Press Page Down to see the rest of the document.");

        var scrollViewer = new ScrollViewer { Margin = new Thickness(24, 12, 24, 12) };
        var content = new SelectableTextBlock { TextWrapping = TextWrapping.Wrap };

        try
        {
            if (packageSource.Exists(filePath))
            {
                string text = packageSource.ReadAllText(filePath) ?? string.Empty;

                // RTF files are stripped to their visible text; Avalonia has no
                // built-in RTF renderer, so the plain text is shown instead.
                content.Text = filePath.EndsWith(".rtf", StringComparison.OrdinalIgnoreCase)
                    ? RtfText.Strip(text)
                    : text;
            }
            else
            {
                content.Text = "No document was provided with this package.";
            }
        }
        catch (Exception ex)
        {
            content.Text = ex.Message;
        }

        scrollViewer.Content = content;
        page.Body = scrollViewer;
        return page;
    }

    /// <summary>Destination folder page. The caller fills in the default on Enter.</summary>
    public WizardPage CreateDestinationFolderPage(
        string installText,
        string installTextLower,
        string packageName,
        FolderSelection selection,
        Func<TextBox?, Task> browse,
        Func<Task> copy,
        Action onEnter)
    {
        var page = CreatePage("Choose " + installText + " Location",
            "Choose the folder in which to " + installTextLower + " the " + packageName + ".");

        var stack = new StackPanel { Spacing = 10, Margin = new Thickness(24, 12, 24, 12) };

        stack.Children.Add(new TextBlock
        {
            TextWrapping = TextWrapping.Wrap,
            Text = $"Setup will {installTextLower} the {packageName} in the following folder. To {installTextLower} in a different folder, click Browse and select another folder. Click Next to continue."
        });

        var group = new GroupBox { Header = "Destination folder" };
        var groupStack = new StackPanel { Spacing = 8 };

        var row = new DockPanel { LastChildFill = true };

        var browseButton = new Button { Content = "Browse...", Margin = new Thickness(8, 0, 0, 0) };
        DockPanel.SetDock(browseButton, Dock.Right);

        var copyButton = new Button { Content = "Copy...", Margin = new Thickness(8, 0, 0, 0) };
        DockPanel.SetDock(copyButton, Dock.Right);

        var box = new TextBox { TextWrapping = TextWrapping.Wrap };
        var errorBlock = new TextBlock { Foreground = Brushes.OrangeRed, TextWrapping = TextWrapping.Wrap, IsVisible = false };

        browseButton.Click += async (_, _) => await browse(box);
        copyButton.Click += async (_, _) => await copy();

        row.Children.Add(browseButton);
        row.Children.Add(copyButton);
        row.Children.Add(box);

        groupStack.Children.Add(row);
        groupStack.Children.Add(errorBlock);
        group.Content = groupStack;
        stack.Children.Add(group);

        page.Body = new ScrollViewer { Content = stack };
        page.Enter += (_, _) => onEnter();

        // Assigning Box/ErrorBlock after construction keeps the selection in sync.
        selection.ErrorBlock = errorBlock;
        selection.Box = box;

        return page;
    }

    /// <summary>Game (X-Wing / TIE Fighter / XvT) folder page.</summary>
    public WizardPage CreateGameFolderPage(
        string title,
        string groupHeader,
        FolderSelection selection,
        Func<TextBox?, Task> browse,
        Func<string?> currentFolder)
    {
        var page = CreatePage(title, "Select the folder in which the game is installed.");
        var stack = new StackPanel { Spacing = 10, Margin = new Thickness(24, 12, 24, 12) };

        stack.Children.Add(new TextBlock
        {
            TextWrapping = TextWrapping.Wrap,
            Text = "Select the folder in which the game is installed. To select a different folder, click Browse and select another folder. Click Next to continue."
        });

        var group = new GroupBox { Header = groupHeader };
        var groupStack = new StackPanel { Spacing = 8 };
        var row = new DockPanel { LastChildFill = true };

        var browseButton = new Button { Content = "Browse...", Margin = new Thickness(8, 0, 0, 0) };
        DockPanel.SetDock(browseButton, Dock.Right);

        var box = new TextBox { Text = selection.Text ?? string.Empty, TextWrapping = TextWrapping.Wrap };
        var errorBlock = new TextBlock { Foreground = Brushes.OrangeRed, TextWrapping = TextWrapping.Wrap, IsVisible = false };

        browseButton.Click += async (_, _) => await browse(box);

        row.Children.Add(browseButton);
        row.Children.Add(box);

        groupStack.Children.Add(row);
        groupStack.Children.Add(errorBlock);
        group.Content = groupStack;
        stack.Children.Add(group);

        page.Body = new ScrollViewer { Content = stack };
        page.Enter += (_, _) =>
        {
            if (!string.IsNullOrEmpty(currentFolder()))
            {
                box.Text = selection.Text ?? string.Empty;
            }
        };

        selection.ErrorBlock = errorBlock;
        selection.Box = box;

        return page;
    }

    public WizardPage CreateRequirementsPage(Avalonia.Controls.Panel container, Action onEnter)
    {
        var page = CreatePage("Requirements", "Please review the following requirements before continuing.");
        page.Body = new ScrollViewer { Content = container };
        page.Enter += (_, _) => onEnter();
        return page;
    }

    public WizardPage CreateComponentsPage(Avalonia.Controls.Panel container, Action onEnter)
    {
        var page = CreatePage("Select Components", "Select which features you want to install.");
        page.Body = new ScrollViewer { Content = container };
        page.Enter += (_, _) => onEnter();
        return page;
    }

    public WizardPage CreateReadyPage(
        string installationText,
        string setupText,
        string installingTextLower,
        string installedTextLower,
        string installText,
        string installationTextLower,
        string packageName,
        out CheckBox createDesktopShortcuts,
        out CheckBox componentsLog)
    {
        var page = CreatePage(installationText,
            $"{setupText} is now ready to begin {installingTextLower} the {packageName} to your X-Wing Alliance folder.");

        var stack = new StackPanel { Spacing = 10, Margin = new Thickness(24, 12, 24, 12) };

        var options = new GroupBox { Header = "Additional Options" };
        var optionsStack = new StackPanel { Spacing = 4 };
        createDesktopShortcuts = new CheckBox { Content = "Create desktop shortcuts if available" };
        componentsLog = new CheckBox { Content = "Log selected components" };
        optionsStack.Children.Add(createDesktopShortcuts);
        optionsStack.Children.Add(componentsLog);
        options.Content = optionsStack;

        stack.Children.Add(options);
        stack.Children.Add(Wrap($"The {packageName} will now be {installedTextLower} to your X-Wing Alliance folder."));
        stack.Children.Add(Wrap($"It is recommended that you close all other applications before starting {setupText}."));
        stack.Children.Add(Wrap($"Click {installText} to start the {installationTextLower}."));

        page.Body = new ScrollViewer { Content = stack };
        return page;

        static TextBlock Wrap(string text) => new() { TextWrapping = TextWrapping.Wrap, Text = text };
    }

    /// <summary>The page chrome: header, description, and the page's content body.</summary>
    public Control BuildPageVisual(WizardPage page)
    {
        var root = new Grid { RowDefinitions = new RowDefinitions("Auto,Auto,*") };

        var header = new StackPanel { Margin = new Thickness(28, 24, 28, 0), Spacing = 4 };
        header.Children.Add(new TextBlock
        {
            Text = page.Header?.ToString() ?? string.Empty,
            FontSize = 22,
            FontWeight = FontWeight.SemiBold,
            TextWrapping = TextWrapping.Wrap
        });

        if (!string.IsNullOrEmpty(page.Description))
        {
            header.Children.Add(new TextBlock
            {
                Text = page.Description,
                Opacity = 0.75,
                TextWrapping = TextWrapping.Wrap
            });
        }

        Grid.SetRow(header, 0);
        root.Children.Add(header);

        if (page.Body is { } body)
        {
            // Going back to a page builds a new root around the same body, which must
            // leave the old root first.
            (body.Parent as Panel)?.Children.Remove(body);

            Grid.SetRow(body, 2);
            root.Children.Add(body);
        }

        return root;
    }
}
