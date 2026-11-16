using System.ComponentModel;
using System.Runtime.CompilerServices;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using XwaInstallerLibCore.Controls;
using XwaInstallerLibCore.Platform;

namespace XwaInstallerLibCore;

public partial class WizardWindow : Window, INotifyPropertyChanged
{
    private const string ModernHeaderImageFilePath = "modern-header.bmp";
    private const string ModernWizardImageFilePath = "modern-wizard.bmp";
    private const string LicenseFilePath = "License.rtf";
    private const string ReadmeFilePath = "Readme.rtf";
    private const string PackageConfigFilePath = "Package.json";

    private readonly WizardPageFactory _pageFactory = new();
    private readonly WizardNavigator _navigator;
    private readonly ComponentSelectionView _components = new();

    private readonly StackPanel _requirementsPanel = new() { Spacing = 8, Margin = new Avalonia.Thickness(24, 12, 24, 12) };

    private readonly FolderSelection _destination;
    private readonly FolderSelection _xwing;
    private readonly FolderSelection _tieFighter;
    private readonly FolderSelection _xwingVsTieFighter;

    private SetupPackage? _package;

    private CheckBox? _createDesktopShortcutsCheckBox;
    private CheckBox? _componentsLogCheckBox;

    public new event PropertyChangedEventHandler? PropertyChanged;

    public bool SkipReadmePage { get; set; }

    public bool IsSelectedResultSet { get; private set; }

    public string? SelectedInstallPath { get; private set; }

    public string? XWingInstallPath { get; private set; }

    public string? TieFighterInstallPath { get; private set; }

    public string? XWingVsTieFighterInstallPath { get; private set; }

    public List<Tuple<string, string>>? SelectedPackageItems { get; private set; }

    public bool LogSelectedComponents { get; private set; }

    public bool CreateDesktopShortcuts { get; private set; }

    public bool ValidateXWingDirectory { get; set; }

    public bool ValidateTieFighterDirectory { get; set; }

    public bool ValidateXWingVsTieFighterDirectory { get; set; }

    public bool RemoveTitlePage { get; set; }

    public bool RemoveLicensePage { get; set; }

    public bool RemoveInformationPage { get; set; }

    public string PackageCompany { get; set; } = string.Empty;

    public string PackageName { get; set; } = string.Empty;

    public string PackageNameShort { get; set; } = string.Empty;

    public string PackageTitle { get; set; } = string.Empty;

    public string PackageTitleCompleted { get; set; } = string.Empty;

    public string PackageVersion { get; set; } = string.Empty;

    public string PackageVersionDate { get; set; } = string.Empty;

    public SetupGuiText PackageGuiText { get; set; } = new();

    public List<SetupRequirement> SetupRequirements { get; set; } = new();

    /// <summary>Destination folder selection (the XWA install folder).</summary>
    public FolderSelection DestinationFolder => _destination;

    public WizardWindow()
    {
        InitializeComponent();

        _destination = new FolderSelection(ValidateDestinationFolder, OnDestinationValid);
        _xwing = new FolderSelection(
            value => XwaSettings.IsXWingDirectory(value)
                ? FolderValidation.Valid
                : FolderValidation.Invalid("WARNING: Invalid X-Wing Folder!!\n\nX-Wing has NOT been Detected in the Folder you've selected.\n\nPlease select a valid X-Wing Folder or reinstall X-Wing and try again."));
        _tieFighter = new FolderSelection(
            value => XwaSettings.IsTieFighterDirectory(value)
                ? FolderValidation.Valid
                : FolderValidation.Invalid("WARNING: Invalid TIE Fighter Folder!!\n\nTIE Fighter has NOT been Detected in the Folder you've selected.\n\nPlease select a valid TIE Fighter Folder or reinstall TIE Fighter and try again."));
        _xwingVsTieFighter = new FolderSelection(
            value => XwaSettings.IsXWingVsTieFighterDirectory(value)
                ? FolderValidation.Valid
                : FolderValidation.Invalid("WARNING: Invalid X-Wing vs TIE Fighter Folder!!\n\nX-Wing vs TIE Fighter has NOT been Detected in the Folder you've selected.\n\nPlease select a valid X-Wing vs TIE Fighter Folder or reinstall X-Wing vs TIE Fighter and try again."));

        _navigator = new WizardNavigator(pageHost, stepText, backButton, nextButton, finishButton, cancelButton, _pageFactory.BuildPageVisual);

        Opened += WizardWindow_Opened;
    }

    // ---------------------------------------------------------------------
    // Backwards-compatible text/state accessors used by MainCore and tests.
    // ---------------------------------------------------------------------

    public string? FolderText
    {
        get => _destination.Text;
        set => _destination.Text = value;
    }

    public string? XWingFolderText
    {
        get => _xwing.Text;
        set => _xwing.Text = value;
    }

    public string? TieFighterFolderText
    {
        get => _tieFighter.Text;
        set => _tieFighter.Text = value;
    }

    public string? XWingVsTieFighterFolderText
    {
        get => _xwingVsTieFighter.Text;
        set => _xwingVsTieFighter.Text = value;
    }

    private void WizardWindow_Opened(object? sender, EventArgs e)
    {
        try
        {
            SetPackageProperties();
            LoadModernWizardImageResource();
            BuildWizardPages();
            InitWizard();
            Title = PackageName + " " + PackageVersion + " " + PackageGuiText.SetupText;
            _navigator.ShowPage(0);
        }
        catch (Exception ex)
        {
            MessageService.ShowError(ex.ToString(), "XwaInstallerLibCore Config Error");
            Close();
        }
    }

    private void SetPackageProperties()
    {
        _package = Helpers.ReadJsonFile<SetupPackage>(PackageConfigFilePath);

        if (_package is null)
        {
            throw new InvalidOperationException("Package.json was not found or is invalid.");
        }

        ValidateXWingDirectory = _package.ValidateXWingDirectory;
        ValidateTieFighterDirectory = _package.ValidateTieFighterDirectory;
        ValidateXWingVsTieFighterDirectory = _package.ValidateXWingVsTieFighterDirectory;
        RemoveTitlePage = _package.RemoveTitlePage;
        RemoveLicensePage = _package.RemoveLicensePage;
        RemoveInformationPage = _package.RemoveInformationPage;
        PackageCompany = _package.Company;
        PackageName = _package.Name;
        PackageNameShort = _package.NameShort;
        PackageTitle = _package.Title;
        PackageTitleCompleted = _package.TitleCompleted;
        PackageVersion = _package.Version;
        PackageVersionDate = _package.VersionDate;
        PackageGuiText = _package.GuiText;
        SetupRequirements = _package.Requirements;
    }

    private void LoadModernWizardImageResource()
    {
        // Optional banner images; retained as a hook for packages that ship them.
        IPackageSource source = PackageSource.FromMainCore();
        _ = source.Exists(ModernHeaderImageFilePath);
        _ = source.Exists(ModernWizardImageFilePath);
    }

    // ---------------------------------------------------------------------
    // Folder validation
    // ---------------------------------------------------------------------

    private FolderValidation ValidateDestinationFolder(string value)
    {
        if (!XwaSettings.IsXWADirectory(value))
        {
            return FolderValidation.Invalid("WARNING: Invalid X-Wing: Alliance Destination Folder!!\n\nX-Wing: Alliance has NOT been Detected in the Destination Folder you've selected.\n\nPlease select a valid X-Wing: Alliance Destination Folder or reinstall X-Wing: Alliance and try again.");
        }

        if (!XwaSettings.IsXWAExeVersion202(value))
        {
            return FolderValidation.Invalid("WARNING: Incorrect game version!!\n\nX-Wing: Alliance has not yet been updated to version 2.02.\n\nPlease install the xwaupd202.exe before attempting to " + PackageGuiText.InstallTextLower + " the " + PackageName + ".");
        }

        if (XwaSettings.IsSteamDirectory(value) && !MessageService.ShowYesNo(
                "It seems that you have selected a Steam folder (" + value + "). It is recommended to install to a folder outside Steam. You can create a duplicate folder with the Copy button.\nDo you want to continue with the selected folder?",
                Title ?? "Setup"))
        {
            return FolderValidation.Invalid(null);
        }

        return FolderValidation.Valid;
    }

    private void OnDestinationValid(string value)
    {
        SetDefaultXWingFolder();
        SetDefaultTieFighterFolder();
        SetDefaultXWingVsTieFighterFolder();
        BuildPackageRequirementsPanel(SetupRequirements);
    }

    // ---------------------------------------------------------------------
    // Page construction
    // ---------------------------------------------------------------------

    private void BuildWizardPages()
    {
        _navigator.Clear();

        if (!RemoveTitlePage)
        {
            _navigator.Add(_pageFactory.CreateInfoPage(
                PackageTitle,
                PackageVersionDate,
                $"This wizard will guide you through the {PackageGuiText.InstallationTextLower} of the {PackageName}.",
                "Click Next to continue.",
                PackageCompany));
        }

        if (!RemoveLicensePage)
        {
            _navigator.Add(_pageFactory.CreateRichTextPage("License Agreement", LicenseFilePath, PackageSource.FromMainCore()));
        }

        if (!RemoveInformationPage)
        {
            _navigator.Add(_pageFactory.CreateRichTextPage("Information", ReadmeFilePath, PackageSource.FromMainCore()));
        }

        _navigator.Add(
            _pageFactory.CreateDestinationFolderPage(
                PackageGuiText.InstallText,
                PackageGuiText.InstallTextLower,
                PackageName,
                _destination,
                box => BrowseFolderAsync(box, _destination),
                CopyFolderAsync,
                SetDefaultDestinationFolder),
            _destination);

        if (ValidateXWingDirectory)
        {
            _navigator.Add(
                _pageFactory.CreateGameFolderPage(
                    "Select X-Wing Location",
                    "X-Wing folder",
                    _xwing,
                    box => BrowseFolderAsync(box, _xwing),
                    () => FolderText),
                _xwing);
        }

        if (ValidateTieFighterDirectory)
        {
            _navigator.Add(
                _pageFactory.CreateGameFolderPage(
                    "Select TIE Fighter Location",
                    "TIE Fighter folder",
                    _tieFighter,
                    box => BrowseFolderAsync(box, _tieFighter),
                    () => FolderText),
                _tieFighter);
        }

        if (ValidateXWingVsTieFighterDirectory)
        {
            _navigator.Add(
                _pageFactory.CreateGameFolderPage(
                    "Select X-Wing vs TIE Fighter Location",
                    "X-Wing vs TIE Fighter folder",
                    _xwingVsTieFighter,
                    box => BrowseFolderAsync(box, _xwingVsTieFighter),
                    () => FolderText),
                _xwingVsTieFighter);
        }

        _navigator.Add(_pageFactory.CreateRequirementsPage(_requirementsPanel, () => BuildPackageRequirementsPanel(SetupRequirements)));

        _navigator.Add(_pageFactory.CreateComponentsPage(_components.View, () => _components.Build(_package?.Groups ?? new List<SetupGroup>())));

        _navigator.Add(_pageFactory.CreateReadyPage(
            PackageGuiText.InstallationText,
            PackageGuiText.SetupText,
            PackageGuiText.InstallingTextLower,
            PackageGuiText.InstalledTextLower,
            PackageGuiText.InstallText,
            PackageGuiText.InstallationTextLower,
            PackageName,
            out _createDesktopShortcutsCheckBox,
            out _componentsLogCheckBox));
    }

    private void BuildPackageRequirementsPanel(List<SetupRequirement> requirements)
    {
        _requirementsPanel.Children.Clear();

        if (!_destination.CanSelectNextPage || string.IsNullOrEmpty(FolderText))
        {
            return;
        }

        foreach (SetupRequirement requirement in requirements)
        {
            bool flag = requirement.IsValid(FolderText);

            var groupBox = new GroupBox
            {
                Header = string.IsNullOrEmpty(requirement.Name) ? null : new TextBlock { Text = requirement.Name, FontWeight = FontWeight.Bold },
                Foreground = flag ? null : Brushes.OrangeRed
            };

            var dockPanel = new DockPanel { LastChildFill = true };
            var checkBox = new CheckBox { IsChecked = flag, IsEnabled = false, Margin = new Avalonia.Thickness(8) };
            DockPanel.SetDock(checkBox, Dock.Right);

            dockPanel.Children.Add(checkBox);
            dockPanel.Children.Add(new TextBlock { Text = requirement.Description, TextWrapping = Avalonia.Media.TextWrapping.Wrap, Margin = new Avalonia.Thickness(8) });
            groupBox.Content = dockPanel;
            _requirementsPanel.Children.Add(groupBox);
        }
    }

    // ---------------------------------------------------------------------
    // Navigation
    // ---------------------------------------------------------------------

    private void OnBackClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e) => _navigator.Back();

    private void OnNextClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e) => _navigator.Next();

    private void OnFinishClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        var items = new List<Tuple<string, string>>();
        _components.CollectSelectedItems(items);

        SelectedInstallPath = FolderText;
        XWingInstallPath = XWingFolderText;
        TieFighterInstallPath = TieFighterFolderText;
        XWingVsTieFighterInstallPath = XWingVsTieFighterFolderText;
        SelectedPackageItems = items;
        LogSelectedComponents = _componentsLogCheckBox?.IsChecked == true;
        CreateDesktopShortcuts = _createDesktopShortcutsCheckBox?.IsChecked == true;
        IsSelectedResultSet = true;

        Close();
    }

    private void OnCancelClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        SelectedPackageItems = null;
        Close();
    }

    // ---------------------------------------------------------------------
    // Defaults / dialogs
    // ---------------------------------------------------------------------

    private void InitWizard()
    {
        if (_componentsLogCheckBox is not null)
        {
            _componentsLogCheckBox.IsChecked = XwaSettings.ReadDestinationFolderFromCurrentDirectory() is not null;
        }

        if (_createDesktopShortcutsCheckBox is not null)
        {
            _createDesktopShortcutsCheckBox.IsChecked = false;
        }

        InitWizardCurrentDirectory();

        if (!string.IsNullOrEmpty(MainCore.PackageSuggestedInstallPath))
        {
            FolderText = MainCore.PackageSuggestedInstallPath;
        }
    }

    private void InitWizardCurrentDirectory()
    {
        string? text = XwaSettings.ReadDestinationFolderFromCurrentDirectory();

        if (string.IsNullOrEmpty(text))
        {
            return;
        }

        if ((ValidateXWingDirectory && !XwaSettings.DoesXWADirectoryReferenceValidXWingDirectory(text)) ||
            (ValidateTieFighterDirectory && !XwaSettings.DoesXWADirectoryReferenceValidTieFighterDirectory(text)) ||
            (ValidateXWingVsTieFighterDirectory && !XwaSettings.DoesXWADirectoryReferenceValidXWingVsTieFighterDirectory(text)))
        {
            return;
        }

        if (SetupRequirements.Count != 0 && SetupRequirements.Any(requirement => !requirement.IsValid(text)))
        {
            return;
        }

        if (SkipReadmePage)
        {
            int componentsIndex = _navigator.Pages
                .Select((page, index) => (page, index))
                .Where(entry => entry.page.Page.Header?.ToString() == "Select Components")
                .Select(entry => entry.index)
                .FirstOrDefault(-1);

            if (componentsIndex >= 0)
            {
                _navigator.ShowPage(componentsIndex);
            }
        }
    }

    private void SetDefaultDestinationFolder()
    {
        string? text = XwaSettings.ReadDestinationFolder();

        if (!string.IsNullOrEmpty(text))
        {
            FolderText = text;
        }
    }

    private void SetDefaultXWingFolder()
    {
        if (!ValidateXWingDirectory || !string.IsNullOrEmpty(XWingFolderText) || string.IsNullOrEmpty(FolderText))
        {
            return;
        }

        string? text = XwaSettings.ReadXWingDirectorySetting(FolderText);

        if (!string.IsNullOrEmpty(text) && XwaSettings.IsXWingDirectory(text))
        {
            XWingFolderText = text;
        }
    }

    private void SetDefaultTieFighterFolder()
    {
        if (!ValidateTieFighterDirectory || !string.IsNullOrEmpty(TieFighterFolderText) || string.IsNullOrEmpty(FolderText))
        {
            return;
        }

        string? text = XwaSettings.ReadTieFighterDirectorySetting(FolderText);

        if (!string.IsNullOrEmpty(text) && XwaSettings.IsTieFighterDirectory(text))
        {
            TieFighterFolderText = text;
        }
    }

    private void SetDefaultXWingVsTieFighterFolder()
    {
        if (!ValidateXWingVsTieFighterDirectory || !string.IsNullOrEmpty(XWingVsTieFighterFolderText) || string.IsNullOrEmpty(FolderText))
        {
            return;
        }

        string? text = XwaSettings.ReadXWingVsTieFighterDirectorySetting(FolderText);

        if (!string.IsNullOrEmpty(text) && XwaSettings.IsXWingVsTieFighterDirectory(text))
        {
            XWingVsTieFighterFolderText = text;
        }
    }

    private async Task BrowseFolderAsync(TextBox? target, FolderSelection selection)
    {
        if (target is null)
        {
            return;
        }

        IStorageProvider? storage = StorageProvider;

        if (storage is null)
        {
            return;
        }

        string title = "Select the folder to " + PackageGuiText.InstallTextLower + " the " + PackageName + " in:";

        try
        {
            IStorageFolder? start = null;

            if (!string.IsNullOrEmpty(target.Text))
            {
                try
                {
                    start = await storage.TryGetFolderFromPathAsync(target.Text);
                }
                catch
                {
                    start = null;
                }
            }

            IReadOnlyList<IStorageFolder> results = await storage.OpenFolderPickerAsync(new FolderPickerOpenOptions
            {
                Title = title,
                AllowMultiple = false,
                SuggestedStartLocation = start
            });

            if (results.Count == 0)
            {
                return;
            }

            string? path = results[0].TryGetLocalPath();

            if (!string.IsNullOrEmpty(path))
            {
                target.Text = path;
                selection.Text = path;
            }
        }
        catch (Exception ex)
        {
            MessageService.ShowError(ex.Message, title);
        }
    }

    private async Task CopyFolderAsync()
    {
        if (string.IsNullOrEmpty(FolderText) || !Directory.Exists(FolderText) || StorageProvider is null)
        {
            return;
        }

        try
        {
            string source = Path.GetFullPath(FolderText);
            IStorageFolder? start = await StorageProvider.TryGetFolderFromPathAsync(Path.GetDirectoryName(source) ?? source);

            IReadOnlyList<IStorageFolder> results = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
            {
                Title = "Create a new folder",
                AllowMultiple = false,
                SuggestedStartLocation = start
            });

            if (results.Count == 0)
            {
                return;
            }

            string? path = results[0].TryGetLocalPath();

            if (string.IsNullOrEmpty(path))
            {
                return;
            }

            string destination = Path.GetFullPath(path);

            if (string.Equals(source, destination, StringComparison.OrdinalIgnoreCase))
            {
                MessageService.ShowWarning("Please select a new folder.\nFolder is " + destination);
                return;
            }

            if (!Directory.Exists(destination))
            {
                MessageService.ShowWarning("The selected folder does not exist.\nFolder is " + destination);
                return;
            }

            if (Directory.EnumerateFileSystemEntries(destination).Any())
            {
                MessageService.ShowWarning("The selected folder is not empty.\nFolder is " + destination);
                return;
            }

            busyPanel.IsVisible = true;
            busyText.Text = "Copying " + source + "...";

            TransferResult result = await Task.Run(() =>
                FileTransfer.CopyWithProgress(source, destination, null, true, true));

            busyPanel.IsVisible = false;

            if (result == TransferResult.Success)
            {
                FolderText = destination;
            }
            else
            {
                MessageService.ShowError($"Copy folder:\nSource is {source}\nDestination is {destination}\nResult is {result}");
            }
        }
        catch (Exception ex)
        {
            busyPanel.IsVisible = false;
            MessageService.ShowError(ex.ToString());
        }
    }

    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
