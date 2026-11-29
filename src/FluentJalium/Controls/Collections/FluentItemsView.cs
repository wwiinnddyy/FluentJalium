using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using Jalium.UI;
using Jalium.UI.Controls;
using Jalium.UI.Input;

namespace FluentJalium.Controls;

/// <summary>Defines the selection policies supported by <see cref="FluentItemsView"/>.</summary>
public enum ItemsViewSelectionMode
{
    /// <summary>Items cannot be selected.</summary>
    None,

    /// <summary>At most one item is selected by user interaction.</summary>
    Single,

    /// <summary>Each interaction toggles the target item.</summary>
    Multiple,

    /// <summary>Normal, Control and Shift interactions follow the WinUI extended-selection policy.</summary>
    Extended,
}

/// <summary>Carries the item represented by an invoked <see cref="FluentItemsView"/> container.</summary>
public sealed class FluentItemsViewItemInvokedEventArgs : EventArgs
{
    internal FluentItemsViewItemInvokedEventArgs(object? invokedItem, int itemIndex)
    {
        InvokedItem = invokedItem;
        ItemIndex = itemIndex;
    }

    /// <summary>Gets the invoked data item.</summary>
    public object? InvokedItem { get; }

    /// <summary>Gets the invoked item's index in the current source, or -1 when it is no longer present.</summary>
    public int ItemIndex { get; }
}

/// <summary>
/// A non-virtualizing, selectable items host built on Jalium's native <see cref="ItemsControl"/> pipeline.
/// </summary>
/// <remarks>
/// <para>
/// This is the Astra ItemsView foundation, not a port of WinUI's repeater. Every item is realized by the native
/// generator and arranged by an <see cref="ItemsPanelTemplate"/>. The default panel is a
/// <see cref="FluentLayoutPanel"/> configured by <see cref="Layout"/>; assigning another <see cref="ItemsPanel"/>
/// replaces that layout route. There is no IElementFactory, ItemsSourceView, viewport recycling or virtualization.
/// </para>
/// <para>
/// Selection is indexed by occurrence, so equal or duplicate data items remain independently selectable.
/// <see cref="SelectedIndex"/> and <see cref="SelectedItem"/> report the first selected entry in source order.
/// Assigning either property replaces the selection with one occurrence; <see cref="Select"/> adds in multi-select
/// modes and replaces in single-select mode.
/// </para>
/// </remarks>
public class FluentItemsView : ItemsControl
{
    private const string DefaultStyleResourceKey = "AstraFluentItemsViewStyle";

    private static readonly RoutedEvent SelectionChangedEvent = EventManager.RegisterRoutedEvent(
        nameof(SelectionChanged), RoutingStrategy.Bubble, typeof(SelectionChangedEventHandler), typeof(FluentItemsView));

    private static readonly DependencyPropertyKey CurrentItemIndexPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(CurrentItemIndex), typeof(int), typeof(FluentItemsView), new PropertyMetadata(-1));

    private readonly SortedDictionary<int, object?> _selected = [];
    private readonly HashSet<FluentItemContainer> _containers = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<FluentItemContainer, int> _containerIndexes = new(ReferenceEqualityComparer.Instance);

    private Style? _appliedDefaultStyle;
    private bool _updatingSelectionProperties;
    private bool _synchronizingContainers;
    private bool _processingInteraction;
    private int _anchorIndex = -1;

    /// <summary>Identifies the <see cref="Layout"/> dependency property.</summary>
    public static readonly DependencyProperty LayoutProperty = DependencyProperty.Register(
        nameof(Layout), typeof(FluentLayout), typeof(FluentItemsView), new PropertyMetadata(null, OnLayoutChanged));

    /// <summary>Identifies the <see cref="SelectionMode"/> dependency property.</summary>
    public static readonly DependencyProperty SelectionModeProperty = DependencyProperty.Register(
        nameof(SelectionMode), typeof(ItemsViewSelectionMode), typeof(FluentItemsView),
        new PropertyMetadata(ItemsViewSelectionMode.Single, OnSelectionModeChanged));

    /// <summary>Identifies the <see cref="SelectedItem"/> dependency property.</summary>
    public static readonly DependencyProperty SelectedItemProperty = DependencyProperty.Register(
        nameof(SelectedItem), typeof(object), typeof(FluentItemsView),
        new PropertyMetadata(null, OnSelectedItemChanged));

    /// <summary>Identifies the <see cref="SelectedIndex"/> dependency property.</summary>
    public static readonly DependencyProperty SelectedIndexProperty = DependencyProperty.Register(
        nameof(SelectedIndex), typeof(int), typeof(FluentItemsView),
        new PropertyMetadata(-1, OnSelectedIndexChanged));

    /// <summary>Identifies the <see cref="IsItemInvokedEnabled"/> dependency property.</summary>
    public static readonly DependencyProperty IsItemInvokedEnabledProperty = DependencyProperty.Register(
        nameof(IsItemInvokedEnabled), typeof(bool), typeof(FluentItemsView),
        new PropertyMetadata(false, OnIsItemInvokedEnabledChanged));

    /// <summary>Identifies the read-only <see cref="CurrentItemIndex"/> dependency property.</summary>
    public static readonly DependencyProperty CurrentItemIndexProperty = CurrentItemIndexPropertyKey.DependencyProperty;

    /// <summary>Creates an ItemsView with a vertical stack layout and single selection.</summary>
    public FluentItemsView()
    {
        Focusable = false;
        Layout = new FluentStackLayout();
        ItemsPanel = new ItemsPanelTemplate { PanelType = typeof(FluentLayoutPanel) };
        ApplyDefaultStyle();
        Loaded += (_, _) => ApplyDefaultStyle();
    }

    /// <summary>Raised after the indexed selection changes.</summary>
    public event SelectionChangedEventHandler? SelectionChanged
    {
        add
        {
            if (value is not null)
            {
                AddHandler(SelectionChangedEvent, value);
            }
        }
        remove
        {
            if (value is not null)
            {
                RemoveHandler(SelectionChangedEvent, value);
            }
        }
    }

    /// <summary>Raised for an enabled item invocation. This is the Astra name for the same notification as <see cref="ItemInvoked"/>.</summary>
    public event EventHandler<FluentItemsViewItemInvokedEventArgs>? ItemClick;

    /// <summary>Raised for an enabled item invocation, using the WinUI event name with Astra event arguments.</summary>
    public event EventHandler<FluentItemsViewItemInvokedEventArgs>? ItemInvoked;

    /// <summary>Gets or sets the non-virtualizing layout used by the default <see cref="FluentLayoutPanel"/>.</summary>
    public FluentLayout Layout
    {
        get => (FluentLayout)GetValue(LayoutProperty)!;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            SetValue(LayoutProperty, value);
        }
    }

    /// <summary>Gets or sets the selection policy.</summary>
    public ItemsViewSelectionMode SelectionMode
    {
        get => (ItemsViewSelectionMode)GetValue(SelectionModeProperty)!;
        set
        {
            if (!Enum.IsDefined(value))
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }
            SetValue(SelectionModeProperty, value);
        }
    }

    /// <summary>Gets or sets the first selected item in source order, or null when selection is empty.</summary>
    public object? SelectedItem
    {
        get => GetValue(SelectedItemProperty);
        set => SetValue(SelectedItemProperty, value);
    }

    /// <summary>Gets or sets the first selected index in source order, or -1 when selection is empty.</summary>
    public int SelectedIndex
    {
        get => (int)GetValue(SelectedIndexProperty)!;
        set => SetValue(SelectedIndexProperty, value);
    }

    /// <summary>Gets a snapshot of the selected data items in source order, including duplicate occurrences.</summary>
    public IReadOnlyList<object?> SelectedItems => _selected.Values.ToArray();

    /// <summary>Gets the index of the current item, independent of selection.</summary>
    public int CurrentItemIndex => (int)GetValue(CurrentItemIndexProperty)!;

    /// <summary>Gets or sets whether item invocation notifications are enabled.</summary>
    public bool IsItemInvokedEnabled
    {
        get => (bool)(GetValue(IsItemInvokedEnabledProperty) ?? false);
        set => SetValue(IsItemInvokedEnabledProperty, value);
    }

    /// <summary>Selects the item occurrence at <paramref name="index"/>.</summary>
    public void Select(int index)
    {
        ValidateIndex(index);
        if (SelectionMode == ItemsViewSelectionMode.None)
        {
            return;
        }

        var next = SelectionMode == ItemsViewSelectionMode.Single
            ? new SortedDictionary<int, object?> { [index] = ItemAt(index) }
            : new SortedDictionary<int, object?>(_selected);
        next[index] = ItemAt(index);
        CommitSelection(next, raiseEvent: true);
        _anchorIndex = index;
    }

    /// <summary>Deselects the item occurrence at <paramref name="index"/>.</summary>
    public void Deselect(int index)
    {
        ValidateIndex(index);
        if (SelectionMode == ItemsViewSelectionMode.None || !_selected.ContainsKey(index))
        {
            return;
        }

        var next = new SortedDictionary<int, object?>(_selected);
        next.Remove(index);
        CommitSelection(next, raiseEvent: true);
    }

    /// <summary>Returns whether the item occurrence at <paramref name="index"/> is selected.</summary>
    public bool IsSelected(int index) => index >= 0 && index < Items.Count && _selected.ContainsKey(index);

    /// <summary>Selects every item occurrence. Programmatic selection is available in every non-None mode.</summary>
    public void SelectAll()
    {
        if (SelectionMode == ItemsViewSelectionMode.None)
        {
            return;
        }

        var next = new SortedDictionary<int, object?>();
        for (var index = 0; index < Items.Count; index++)
        {
            next[index] = ItemAt(index);
        }
        CommitSelection(next, raiseEvent: true);
    }

    /// <summary>Clears selection and resets the range anchor.</summary>
    public void DeselectAll()
    {
        CommitSelection([], raiseEvent: true);
        _anchorIndex = -1;
    }

    /// <summary>Inverts selection across every item occurrence.</summary>
    public void InvertSelection()
    {
        if (SelectionMode == ItemsViewSelectionMode.None)
        {
            return;
        }

        var next = new SortedDictionary<int, object?>();
        for (var index = 0; index < Items.Count; index++)
        {
            if (!_selected.ContainsKey(index))
            {
                next[index] = ItemAt(index);
            }
        }
        CommitSelection(next, raiseEvent: true);
    }

    /// <summary>Gets the realized container for an item index, or null when no live container is mounted.</summary>
    public FluentItemContainer? ContainerFromIndex(int index)
    {
        var container = ItemContainerGenerator.ContainerFromIndex(index) as FluentItemContainer;
        return container is not null && ItemsHost?.Children.Contains(container) == true ? container : null;
    }

    /// <summary>Gets a realized container by item index, or null when no live container is mounted.</summary>
    public UIElement? GetElement(int index) => ContainerFromIndex(index);

    /// <summary>Tries to get the realized container for an item index.</summary>
    public bool TryGetElement(int index, out UIElement? element)
    {
        element = GetElement(index);
        return element is not null;
    }

    /// <summary>Gets the item index represented by a container or one of its descendants, or -1.</summary>
    public int GetElementIndex(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        var container = ContainerFromElement(element) as FluentItemContainer;
        return container is not null && _containerIndexes.TryGetValue(container, out var index) ? index : -1;
    }

    /// <inheritdoc/>
    protected override bool IsItemItsOwnContainerOverride(object item) => item is FluentItemContainer;

    /// <inheritdoc/>
    protected override DependencyObject GetContainerForItemOverride() => new FluentItemContainer();

    /// <inheritdoc/>
    protected override Panel CreateItemsPanel() =>
        ItemsPanel?.CreatePanel() is Panel configuredPanel ? configuredPanel : new FluentLayoutPanel { Layout = Layout };

    /// <inheritdoc/>
    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);
        if (element is not FluentItemContainer container)
        {
            return;
        }

        var index = ItemContainerGenerator.IndexFromContainer(container);
        if (index < 0)
        {
            index = Items.IndexOf(item);
        }

        AttachContainer(container, item, index);
    }

    /// <inheritdoc/>
    protected override void ClearContainerForItemOverride(DependencyObject element, object item)
    {
        if (element is FluentItemContainer container)
        {
            DetachContainer(container);
        }
        base.ClearContainerForItemOverride(element, item);
    }

    /// <inheritdoc/>
    protected override void RefreshItems()
    {
        // ItemContainerGenerator.RemoveAll does not raise clear for every realized or own container. Astra owns the
        // event subscriptions, so it releases all of them before the native pipeline discards its maps and pool.
        DetachAllContainers();
        base.RefreshItems();
    }

    /// <inheritdoc/>
    protected override void OnItemsChanged(NotifyCollectionChangedEventArgs args)
    {
        base.OnItemsChanged(args);
        ReconcileContainerIndexes(args);
        ReconcileSelection(args);
        RemapCurrentAndAnchor(args);
    }

    /// <inheritdoc/>
    protected override void OnItemsPanelChanged(ItemsPanelTemplate? oldItemsPanel, ItemsPanelTemplate? newItemsPanel)
    {
        base.OnItemsPanelChanged(oldItemsPanel, newItemsPanel);
        ApplyLayoutToPanel();
    }

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        ApplyLayoutToPanel();
        var desired = base.MeasureOverride(availableSize);
        SynchronizeTrackedContainers();
        return desired;
    }

    /// <inheritdoc/>
    protected override void OnKeyDown(KeyEventArgs args)
    {
        base.OnKeyDown(args);
        if (!args.Handled && IsEnabled && NavigateFromIndex(CurrentItemIndex, args))
        {
            args.Handled = true;
        }
    }

    internal void ActivateContainer(FluentItemContainer container, ModifierKeys modifiers, bool fromKeyboard, Key key)
    {
        if (!IsEnabled || !container.IsEnabled || !_containerIndexes.TryGetValue(container, out var index) || index < 0)
        {
            return;
        }

        _processingInteraction = true;
        try
        {
            SetCurrentItemIndex(index);
            if (!container.IsKeyboardFocused)
            {
                container.Focus();
            }
            ApplyInteractedAction(index, modifiers);
        }
        finally
        {
            _processingInteraction = false;
        }

        if (!IsItemInvokedEnabled || !container.CanUserInvoke)
        {
            return;
        }

        var canInvoke = fromKeyboard
            ? key == Key.Enter || (key == Key.Space && SelectionMode == ItemsViewSelectionMode.None)
            : SelectionMode == ItemsViewSelectionMode.None;
        if (canInvoke)
        {
            RaiseItemInvoked(index);
        }
    }

    private void AttachContainer(FluentItemContainer container, object? item, int index)
    {
        var firstAttachment = _containers.Add(container);
        _containerIndexes[container] = index;
        container.Configure(this, SelectionMode != ItemsViewSelectionMode.None, IsItemInvokedEnabled,
            SelectionMode is ItemsViewSelectionMode.Multiple or ItemsViewSelectionMode.Extended);

        if (!firstAttachment)
        {
            SynchronizeContainer(container);
            return;
        }

        container.IsSelectedChanged += OnContainerIsSelectedChanged;
        container.GotKeyboardFocus += OnContainerGotKeyboardFocus;
        container.KeyDown += OnContainerKeyDown;

        // WinUI imports an own container's preselected state. Generated containers are pushed from the model below.
        if (ReferenceEquals(item, container) && container.IsSelected && SelectionMode != ItemsViewSelectionMode.None &&
            index >= 0 && !_selected.ContainsKey(index))
        {
            if (SelectionMode == ItemsViewSelectionMode.Single)
            {
                CommitSelection(new SortedDictionary<int, object?> { [index] = item }, raiseEvent: true);
            }
            else
            {
                var next = new SortedDictionary<int, object?>(_selected) { [index] = item };
                CommitSelection(next, raiseEvent: true);
            }
            _anchorIndex = index;
        }

        SynchronizeContainer(container);
    }

    private void DetachContainer(FluentItemContainer container)
    {
        _containerIndexes.Remove(container);
        if (!_containers.Remove(container))
        {
            return;
        }

        // Revoke callbacks before selection or owner state changes, otherwise clear can feed a stale index back into
        // the selection model.
        container.IsSelectedChanged -= OnContainerIsSelectedChanged;
        container.GotKeyboardFocus -= OnContainerGotKeyboardFocus;
        container.KeyDown -= OnContainerKeyDown;
        container.ResetInteraction();

        _synchronizingContainers = true;
        try
        {
            container.SetCurrentValue(FluentItemContainer.IsSelectedProperty, false);
        }
        finally
        {
            _synchronizingContainers = false;
        }
    }

    private void DetachAllContainers()
    {
        foreach (var container in _containers.ToArray())
        {
            DetachContainer(container);
        }
        _containerIndexes.Clear();
    }

    private void SynchronizeTrackedContainers()
    {
        var children = ItemsHost?.Children.OfType<FluentItemContainer>().ToArray() ?? [];
        var mounted = new HashSet<FluentItemContainer>(children, ReferenceEqualityComparer.Instance);
        foreach (var container in _containers.Where(container => !mounted.Contains(container)).ToArray())
        {
            DetachContainer(container);
        }

        foreach (var container in children)
        {
            var index = ItemContainerGenerator.IndexFromContainer(container);
            if (index >= 0)
            {
                _containerIndexes[container] = index;
            }

            if (!_containers.Contains(container))
            {
                var item = ItemContainerGenerator.ItemFromContainer(container);
                if (item != DependencyProperty.UnsetValue && _containerIndexes.TryGetValue(container, out var mapped))
                {
                    AttachContainer(container, item, mapped);
                }
                continue;
            }

            container.Configure(this, SelectionMode != ItemsViewSelectionMode.None, IsItemInvokedEnabled,
                SelectionMode is ItemsViewSelectionMode.Multiple or ItemsViewSelectionMode.Extended);
            SynchronizeContainer(container);
        }
    }

    private void SynchronizeContainer(FluentItemContainer container)
    {
        var selected = _containerIndexes.TryGetValue(container, out var index) && _selected.ContainsKey(index);
        _synchronizingContainers = true;
        try
        {
            container.SetCurrentValue(FluentItemContainer.IsSelectedProperty, selected);
        }
        finally
        {
            _synchronizingContainers = false;
        }
    }

    private void SynchronizeContainerSelection()
    {
        foreach (var container in _containers.ToArray())
        {
            SynchronizeContainer(container);
        }
    }

    private void OnContainerIsSelectedChanged(object? sender, EventArgs args)
    {
        if (_synchronizingContainers || sender is not FluentItemContainer container ||
            !_containerIndexes.TryGetValue(container, out var index) || index < 0 || index >= Items.Count)
        {
            return;
        }

        if (SelectionMode == ItemsViewSelectionMode.None)
        {
            SynchronizeContainer(container);
            return;
        }

        if (container.IsSelected)
        {
            SelectFromContainer(index);
        }
        else
        {
            DeselectFromContainer(index);
        }
    }

    private void SelectFromContainer(int index)
    {
        var next = SelectionMode == ItemsViewSelectionMode.Single
            ? new SortedDictionary<int, object?> { [index] = ItemAt(index) }
            : new SortedDictionary<int, object?>(_selected);
        next[index] = ItemAt(index);
        CommitSelection(next, raiseEvent: true);
        _anchorIndex = index;
    }

    private void DeselectFromContainer(int index)
    {
        if (!_selected.ContainsKey(index))
        {
            return;
        }

        var next = new SortedDictionary<int, object?>(_selected);
        next.Remove(index);
        CommitSelection(next, raiseEvent: true);
        // Preserve the anchor on container-driven deselection, matching SelectionModel's deselection helper.
    }

    private void OnContainerGotKeyboardFocus(object? sender, KeyboardFocusChangedEventArgs args)
    {
        if (sender is not FluentItemContainer focused || args.NewFocus is not DependencyObject focusedElement ||
            !ReferenceEquals(FindContainer(focusedElement), focused) ||
            !_containerIndexes.TryGetValue(focused, out var index))
        {
            return;
        }

        SetCurrentItemIndex(index);
        if (_processingInteraction)
        {
            return;
        }

        var previous = FindContainer(args.OldFocus as DependencyObject);
        if (previous is null || ReferenceEquals(previous, focused))
        {
            return;
        }

        ApplyFocusedAction(index, Keyboard.PrimaryDevice.Modifiers);
    }

    private void OnContainerKeyDown(object? sender, KeyEventArgs args)
    {
        if (args.Handled || sender is not FluentItemContainer container || !IsEnabled || !container.IsEnabled)
        {
            return;
        }

        if (args.Key is Key.Enter or Key.Space)
        {
            args.Handled = true;
            ActivateContainer(container, args.KeyboardModifiers, fromKeyboard: true, args.Key);
            return;
        }

        if (_containerIndexes.TryGetValue(container, out var index) && NavigateFromIndex(index, args))
        {
            args.Handled = true;
        }
    }

    private void ApplyInteractedAction(int index, ModifierKeys modifiers)
    {
        var ctrl = modifiers.HasFlag(ModifierKeys.Control);
        var shift = modifiers.HasFlag(ModifierKeys.Shift);
        switch (SelectionMode)
        {
            case ItemsViewSelectionMode.None:
                return;
            case ItemsViewSelectionMode.Single:
                if (ctrl)
                {
                    if (_selected.ContainsKey(index))
                    {
                        DeselectFromContainer(index);
                    }
                    else
                    {
                        SelectFromContainer(index);
                    }
                }
                else
                {
                    SelectFromContainer(index);
                }
                return;
            case ItemsViewSelectionMode.Multiple:
                if (shift && _anchorIndex >= 0 && _anchorIndex < Items.Count)
                {
                    var anchorSelected = _selected.ContainsKey(_anchorIndex);
                    var targetSelected = _selected.ContainsKey(index);
                    if (anchorSelected != targetSelected)
                    {
                        SetRange(_anchorIndex, index, anchorSelected);
                    }
                    return;
                }
                Toggle(index);
                _anchorIndex = index;
                return;
            case ItemsViewSelectionMode.Extended:
                if (shift)
                {
                    if (_anchorIndex >= 0 && _anchorIndex < Items.Count)
                    {
                        SetRange(_anchorIndex, index, select: true, replace: !ctrl);
                    }
                    else
                    {
                        SelectFromContainer(index);
                    }
                    return;
                }
                if (ctrl)
                {
                    Toggle(index);
                }
                else if (!_selected.ContainsKey(index))
                {
                    SelectFromContainer(index);
                    return;
                }
                _anchorIndex = index;
                return;
        }
    }

    private void ApplyFocusedAction(int index, ModifierKeys modifiers)
    {
        var ctrl = modifiers.HasFlag(ModifierKeys.Control);
        var shift = modifiers.HasFlag(ModifierKeys.Shift);
        switch (SelectionMode)
        {
            case ItemsViewSelectionMode.None:
                return;
            case ItemsViewSelectionMode.Single:
                if (!ctrl)
                {
                    SelectFromContainer(index);
                }
                return;
            case ItemsViewSelectionMode.Multiple:
                if (shift && _anchorIndex >= 0 && _anchorIndex < Items.Count)
                {
                    SetRange(_anchorIndex, index, _selected.ContainsKey(_anchorIndex));
                }
                return;
            case ItemsViewSelectionMode.Extended:
                if (shift && _anchorIndex >= 0 && _anchorIndex < Items.Count)
                {
                    SetRange(_anchorIndex, index, select: true, replace: !ctrl);
                }
                else if (!ctrl)
                {
                    SelectFromContainer(index);
                }
                return;
        }
    }

    private void Toggle(int index)
    {
        if (_selected.ContainsKey(index))
        {
            DeselectFromContainer(index);
        }
        else
        {
            SelectFromContainer(index);
        }
    }

    private void SetRange(int anchor, int target, bool select, bool replace = false)
    {
        var next = replace ? new SortedDictionary<int, object?>() : new SortedDictionary<int, object?>(_selected);
        var start = Math.Min(anchor, target);
        var end = Math.Max(anchor, target);
        for (var index = start; index <= end; index++)
        {
            if (select)
            {
                next[index] = ItemAt(index);
            }
            else
            {
                next.Remove(index);
            }
        }
        CommitSelection(next, raiseEvent: true);
    }

    private bool NavigateFromIndex(int index, KeyEventArgs args)
    {
        if (Items.Count == 0 || args.Handled)
        {
            return false;
        }

        var current = index >= 0 && index < Items.Count ? index : 0;
        int target;
        switch (args.Key)
        {
            case Key.Home:
                target = 0;
                break;
            case Key.End:
                target = Items.Count - 1;
                break;
            case Key.PageUp:
                target = Math.Max(0, current - PageStep());
                break;
            case Key.PageDown:
                target = Math.Min(Items.Count - 1, current + PageStep());
                break;
            case Key.Up:
            case Key.Down:
            case Key.Left:
            case Key.Right:
                target = DirectionalTarget(current, args.Key);
                break;
            default:
                return false;
        }

        if (target < 0 || target >= Items.Count)
        {
            return false;
        }

        var container = ContainerFromIndex(target);
        if (container is null)
        {
            return false;
        }

        SetCurrentItemIndex(target);
        container.Focus();
        container.BringIntoView();
        return true;
    }

    private int DirectionalTarget(int current, Key key)
    {
        if (Layout is FluentStackLayout stack)
        {
            var forward = stack.Orientation == Orientation.Vertical ? key == Key.Down : key == Key.Right;
            var backward = stack.Orientation == Orientation.Vertical ? key == Key.Up : key == Key.Left;
            if (forward)
            {
                return current + 1 < Items.Count ? current + 1 : -1;
            }
            if (backward)
            {
                return current > 0 ? current - 1 : -1;
            }
        }

        var source = ContainerFromIndex(current);
        if (source is null)
        {
            return -1;
        }

        var origin = CenterOf(source);
        var vector = key switch
        {
            Key.Left => new Vector(-1, 0),
            Key.Right => new Vector(1, 0),
            Key.Up => new Vector(0, -1),
            Key.Down => new Vector(0, 1),
            _ => default,
        };

        var best = -1;
        var bestScore = double.PositiveInfinity;
        for (var index = 0; index < Items.Count; index++)
        {
            if (index == current || ContainerFromIndex(index) is not { } candidate)
            {
                continue;
            }

            var delta = CenterOf(candidate) - origin;
            var primary = delta.X * vector.X + delta.Y * vector.Y;
            if (primary <= 0.5)
            {
                continue;
            }

            var cross = Math.Abs(delta.X * vector.Y - delta.Y * vector.X);
            var score = primary + cross * 2;
            if (score < bestScore)
            {
                best = index;
                bestScore = score;
            }
        }
        return best;
    }

    private Point CenterOf(FrameworkElement element)
    {
        var width = element.ActualWidth > 0 ? element.ActualWidth : element.DesiredSize.Width;
        var height = element.ActualHeight > 0 ? element.ActualHeight : element.DesiredSize.Height;
        return element.TranslatePoint(new Point(width / 2, height / 2), this);
    }

    private int PageStep()
    {
        var source = ContainerFromIndex(CurrentItemIndex) ?? ContainerFromIndex(0);
        if (source is null)
        {
            return 1;
        }

        var extent = Layout is FluentStackLayout { Orientation: Orientation.Horizontal } ? ActualWidth : ActualHeight;
        var itemExtent = Layout is FluentStackLayout { Orientation: Orientation.Horizontal }
            ? source.ActualWidth > 0 ? source.ActualWidth : source.DesiredSize.Width
            : source.ActualHeight > 0 ? source.ActualHeight : source.DesiredSize.Height;
        return itemExtent > 0 ? Math.Max(1, (int)(extent / itemExtent)) : 1;
    }

    private FluentItemContainer? FindContainer(DependencyObject? element)
    {
        if (element is null)
        {
            return null;
        }
        return ContainerFromElement(element) as FluentItemContainer;
    }

    private void ReconcileContainerIndexes(NotifyCollectionChangedEventArgs args)
    {
        switch (args.Action)
        {
            case NotifyCollectionChangedAction.Add:
                ShiftContainerIndexes(args.NewStartingIndex, args.NewItems?.Count ?? 0);
                break;
            case NotifyCollectionChangedAction.Remove:
            case NotifyCollectionChangedAction.Replace:
                foreach (var pair in _containerIndexes.Where(pair =>
                             pair.Value >= args.OldStartingIndex &&
                             pair.Value < args.OldStartingIndex + (args.OldItems?.Count ?? 0)).ToArray())
                {
                    // Native removal clears generated containers but skips own containers. Detaching both kinds here
                    // makes the lifecycle deterministic; a later native clear simply clears content without handlers.
                    DetachContainer(pair.Key);
                }
                ShiftContainerIndexes(args.OldStartingIndex + (args.OldItems?.Count ?? 0),
                    (args.NewItems?.Count ?? 0) - (args.OldItems?.Count ?? 0));
                break;
            case NotifyCollectionChangedAction.Move:
                RemapContainerIndexes(args.OldStartingIndex, args.NewStartingIndex);
                break;
            case NotifyCollectionChangedAction.Reset:
                DetachAllContainers();
                break;
        }
    }

    private void ShiftContainerIndexes(int start, int delta)
    {
        if (delta == 0)
        {
            return;
        }

        foreach (var container in _containerIndexes.Keys.ToArray())
        {
            if (_containerIndexes[container] >= start)
            {
                _containerIndexes[container] += delta;
            }
        }
    }

    private void RemapContainerIndexes(int oldIndex, int newIndex)
    {
        if (oldIndex == newIndex)
        {
            return;
        }

        foreach (var container in _containerIndexes.Keys.ToArray())
        {
            _containerIndexes[container] = RemapIndex(_containerIndexes[container], oldIndex, newIndex);
        }
    }

    private void ReconcileSelection(NotifyCollectionChangedEventArgs args)
    {
        var next = new SortedDictionary<int, object?>();
        foreach (var pair in _selected)
        {
            var index = RemapIndex(pair.Key, args);
            if (index >= 0 && index < Items.Count)
            {
                next[index] = pair.Value;
            }
        }

        var membershipChanged = !SameSelectionMembership(_selected, next, args);
        CommitSelection(next, raiseEvent: membershipChanged);
    }

    private static bool SameSelectionMembership(
        SortedDictionary<int, object?> oldSelection,
        SortedDictionary<int, object?> newSelection,
        NotifyCollectionChangedEventArgs args)
    {
        if (oldSelection.Count != newSelection.Count)
        {
            return false;
        }

        foreach (var pair in oldSelection)
        {
            var mapped = RemapIndex(pair.Key, args);
            if (mapped < 0 || !newSelection.TryGetValue(mapped, out var item) || !ReferenceEquals(pair.Value, item))
            {
                return false;
            }
        }
        return true;
    }

    private static int RemapIndex(int index, NotifyCollectionChangedEventArgs args) => args.Action switch
    {
        NotifyCollectionChangedAction.Add => index >= args.NewStartingIndex
            ? index + (args.NewItems?.Count ?? 0)
            : index,
        NotifyCollectionChangedAction.Remove or NotifyCollectionChangedAction.Replace =>
            index >= args.OldStartingIndex + (args.OldItems?.Count ?? 0)
                ? index - (args.OldItems?.Count ?? 0) + (args.NewItems?.Count ?? 0)
                : index >= args.OldStartingIndex ? -1 : index,
        NotifyCollectionChangedAction.Move => RemapIndex(index, args.OldStartingIndex, args.NewStartingIndex),
        _ => -1,
    };

    private static int RemapIndex(int index, int oldIndex, int newIndex)
    {
        if (index == oldIndex)
        {
            return newIndex;
        }
        if (oldIndex < newIndex && index > oldIndex && index <= newIndex)
        {
            return index - 1;
        }
        if (newIndex < oldIndex && index >= newIndex && index < oldIndex)
        {
            return index + 1;
        }
        return index;
    }

    private void RemapCurrentAndAnchor(NotifyCollectionChangedEventArgs args)
    {
        var current = RemapIndex(CurrentItemIndex, args);
        SetCurrentItemIndex(current >= 0 && current < Items.Count ? current : -1);
        _anchorIndex = RemapIndex(_anchorIndex, args);
        if (_anchorIndex >= Items.Count)
        {
            _anchorIndex = -1;
        }
    }

    private void CommitSelection(SortedDictionary<int, object?> next, bool raiseEvent)
    {
        if (SelectionsEqual(_selected, next))
        {
            UpdateSelectionProperties();
            SynchronizeContainerSelection();
            return;
        }

        var previous = new SortedDictionary<int, object?>(_selected);
        _selected.Clear();
        foreach (var pair in next)
        {
            _selected[pair.Key] = pair.Value;
        }

        UpdateSelectionProperties();
        SynchronizeContainerSelection();
        if (!raiseEvent)
        {
            return;
        }

        var removed = previous.Where(pair => !next.TryGetValue(pair.Key, out var item) || !ReferenceEquals(pair.Value, item))
            .Select(pair => pair.Value).ToArray();
        var added = next.Where(pair => !previous.TryGetValue(pair.Key, out var item) || !ReferenceEquals(pair.Value, item))
            .Select(pair => pair.Value).ToArray();
        RaiseEvent(new SelectionChangedEventArgs(SelectionChangedEvent, (IList)removed, (IList)added)
        {
            Source = this,
        });
    }

    private static bool SelectionsEqual(
        SortedDictionary<int, object?> left,
        SortedDictionary<int, object?> right)
    {
        if (left.Count != right.Count)
        {
            return false;
        }
        foreach (var pair in left)
        {
            if (!right.TryGetValue(pair.Key, out var item) || !ReferenceEquals(pair.Value, item))
            {
                return false;
            }
        }
        return true;
    }

    private void UpdateSelectionProperties()
    {
        _updatingSelectionProperties = true;
        try
        {
            var first = _selected.FirstOrDefault();
            SetCurrentValue(SelectedIndexProperty, _selected.Count == 0 ? -1 : first.Key);
            SetCurrentValue(SelectedItemProperty, _selected.Count == 0 ? null : first.Value);
        }
        finally
        {
            _updatingSelectionProperties = false;
        }
    }

    private void SetCurrentItemIndex(int index)
    {
        if (CurrentItemIndex != index)
        {
            SetValue(CurrentItemIndexPropertyKey, index);
        }
    }

    private object? ItemAt(int index) => index >= 0 && index < Items.Count ? Items[index] : null;

    private void ValidateIndex(int index)
    {
        if (index < 0 || index >= Items.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(index));
        }
    }

    private int FindItemIndex(object? item)
    {
        for (var index = 0; index < Items.Count; index++)
        {
            if (ReferenceEquals(Items[index], item))
            {
                return index;
            }
        }
        return Items.IndexOf(item!);
    }

    private void SelectSingleFromProperty(int index)
    {
        if (SelectionMode == ItemsViewSelectionMode.None || index < 0 || index >= Items.Count)
        {
            DeselectAll();
            return;
        }

        CommitSelection(new SortedDictionary<int, object?> { [index] = ItemAt(index) }, raiseEvent: true);
        _anchorIndex = index;
    }

    private void RaiseItemInvoked(int index)
    {
        var args = new FluentItemsViewItemInvokedEventArgs(ItemAt(index), index);
        ItemClick?.Invoke(this, args);
        ItemInvoked?.Invoke(this, args);
    }

    private void ApplyLayoutToPanel()
    {
        if (ItemsHost is FluentLayoutPanel panel && !ReferenceEquals(panel.Layout, Layout))
        {
            panel.Layout = Layout;
        }
    }

    private static void OnLayoutChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var view = (FluentItemsView)sender;
        view.ApplyLayoutToPanel();
        view.InvalidateMeasure();
    }

    private static void OnSelectionModeChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var view = (FluentItemsView)sender;
        var mode = (ItemsViewSelectionMode)(args.NewValue ?? ItemsViewSelectionMode.None);
        if (mode == ItemsViewSelectionMode.None)
        {
            view.CommitSelection([], raiseEvent: true);
            view._anchorIndex = -1;
        }
        else if (mode == ItemsViewSelectionMode.Single && view._selected.Count > 1)
        {
            var first = view._selected.First().Key;
            view.CommitSelection(new SortedDictionary<int, object?> { [first] = view._selected[first] }, raiseEvent: true);
            view._anchorIndex = first;
        }

        foreach (var container in view._containers)
        {
            container.Configure(view, mode != ItemsViewSelectionMode.None, view.IsItemInvokedEnabled,
                mode is ItemsViewSelectionMode.Multiple or ItemsViewSelectionMode.Extended);
        }
    }

    private static void OnSelectedItemChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var view = (FluentItemsView)sender;
        if (view._updatingSelectionProperties)
        {
            return;
        }

        var index = args.NewValue is null ? -1 : view.FindItemIndex(args.NewValue);
        view.SelectSingleFromProperty(index);
    }

    private static void OnSelectedIndexChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var view = (FluentItemsView)sender;
        if (view._updatingSelectionProperties)
        {
            return;
        }
        view.SelectSingleFromProperty((int)(args.NewValue ?? -1));
    }

    private static void OnIsItemInvokedEnabledChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var view = (FluentItemsView)sender;
        foreach (var container in view._containers)
        {
            container.Configure(view, view.SelectionMode != ItemsViewSelectionMode.None,
                (bool)(args.NewValue ?? false),
                view.SelectionMode is ItemsViewSelectionMode.Multiple or ItemsViewSelectionMode.Extended);
        }
    }

    private void ApplyDefaultStyle()
    {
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
