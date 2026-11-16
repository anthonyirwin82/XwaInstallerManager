using Avalonia.Controls;

namespace XwaInstallerLibCore.Controls;

/// <summary>Per-page state the navigator needs in order to allow a move.</summary>
public sealed class NavigationPage
{
    public NavigationPage(WizardPage page, FolderSelection? selection = null)
    {
        Page = page;
        Selection = selection;
    }

    public WizardPage Page { get; }

    /// <summary>When set, the page can only be left once the folder validates.</summary>
    public FolderSelection? Selection { get; }
}

/// <summary>
/// Page list and back/next/finish gating for <c>WizardWindow</c>.
/// </summary>
/// <remarks>
/// Replaces the window's <c>ShowPage</c>/<c>UpdateNavigation</c>/
/// <c>CanLeaveCurrentPage</c>/<c>IndexOfPage</c> cluster. The old
/// <c>CanLeaveCurrentPage</c> matched pages by title string; this version takes the
/// page's <see cref="FolderSelection"/> directly, so the mapping cannot drift.
/// </remarks>
public sealed class WizardNavigator
{
    private readonly List<NavigationPage> _pages = new();
    private readonly Avalonia.Controls.Panel _pageHost;
    private readonly TextBlock _stepText;
    private readonly Button _backButton;
    private readonly Button _nextButton;
    private readonly Button _finishButton;
    private readonly Button _cancelButton;
    private readonly Func<WizardPage, Control> _buildPageVisual;

    public WizardNavigator(
        Avalonia.Controls.Panel pageHost,
        TextBlock stepText,
        Button backButton,
        Button nextButton,
        Button finishButton,
        Button cancelButton,
        Func<WizardPage, Control> buildPageVisual)
    {
        _pageHost = pageHost;
        _stepText = stepText;
        _backButton = backButton;
        _nextButton = nextButton;
        _finishButton = finishButton;
        _cancelButton = cancelButton;
        _buildPageVisual = buildPageVisual;
    }

    public IReadOnlyList<NavigationPage> Pages => _pages;

    public int CurrentIndex { get; private set; }

    public WizardPage? CurrentPage => CurrentIndex >= 0 && CurrentIndex < _pages.Count ? _pages[CurrentIndex].Page : null;

    public void Clear() => _pages.Clear();

    /// <summary>Adds a page without navigation state of its own.</summary>
    public WizardPage Add(WizardPage page)
    {
        _pages.Add(new NavigationPage(page));
        return page;
    }

    /// <summary>Adds a page that can only be left once <paramref name="selection"/> validates.</summary>
    public WizardPage Add(WizardPage page, FolderSelection selection)
    {
        _pages.Add(new NavigationPage(page, selection));
        selection.Changed += UpdateNavigation;
        return page;
    }

    public void ShowPage(int index)
    {
        if (index < 0 || index >= _pages.Count)
        {
            return;
        }

        CurrentIndex = index;
        WizardPage page = _pages[index].Page;

        _pageHost.Children.Clear();
        _pageHost.Children.Add(_buildPageVisual(page));

        _stepText.Text = $"Step {index + 1} of {_pages.Count}";
        page.RaiseEnter();
        UpdateNavigation();
    }

    /// <summary>True when the current page's validation allows going forward.</summary>
    public bool CanLeaveCurrentPage()
    {
        if (_pages.Count == 0)
        {
            return false;
        }

        NavigationPage current = _pages[CurrentIndex];
        return current.Selection?.CanSelectNextPage ?? current.Page.CanSelectNextPage;
    }

    public void Back()
    {
        if (CurrentIndex > 0)
        {
            ShowPage(CurrentIndex - 1);
        }
    }

    public void Next()
    {
        if (!CanLeaveCurrentPage())
        {
            return;
        }

        if (CurrentIndex < _pages.Count - 1)
        {
            ShowPage(CurrentIndex + 1);
        }
    }

    public void UpdateNavigation()
    {
        if (_pages.Count == 0)
        {
            return;
        }

        WizardPage page = _pages[CurrentIndex].Page;
        bool isLast = CurrentIndex >= _pages.Count - 1;

        _backButton.IsEnabled = CurrentIndex > 0;
        _nextButton.IsVisible = !isLast;
        _nextButton.IsEnabled = CanLeaveCurrentPage();
        _finishButton.IsVisible = isLast;
        _finishButton.IsEnabled = isLast;
        _cancelButton.IsVisible = page.CanCancel;
    }
}
