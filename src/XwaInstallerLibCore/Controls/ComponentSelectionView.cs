using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;

namespace XwaInstallerLibCore.Controls;

/// <summary>
/// The "Select Components" panel: builds the group/item tree from the package's
/// <see cref="SetupGroup"/>s and reads the selection back.
/// </summary>
/// <remarks>
/// This used to live in <c>WizardWindow</c> along with three private nested
/// classes (<c>GroupEntry</c>, <c>ToggleEntry</c>, <c>SetupGroupBox</c>).
/// </remarks>
public sealed class ComponentSelectionView
{
    private readonly StackPanel _panel = new() { Spacing = 8, Margin = new Thickness(24, 12, 24, 12) };

    private readonly List<SetupGroupBox> _groupBoxes = new();

    public StackPanel View => _panel;

    /// <summary>Rebuilds the panel for <paramref name="groups"/>.</summary>
    public void Build(IReadOnlyList<SetupGroup> groups)
    {
        _panel.Children.Clear();
        _groupBoxes.Clear();

        foreach (SetupGroup group in groups)
        {
            var groupBox = new GroupBox
            {
                Header = string.IsNullOrEmpty(group.Name) ? null : new TextBlock { Text = group.Name, FontWeight = FontWeight.Bold }
            };

            if (string.Equals(group.VisibilityKey, "hide", StringComparison.OrdinalIgnoreCase))
            {
                groupBox.IsVisible = false;
            }

            var groupStack = new StackPanel { Spacing = 6 };
            var entries = new List<GroupEntry>();

            foreach (SetupItem item in group.Items)
            {
                var itemStack = new StackPanel { Spacing = 2 };
                itemStack.Children.Add(new TextBlock { Text = item.Name, TextWrapping = TextWrapping.Wrap });

                TextBlock? description = null;

                if (item.IsDescriptionVisible)
                {
                    description = new TextBlock { Text = item.Description, TextWrapping = TextWrapping.Wrap, Opacity = 0.75 };
                    itemStack.Children.Add(description);
                }

                ToggleEntry toggle;

                if (group.IsSwitch)
                {
                    var radio = new RadioButton
                    {
                        GroupName = group.VisibilityKey,
                        Content = itemStack,
                        IsEnabled = !item.IsFixed,
                        IsChecked = !item.IsFixed && item.IsSelected
                    };
                    groupStack.Children.Add(radio);
                    toggle = new ToggleEntry(radio, item, groupBox);
                }
                else
                {
                    var checkBox = new CheckBox
                    {
                        Content = itemStack,
                        IsChecked = item.IsSelected,
                        IsEnabled = !item.IsFixed
                    };
                    groupStack.Children.Add(checkBox);
                    toggle = new ToggleEntry(checkBox, item, groupBox);
                }

                if (description is not null)
                {
                    description.IsVisible = toggle.IsChecked;
                    toggle.Changed += () => description.IsVisible = toggle.IsChecked;
                }

                entries.Add(new GroupEntry(item, toggle));
            }

            _groupBoxes.Add(new SetupGroupBox(group, groupBox, entries));
            groupBox.Content = groupStack;
            _panel.Children.Add(groupBox);
        }
    }

    /// <summary>
    /// Appends one (key, display name) pair per selected item of every visible
    /// group.
    /// </summary>
    public void CollectSelectedItems(List<Tuple<string, string>> items)
    {
        foreach (SetupGroupBox groupBox in _groupBoxes)
        {
            if (string.Equals(groupBox.Group.VisibilityKey, "hide", StringComparison.OrdinalIgnoreCase) && !groupBox.GroupBox.IsVisible)
            {
                continue;
            }

            string prefix = groupBox.Group.Name;

            foreach (GroupEntry entry in groupBox.Entries)
            {
                if (!entry.Toggle.IsChecked)
                {
                    continue;
                }

                string name = string.IsNullOrEmpty(prefix) ? entry.Item.Name : prefix + " - " + entry.Item.Name;
                items.Add(Tuple.Create(entry.Item.Key, name));
            }
        }
    }

    private sealed class GroupEntry
    {
        public GroupEntry(SetupItem item, ToggleEntry toggle)
        {
            Item = item;
            Toggle = toggle;
        }

        public SetupItem Item { get; }

        public ToggleEntry Toggle { get; }
    }

    private sealed class ToggleEntry
    {
        private readonly ToggleButton _button;

        public ToggleEntry(ToggleButton button, SetupItem item, GroupBox groupBox)
        {
            _button = button;
            Item = item;
            GroupBox = groupBox;
            button.IsCheckedChanged += (_, _) => Changed?.Invoke();
        }

        public event Action? Changed;

        public SetupItem Item { get; }

        public GroupBox GroupBox { get; }

        public bool IsChecked => _button.IsChecked == true;
    }

    private sealed class SetupGroupBox
    {
        public SetupGroupBox(SetupGroup group, GroupBox groupBox, List<GroupEntry> entries)
        {
            Group = group;
            GroupBox = groupBox;
            Entries = entries;
        }

        public SetupGroup Group { get; }

        public GroupBox GroupBox { get; }

        public List<GroupEntry> Entries { get; }
    }
}
