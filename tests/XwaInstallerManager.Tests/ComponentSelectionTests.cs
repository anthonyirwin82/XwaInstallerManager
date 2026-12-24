using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Xunit;
using XwaInstallerLibCore;
using XwaInstallerLibCore.Controls;

namespace XwaInstallerManager.Tests;

/// <summary>
/// The default choices of a package must reach the installer, also those of
/// groups that the wizard does not show.
/// </summary>
public class ComponentSelectionTests
{
    [AvaloniaFact]
    public void HiddenGroups_AreInstalledByTheirDefaults()
    {
        // XWAU 2025 has its ships, effects and movies in groups like the second one.
        // Hiding them only keeps the wizard short.
        List<string> keys = SelectDefaults(
            Group("", false, Item("Core", isSelected: true, isFixed: true)),
            Group("hide", false, Item("Flightmodels", isSelected: true, isFixed: true)),
            Group("HIDE", false, Item("Effects", isSelected: true, isFixed: true)),
            Group("hide", false, Item("Optional", isSelected: false, isFixed: false)));

        Assert.Equal(new[] { "Core", "Flightmodels", "Effects" }, keys);
    }

    [AvaloniaFact]
    public void ChoicesWithoutAVisibilityKey_DoNotSwitchEachOtherOff()
    {
        // The aspect ratio and the graphics preset of XWAU 2025.
        List<string> keys = SelectDefaults(
            Group("", true, Item("Wide", isSelected: true), Item("Narrow")),
            Group("", true, Item("Low"), Item("Medium", isSelected: true), Item("High")));

        Assert.Equal(new[] { "Wide", "Medium" }, keys);
    }

    private static List<string> SelectDefaults(params SetupGroup[] groups)
    {
        var view = new ComponentSelectionView();
        view.Build(groups);

        var window = new Window { Width = 820, Height = 640, Content = view.View };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        var items = new List<Tuple<string, string>>();
        view.CollectSelectedItems(items);

        window.Close();

        return items.Select(item => item.Item1).ToList();
    }

    private static SetupGroup Group(string visibilityKey, bool isSwitch, params SetupItem[] items)
    {
        var group = new SetupGroup { VisibilityKey = visibilityKey, Name = "Group", IsSwitch = isSwitch };
        group.Items.AddRange(items);
        return group;
    }

    private static SetupItem Item(string key, bool isSelected = false, bool isFixed = false)
        => new() { Key = key, Name = key, IsSelected = isSelected, IsFixed = isFixed };
}
