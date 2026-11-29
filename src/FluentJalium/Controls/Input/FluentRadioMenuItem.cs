using Jalium.UI;
using Jalium.UI.Controls;

namespace FluentJalium.Controls;

/// <summary>
/// A native <see cref="MenuItem"/> that is always checkable and mutually exclusive with other radio menu
/// items carrying the same <see cref="GroupName"/>.
/// </summary>
/// <remarks>
/// <para>
/// This is the WPF-style menu leaf, not <see cref="FluentRadioMenuFlyoutItem"/>. It keeps MenuItem's native
/// Click, command, submenu, keyboard and close behavior. Group selection is evaluated only in
/// <see cref="OnClick"/>, immediately before the base implementation runs; assigning <see cref="IsChecked"/>
/// in code does not select a group.
/// </para>
/// <para>
/// The adaptation reference is ModernWpf <c>RadioMenuItem.cs:15-37,93-164</c>: IsCheckable metadata is coerced
/// to true and a process-wide map stores only weak item references. Jalium's MenuItem toggles IsChecked before
/// raising Click, unlike a radio control, so a click on the selected item restores its checked state inside the
/// native toggle callback and suppresses that transient Unchecked/Checked pair. Click and Command therefore
/// still observe the selected state.
/// </para>
/// <para>
/// The map is UI-thread affine, like the controls it references. The default style is colour-only because the
/// native MenuItem paints itself and never instantiates a Template (docs/astra/audits/menu-flyout.md).
/// </para>
/// </remarks>
public class FluentRadioMenuItem : MenuItem
{
    private const string DefaultStyleResourceKey = "DefaultFluentRadioMenuItemStyle";

    private static readonly Dictionary<string, WeakReference<FluentRadioMenuItem>> SelectionMap = new(StringComparer.Ordinal);

    private Style? _appliedDefaultStyle;
    private bool _clicking;
    private bool _suppressRestoredCheck;

    static FluentRadioMenuItem()
    {
        IsCheckableProperty.OverrideMetadata(
            typeof(FluentRadioMenuItem),
            new FrameworkPropertyMetadata(true, null, static (_, _) => true));
    }

    /// <summary>Identifies the <see cref="GroupName"/> dependency property.</summary>
    public static readonly DependencyProperty GroupNameProperty = DependencyProperty.Register(
        nameof(GroupName), typeof(string), typeof(FluentRadioMenuItem),
        new PropertyMetadata(string.Empty));

    /// <summary>Creates a radio menu item and applies its named style when one is available.</summary>
    public FluentRadioMenuItem()
    {
        ApplyDefaultStyle();
        Loaded += (_, _) => ApplyDefaultStyle();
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
    protected override void OnClick()
    {
        _clicking = true;
        try
        {
            UpdateCheckedItemInGroup();
            base.OnClick();
        }
        finally
        {
            _clicking = false;
        }
    }

    /// <inheritdoc />
    protected override void OnUnchecked(RoutedEventArgs args)
    {
        if (_clicking)
        {
            // MenuItem.OnClick has just written false for a selected radio item. Put the state back before its
            // Click and Command run, and do not report the intermediate pair as a real selection change.
            _suppressRestoredCheck = true;
            try
            {
                SetCurrentValue(IsCheckedProperty, true);
            }
            finally
            {
                _suppressRestoredCheck = false;
            }

            args.Handled = true;
            return;
        }

        base.OnUnchecked(args);
        RemoveCheckedItemFromGroup(GroupName);
    }

    /// <inheritdoc />
    protected override void OnChecked(RoutedEventArgs args)
    {
        if (_suppressRestoredCheck)
        {
            args.Handled = true;
            return;
        }

        base.OnChecked(args);
    }

    private void UpdateCheckedItemInGroup()
    {
        var groupName = GroupName;
        if (SelectionMap.TryGetValue(groupName, out var previousWeak) &&
            previousWeak.TryGetTarget(out var previous) &&
            !ReferenceEquals(previous, this))
        {
            previous.SetCurrentValue(IsCheckedProperty, false);
        }

        SelectionMap[groupName] = new WeakReference<FluentRadioMenuItem>(this);
    }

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
        // Match the other own-type controls: the keyed fallback works before implicit-style resolution, while
        // an application style - including an explicit null - is never replaced.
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
