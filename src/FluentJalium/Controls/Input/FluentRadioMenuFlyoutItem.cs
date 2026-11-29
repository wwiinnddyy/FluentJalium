using Jalium.UI;
using Jalium.UI.Controls;

namespace FluentJalium.Controls;

/// <summary>
/// A native <see cref="ToggleMenuFlyoutItem"/> that behaves as a radio choice within its
/// <see cref="GroupName"/> while retaining the host's Click, Command, keyboard navigation and menu closure.
/// </summary>
/// <remarks>
/// <para>
/// Jalium.UI 26.11.0 has ToggleMenuFlyoutItem but no RadioMenuFlyoutItem. This leaf overrides only the native
/// pre-invocation hook: an unchecked item becomes checked and selects its group; invoking the selected item
/// leaves it checked. <see cref="MenuFlyoutItem.InvokeItem"/> still raises Click, executes Command and closes the
/// ancestor popup chain in its original order (MenuFlyoutItem.cs:365-370 in the host reference).
/// </para>
/// <para>
/// The group map follows WinUI <c>RadioMenuFlyoutItem.cpp:10-41,65-111</c>: entries are weak, selecting one item
/// unchecks the previous member, user invocation cannot uncheck the selected member, and Loaded/Unloaded add or
/// remove the current selection. Programmatic <see cref="IsChecked"/> assignment remains writable; true also
/// selects the group, while false clears it. The map is UI-thread affine.
/// </para>
/// <para>
/// The style is BasedOn the native toggle-menu style. The control continues to paint its own label and check
/// mark, so this leaf adds no second content painter (docs/astra/audits/menu-flyout.md).
/// </para>
/// </remarks>
public class FluentRadioMenuFlyoutItem : ToggleMenuFlyoutItem
{
    private const string DefaultStyleResourceKey = "DefaultFluentRadioMenuFlyoutItemStyle";

    private static readonly Dictionary<string, WeakReference<FluentRadioMenuFlyoutItem>> SelectionMap = new(StringComparer.Ordinal);

    private Style? _appliedDefaultStyle;

    static FluentRadioMenuFlyoutItem()
    {
        // Metadata merge retains ToggleMenuFlyoutItem's self-paint invalidation while this callback adds grouping.
        IsCheckedProperty.OverrideMetadata(
            typeof(FluentRadioMenuFlyoutItem),
            new FrameworkPropertyMetadata(false, OnIsCheckedChanged));
    }

    /// <summary>Identifies the <see cref="GroupName"/> dependency property.</summary>
    public static readonly DependencyProperty GroupNameProperty = DependencyProperty.Register(
        nameof(GroupName), typeof(string), typeof(FluentRadioMenuFlyoutItem),
        new PropertyMetadata(string.Empty, static (sender, args) =>
            ((FluentRadioMenuFlyoutItem)sender).OnGroupNameChanged(
                (string?)args.OldValue ?? string.Empty, (string?)args.NewValue ?? string.Empty)));

    /// <summary>Creates a radio flyout item and applies its named style when one is available.</summary>
    public FluentRadioMenuFlyoutItem()
    {
        ApplyDefaultStyle();
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    /// <summary>
    /// Gets or sets the group that is mutually exclusive with this item. The empty string is the default group.
    /// </summary>
    public string GroupName
    {
        get => (string?)GetValue(GroupNameProperty) ?? string.Empty;
        set => SetValue(GroupNameProperty, value ?? string.Empty);
    }

    /// <inheritdoc />
    protected override void OnItemInvoking()
    {
        // Do not call base.OnItemInvoking: it toggles, and a selected radio item must not become unchecked.
        // Returning still lets native InvokeItem raise Click, execute Command and close the popup chain.
        if (!IsChecked)
        {
            SetCurrentValue(IsCheckedProperty, true);
        }
    }

    private static void OnIsCheckedChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var item = (FluentRadioMenuFlyoutItem)sender;
        if ((bool)args.NewValue!)
        {
            item.UpdateCheckedItemInGroup();
        }
        else
        {
            item.RemoveCheckedItemFromGroup();
        }
    }

    private void OnGroupNameChanged(string previousGroupName, string currentGroupName)
    {
        if (!IsChecked || previousGroupName == currentGroupName)
        {
            return;
        }

        RemoveCheckedItemFromGroup(previousGroupName);
        UpdateCheckedItemInGroup();
    }

    private void OnLoaded(object? sender, RoutedEventArgs args)
    {
        ApplyDefaultStyle();
        if (IsChecked)
        {
            UpdateCheckedItemInGroup();
        }
    }

    private void OnUnloaded(object? sender, RoutedEventArgs args) => RemoveCheckedItemFromGroup();

    private void UpdateCheckedItemInGroup()
    {
        var groupName = GroupName;
        if (SelectionMap.TryGetValue(groupName, out var previousWeak) &&
            previousWeak.TryGetTarget(out var previous) &&
            !ReferenceEquals(previous, this))
        {
            previous.SetCurrentValue(IsCheckedProperty, false);
        }

        SelectionMap[groupName] = new WeakReference<FluentRadioMenuFlyoutItem>(this);
    }

    private void RemoveCheckedItemFromGroup() => RemoveCheckedItemFromGroup(GroupName);

    private void RemoveCheckedItemFromGroup(string groupName)
    {
        if (SelectionMap.TryGetValue(groupName, out var selectedWeak) &&
            (!selectedWeak.TryGetTarget(out var selected) || ReferenceEquals(selected, this)))
        {
            SelectionMap.Remove(groupName);
        }
    }

    private void ApplyDefaultStyle()
    {
        // Same constructor/Loaded fallback as the other own-type controls; never replace an app style.
        if ((Style is not null || _appliedDefaultStyle is not null) &&
            !ReferenceEquals(Style, _appliedDefaultStyle))
        {
            return;
        }

        if (_appliedDefaultStyle is null &&
            !ReferenceEquals(ReadLocalValue(StyleProperty), DependencyProperty.UnsetValue))
        {
            return;
        }

        if (TryFindResource(DefaultStyleResourceKey) is not Style style)
        {
            return;
        }

        _appliedDefaultStyle = style;
        SetCurrentValue(StyleProperty, style);
    }
}
