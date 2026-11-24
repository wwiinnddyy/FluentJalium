using System.Collections.ObjectModel;
using System.Collections.Specialized;
using Jalium.UI;
using Jalium.UI.Automation.Peers;
using Jalium.UI.Controls;
using Jalium.UI.Input;
using Jalium.UI.Markup;

namespace FluentJalium.Controls.Navigation;

[ContentProperty(nameof(Items))]
public class FluentSelectorBar : Control
{
    public static readonly DependencyProperty SelectedItemProperty = DependencyProperty.Register(
        nameof(SelectedItem), typeof(FluentSelectorBarItem), typeof(FluentSelectorBar),
        new PropertyMetadata(null, OnSelectedItemChanged, CoerceSelectedItem));

    private Style? _appliedDefaultStyle;
    private FluentSelectorBarItemsControl? _itemsView;
    private readonly HashSet<FluentSelectorBarItem> _ownedItems = [];
    private readonly HashSet<FluentSelectorBarItem> _detachingItems = [];
    private bool _updatingSelection;

    static FluentSelectorBar()
    {
        KeyboardNavigation.TabNavigationProperty.OverrideMetadata(
            typeof(FluentSelectorBar), new FrameworkPropertyMetadata(KeyboardNavigationMode.Once));
        FocusableProperty.OverrideMetadata(typeof(FluentSelectorBar), new FrameworkPropertyMetadata(false));
        IsTabStopProperty.OverrideMetadata(typeof(FluentSelectorBar), new FrameworkPropertyMetadata(false));
    }

    public FluentSelectorBar()
    {
        Items = new SelectorBarItemCollection(this);
        Items.CollectionChanged += OnItemsCollectionChanged;
        ApplyDefaultStyle();
        Loaded += (_, _) => ApplyDefaultStyle();
    }

    public ObservableCollection<FluentSelectorBarItem> Items { get; }

    private sealed class SelectorBarItemCollection(FluentSelectorBar owner) : ObservableCollection<FluentSelectorBarItem>
    {
        protected override void InsertItem(int index, FluentSelectorBarItem item)
        {
            ArgumentNullException.ThrowIfNull(item);
            item.EnsureCanJoin(owner);
            base.InsertItem(index, item);
        }

        protected override void SetItem(int index, FluentSelectorBarItem item)
        {
            ArgumentNullException.ThrowIfNull(item);
            item.EnsureCanJoin(owner);
            base.SetItem(index, item);
        }
    }

    public FluentSelectorBarItem? SelectedItem
    {
        get => GetValue(SelectedItemProperty) as FluentSelectorBarItem;
        set
        {
            if (value is not null && !Items.Contains(value))
            {
                throw new ArgumentException("SelectedItem must be an element of Items.", nameof(SelectedItem));
            }

            SetValue(SelectedItemProperty, value);
        }
    }

    public event EventHandler<FluentSelectorBarSelectionChangedEventArgs>? SelectionChanged;

    internal FluentSelectorBarItemsControl? ItemsView => _itemsView;

    protected override AutomationPeer? OnCreateAutomationPeer() => new FluentSelectorBarAutomationPeer(this);

    protected override void OnTemplateChanged(ControlTemplate oldTemplate, ControlTemplate newTemplate)
    {
        if (_itemsView is not null) _itemsView.ItemsSource = null;
        _itemsView = null;
        base.OnTemplateChanged(oldTemplate, newTemplate);
    }

    public override void OnApplyTemplate()
    {
        if (_itemsView is not null) _itemsView.ItemsSource = null;
        _itemsView = null;

        base.OnApplyTemplate();
        _itemsView = GetTemplateChild("PART_ItemsView") as FluentSelectorBarItemsControl;
        if (_itemsView is not null)
        {
            _itemsView.ItemsSource = Items;
            _itemsView.SetValue(KeyboardNavigation.TabNavigationProperty, GetValue(KeyboardNavigation.TabNavigationProperty));
        }

        SyncAllSelectionStates();
    }

    internal bool SelectItem(FluentSelectorBarItem item)
    {
        if (item is null || !item.IsEnabled || !Items.Contains(item)) return false;
        SelectedItem = item;
        return true;
    }

    internal void OnItemIsSelectedChanged(FluentSelectorBarItem item, bool isSelected)
    {
        if (_updatingSelection) return;
        if (isSelected)
        {
            SelectedItem = item;
        }
        else if (ReferenceEquals(SelectedItem, item))
        {
            SelectedItem = null;
        }
    }

    internal void RunRollbackWithItemUnloaded(FluentSelectorBarItem item, Action rollback)
    {
        if (!IsLoaded || !item.IsLoaded)
        {
            rollback();
            return;
        }

        _detachingItems.Add(item);
        try
        {
            try
            {
                RemoveLogicalChild(item);
            }
            catch
            {
            }
        }
        finally
        {
            _detachingItems.Remove(item);
        }

        try
        {
            rollback();
        }
        finally
        {
            if (Items.Contains(item) && ReferenceEquals(item.Owner, this) && _ownedItems.Contains(item))
            {
                try
                {
                    AddLogicalChild(item);
                }
                catch
                {
                    if (item.IsLoaded && ReferenceEquals(LogicalTreeHelper.GetParent(item), this))
                    {
                        try
                        {
                            AddLogicalChild(item);
                        }
                        catch
                        {
                        }
                    }
                }
            }
        }
    }

    internal bool RunRollbackWithItemUnloaded(FluentSelectorBarItem item, Func<bool> rollback)
    {
        if (!IsLoaded || !item.IsLoaded) return rollback();

        _detachingItems.Add(item);
        try
        {
            try
            {
                RemoveLogicalChild(item);
            }
            catch
            {
            }
        }
        finally
        {
            _detachingItems.Remove(item);
        }

        try
        {
            return rollback();
        }
        finally
        {
            if (Items.Contains(item) && ReferenceEquals(item.Owner, this) && _ownedItems.Contains(item))
            {
                try
                {
                    AddLogicalChild(item);
                }
                catch
                {
                    if (item.IsLoaded && ReferenceEquals(LogicalTreeHelper.GetParent(item), this))
                    {
                        try
                        {
                            AddLogicalChild(item);
                        }
                        catch
                        {
                        }
                    }
                }
            }
        }
    }

    internal bool MoveFocusFrom(FluentSelectorBarItem item, Key key)
    {
        var index = Items.IndexOf(item);
        if (index < 0) return false;

        var leftToRight = FlowDirection == FlowDirection.LeftToRight;
        var delta = (leftToRight && key == Key.Right) || (!leftToRight && key == Key.Left) ? 1 : -1;
        for (var next = index + delta; next >= 0 && next < Items.Count; next += delta)
        {
            if (!IsFocusableItem(Items[next]) || !Items[next].Focus()) continue;
            if (ReferenceEquals(SelectedItem, Items[next])) return true;
            SelectedItem = Items[next];
            return true;
        }

        return false;
    }

    protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs args)
    {
        base.OnGotKeyboardFocus(args);
        if (SelectedItem is not null && IsFocusableItem(SelectedItem)) return;

        if (args.OriginalSource is FluentSelectorBarItem focused && Items.Contains(focused) && IsFocusableItem(focused))
        {
            SelectedItem = focused;
        }
        else
        {
            SelectFirstFocusableItem();
        }
    }

    private static object? CoerceSelectedItem(DependencyObject sender, object? baseValue)
    {
        var item = baseValue as FluentSelectorBarItem;
        return item is null || ((FluentSelectorBar)sender).Items.Contains(item) ? baseValue : null;
    }

    private static void OnSelectedItemChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var bar = (FluentSelectorBar)sender;
        bar.UpdateSelectionStates(args.OldValue as FluentSelectorBarItem, args.NewValue as FluentSelectorBarItem);
        bar.SelectionChanged?.Invoke(bar, new FluentSelectorBarSelectionChangedEventArgs());
    }

    private void OnItemsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs args)
    {
        foreach (var item in _ownedItems.Where(item => !Items.Contains(item)).ToArray())
        {
            if (ReferenceEquals(item.Owner, this)) item.Owner = null;
            if (!_detachingItems.Contains(item)) RemoveLogicalChild(item);
            _ownedItems.Remove(item);
        }

        foreach (var item in Items)
        {
            if (_ownedItems.Add(item) && !_detachingItems.Contains(item)) AddLogicalChild(item);
            item.Owner = this;
        }

        if (SelectedItem is null || !Items.Contains(SelectedItem))
        {
            var selected = Items.FirstOrDefault(item => item.IsSelected);
            SelectedItem = selected;
        }

        SyncAllSelectionStates();
    }

    private void SelectFirstFocusableItem()
    {
        if (SelectedItem is not null) return;
        foreach (var item in Items)
        {
            if (!IsFocusableItem(item)) continue;
            SelectedItem = item;
            break;
        }
    }

    private static bool IsFocusableItem(FluentSelectorBarItem item) =>
        item is { IsEnabled: true, Visibility: Visibility.Visible, Focusable: true };

    private void UpdateSelectionStates(FluentSelectorBarItem? oldItem, FluentSelectorBarItem? newItem)
    {
        _updatingSelection = true;
        try
        {
            if (oldItem is not null && !ReferenceEquals(oldItem, newItem)) oldItem.IsSelected = false;
            if (newItem is not null) newItem.IsSelected = true;
        }
        finally
        {
            _updatingSelection = false;
        }
    }

    private void SyncAllSelectionStates()
    {
        _updatingSelection = true;
        try
        {
            foreach (var item in Items)
            {
                item.Owner = this;
                item.SetCurrentValue(FluentSelectorBarItem.IsSelectedProperty, ReferenceEquals(item, SelectedItem));
            }
        }
        finally
        {
            _updatingSelection = false;
        }
    }

    private void ApplyDefaultStyle()
    {
        if ((Style is not null || _appliedDefaultStyle is not null) && !ReferenceEquals(Style, _appliedDefaultStyle)) return;
        if (_appliedDefaultStyle is null && !ReferenceEquals(ReadLocalValue(StyleProperty), DependencyProperty.UnsetValue)) return;
        if (TryFindResource("DefaultSelectorBarStyle") is not Style style) return;

        _appliedDefaultStyle = style;
        SetCurrentValue(StyleProperty, style);
    }
}
