using Jalium.UI;
using Jalium.UI.Controls;
using Jalium.UI.Input;
using Jalium.UI.Markup;

namespace FluentJalium.Controls;

/// <summary>
/// A selectable, invokable container for an item in a <see cref="FluentItemsView"/>.
/// </summary>
/// <remarks>
/// WinUI exposes the visual as <c>Child</c>. Jalium's content pipeline owns <see cref="ContentControl.Content"/>
/// and <see cref="ContentControl.ContentTemplate"/>, so <see cref="Child"/> is a UI-element compatibility alias over
/// <see cref="Content"/> rather than a second content store. The container does not capture pointers: touch and pen
/// contacts remain available to the surrounding scroll viewer.
/// </remarks>
[ContentProperty(nameof(Child))]
public class FluentItemContainer : ContentControl
{
    private const string DefaultStyleResourceKey = "AstraFluentItemContainerStyle";

    /// <summary>Identifies the <see cref="IsSelected"/> dependency property.</summary>
    public static readonly DependencyProperty IsSelectedProperty = DependencyProperty.Register(
        nameof(IsSelected), typeof(bool), typeof(FluentItemContainer),
        new PropertyMetadata(false, OnIsSelectedChanged));

    /// <summary>Identifies the <see cref="IsMultiSelect"/> dependency property.</summary>
    public static readonly DependencyProperty IsMultiSelectProperty = DependencyProperty.Register(
        nameof(IsMultiSelect), typeof(bool), typeof(FluentItemContainer),
        new PropertyMetadata(false));

    /// <summary>Identifies the <see cref="IsPointerPressed"/> dependency property.</summary>
    public static readonly DependencyProperty IsPointerPressedProperty = DependencyProperty.Register(
        nameof(IsPointerPressed), typeof(bool), typeof(FluentItemContainer),
        new PropertyMetadata(false));

    private Style? _appliedDefaultStyle;
    private uint? _pressedPointerId;
    private PointerDeviceType _pressedDevice;

    /// <summary>Creates a container that displays template-authored content.</summary>
    public FluentItemContainer()
    {
        UseTemplateContentManagement();
        Focusable = true;

        PointerDown += OnPointerDown;
        PointerUp += OnPointerUp;
        PointerCancel += OnPointerCancel;
        MouseLeave += OnMouseLeave;
        TouchLeave += OnTouchLeave;
        StylusLeave += OnStylusLeave;

        ApplyDefaultStyle();
        Loaded += (_, _) => ApplyDefaultStyle();
    }

    /// <summary>Raised when the container's selection value changes.</summary>
    internal event EventHandler? IsSelectedChanged;

    /// <summary>Gets or sets the UI element displayed by the container.</summary>
    public UIElement? Child
    {
        get => Content as UIElement;
        set => Content = value;
    }

    /// <summary>Gets or sets whether this container is selected.</summary>
    public bool IsSelected
    {
        get => (bool)(GetValue(IsSelectedProperty) ?? false);
        set => SetValue(IsSelectedProperty, value);
    }

    /// <summary>
    /// Gets or sets whether the owning view is in a multi-selection mode. This is a visual contract used by the
    /// Astra template; selection behavior remains owned by <see cref="FluentItemsView"/>.
    /// </summary>
    public bool IsMultiSelect
    {
        get => (bool)(GetValue(IsMultiSelectProperty) ?? false);
        set => SetValue(IsMultiSelectProperty, value);
    }

    /// <summary>Gets whether a primary pointer contact is currently pressed on the container.</summary>
    public bool IsPointerPressed
    {
        get => (bool)(GetValue(IsPointerPressedProperty) ?? false);
        private set => SetValue(IsPointerPressedProperty, value);
    }

    internal FluentItemsView? Owner { get; private set; }

    internal bool CanUserSelect { get; private set; }

    internal bool CanUserInvoke { get; private set; }

    internal void Configure(FluentItemsView owner, bool canSelect, bool canInvoke, bool multiSelect)
    {
        Owner = owner;
        CanUserSelect = canSelect;
        CanUserInvoke = canInvoke;
        SetCurrentValue(IsMultiSelectProperty, multiSelect);
    }

    internal void ResetInteraction()
    {
        Owner = null;
        CanUserSelect = false;
        CanUserInvoke = false;
        SetCurrentValue(IsMultiSelectProperty, false);
        ResetPointerState();
    }

    private void OnPointerDown(object? sender, RoutedEventArgs args)
    {
        if (args is not PointerEventArgs pointer || !IsEnabled || args.Handled)
        {
            return;
        }

        var point = pointer.Pointer;
        if (point.PointerDeviceType == PointerDeviceType.Mouse &&
            (!point.Properties.IsLeftButtonPressed ||
             point.Properties.PointerUpdateKind != PointerUpdateKind.LeftButtonPressed))
        {
            return;
        }

        if (point.PointerDeviceType != PointerDeviceType.Mouse && !point.IsInContact)
        {
            return;
        }

        // A release outside the bounds is not delivered without capture. Clearing a stale contact here prevents a
        // later contact from inheriting its pressed state; no pointer is captured and panning is never blocked.
        ResetPointerState();
        _pressedPointerId = point.PointerId;
        _pressedDevice = point.PointerDeviceType;
        IsPointerPressed = true;
    }

    private void OnPointerUp(object? sender, RoutedEventArgs args)
    {
        if (args is not PointerEventArgs pointer || !_pressedPointerId.HasValue ||
            pointer.Pointer.PointerId != _pressedPointerId.Value)
        {
            return;
        }

        var point = pointer.Pointer;
        var released = point.PointerDeviceType == PointerDeviceType.Mouse
            ? point.Properties.PointerUpdateKind == PointerUpdateKind.LeftButtonReleased
            : !point.IsInContact || point.Properties.PointerUpdateKind == PointerUpdateKind.LeftButtonReleased;

        ResetPointerState();
        if (!released || !IsEnabled || args.Handled)
        {
            return;
        }

        Owner?.ActivateContainer(this, pointer.KeyModifiers, fromKeyboard: false, Key.None);
    }

    private void OnPointerCancel(object? sender, RoutedEventArgs args)
    {
        if (args is PointerEventArgs pointer && _pressedPointerId.HasValue &&
            pointer.Pointer.PointerId != _pressedPointerId.Value)
        {
            return;
        }
        ResetPointerState();
    }

    private void OnMouseLeave(object? sender, MouseEventArgs args)
    {
        if (_pressedDevice == PointerDeviceType.Mouse)
        {
            ResetPointerState();
        }
    }

    private void OnTouchLeave(object? sender, TouchEventArgs args)
    {
        if (_pressedDevice == PointerDeviceType.Touch)
        {
            ResetPointerState();
        }
    }

    private void OnStylusLeave(object? sender, StylusEventArgs args)
    {
        if (_pressedDevice == PointerDeviceType.Pen)
        {
            ResetPointerState();
        }
    }

    private void ResetPointerState()
    {
        _pressedPointerId = null;
        IsPointerPressed = false;
    }

    private static void OnIsSelectedChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        if (sender is FluentItemContainer container)
        {
            container.IsSelectedChanged?.Invoke(container, EventArgs.Empty);
        }
    }

    /// <inheritdoc/>
    protected override void OnIsEnabledChanged(bool oldValue, bool newValue)
    {
        base.OnIsEnabledChanged(oldValue, newValue);
        if (!newValue)
        {
            ResetPointerState();
        }
    }

    private void ApplyDefaultStyle()
    {
        // Match the other Astra controls: use the named style only while the application has not supplied a style,
        // including an explicit local null.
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

        if (TryFindResource(DefaultStyleResourceKey) is Style style)
        {
            _appliedDefaultStyle = style;
            SetCurrentValue(StyleProperty, style);
        }
    }
}
