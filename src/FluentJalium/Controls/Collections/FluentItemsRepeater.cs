using Jalium.UI;
using Jalium.UI.Controls;

namespace FluentJalium.Controls;

/// <summary>Carries the element and logical index for a repeater lifecycle event.</summary>
public sealed class FluentItemsRepeaterElementPreparedEventArgs : EventArgs
{
    internal FluentItemsRepeaterElementPreparedEventArgs(UIElement element, int index)
    {
        Element = element;
        Index = index;
    }

    /// <summary>Gets the realized element.</summary>
    public UIElement Element { get; }

    /// <summary>Gets the item index represented by the element.</summary>
    public int Index { get; }
}

/// <summary>Carries the element and logical index for a repeater clearing event.</summary>
public sealed class FluentItemsRepeaterElementClearingEventArgs : EventArgs
{
    internal FluentItemsRepeaterElementClearingEventArgs(UIElement element, int index)
    {
        Element = element;
        Index = index;
    }

    /// <summary>Gets the element being cleared.</summary>
    public UIElement Element { get; }

    /// <summary>Gets the item index represented by the element.</summary>
    public int Index { get; }
}

/// <summary>Realizes every item with a native items pipeline and arranges it with a <see cref="FluentLayout"/>.</summary>
/// <remarks>This foundation does not virtualize, recycle viewport elements, or expose WinUI factory and source-view abstractions that the runtime does not provide.</remarks>
public class FluentItemsRepeater : ItemsControl
{
    private readonly Dictionary<UIElement, (int Index, object? Item)> _prepared = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<UIElement, (int Index, object? Item)> _announced = new(ReferenceEqualityComparer.Instance);
    private FluentLayoutPanel? _panel;
    private int _changeVersion;

    /// <summary>Identifies the <see cref="Layout"/> dependency property.</summary>
    public static readonly DependencyProperty LayoutProperty = DependencyProperty.Register(
        nameof(Layout), typeof(FluentLayout), typeof(FluentItemsRepeater), new PropertyMetadata(null, OnLayoutChanged));

    /// <summary>Creates a repeater with a vertical stack layout.</summary>
    public FluentItemsRepeater()
    {
        Layout = new FluentStackLayout();
        var itemsPanel = new ItemsPanelTemplate();
        itemsPanel.SetVisualTree(() => new FluentLayoutPanel { Layout = Layout });
        ItemsPanel = itemsPanel;
    }

    /// <summary>Raised after an element has been attached to the items host.</summary>
    public event EventHandler<FluentItemsRepeaterElementPreparedEventArgs>? ElementPrepared;

    /// <summary>Raised before a realized element is cleared.</summary>
    public event EventHandler<FluentItemsRepeaterElementClearingEventArgs>? ElementClearing;

    /// <summary>Gets or sets the layout that positions the realized elements.</summary>
    public FluentLayout Layout
    {
        get => (FluentLayout)GetValue(LayoutProperty)!;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            SetValue(LayoutProperty, value);
        }
    }

    /// <summary>Gets a realized element by item index.</summary>
    public UIElement? GetElement(int index) => TryGetElement(index, out var element) ? element : null;

    /// <summary>Tries to get the realized element for an item index.</summary>
    public bool TryGetElement(int index, out UIElement? element)
    {
        element = ItemContainerGenerator.ContainerFromIndex(index) as UIElement;
        if (element is null || ItemsHost?.Children.Contains(element) != true)
        {
            element = null;
            return false;
        }

        return true;
    }

    /// <summary>Gets the item index represented by a realized element, or <c>-1</c>.</summary>
    public int GetElementIndex(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        var index = ItemContainerGenerator.IndexFromContainer(element);
        return index >= 0 && ItemsHost?.Children.Contains(element) == true ? index : -1;
    }

    /// <inheritdoc/>
    protected override Panel CreateItemsPanel()
    {
        _panel = new FluentLayoutPanel { Layout = Layout };
        return _panel;
    }

    /// <inheritdoc/>
    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);
        if (element is UIElement realized)
        {
            _prepared[realized] = (ItemContainerGenerator.IndexFromContainer(realized), item);
        }
    }

    /// <inheritdoc/>
    protected override void ClearContainerForItemOverride(DependencyObject element, object item)
    {
        if (element is UIElement realized)
        {
            NotifyClearing(realized);
        }

        base.ClearContainerForItemOverride(element, item);
    }

    /// <inheritdoc/>
    protected override void RefreshItems()
    {
        _changeVersion++;
        NotifyAllClearing();
        base.RefreshItems();
    }

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        ApplyLayoutToPanel();
        var desired = base.MeasureOverride(availableSize);
        if (ApplyLayoutToPanel())
        {
            desired = base.MeasureOverride(availableSize);
        }

        SynchronizeElements(_changeVersion);
        return desired;
    }

    protected override void OnItemsPanelChanged(ItemsPanelTemplate? oldItemsPanel, ItemsPanelTemplate? newItemsPanel)
    {
        base.OnItemsPanelChanged(oldItemsPanel, newItemsPanel);
        ApplyLayoutToPanel();
    }

    private void SynchronizeElements(int version)
    {
        _panel = ItemsHost as FluentLayoutPanel;
        var children = ItemsHost?.Children.OfType<UIElement>().ToArray() ?? [];
        var current = new HashSet<UIElement>(children, ReferenceEqualityComparer.Instance);

        foreach (var element in _announced.Keys.Where(element => !current.Contains(element)).ToArray())
        {
            NotifyClearing(element);
        }

        foreach (var element in _prepared.Keys.Where(element => !current.Contains(element)).ToArray())
        {
            _prepared.Remove(element);
        }

        foreach (var element in children)
        {
            if (version != _changeVersion)
            {
                return;
            }

            if (!_prepared.TryGetValue(element, out var info))
            {
                var index = ItemContainerGenerator.IndexFromContainer(element);
                if (index < 0)
                {
                    continue;
                }

                info = (index, ItemContainerGenerator.ItemFromContainer(element));
                _prepared[element] = info;
            }

            if (_announced.ContainsKey(element))
            {
                continue;
            }

            _announced[element] = info;
            ElementPrepared?.Invoke(this, new FluentItemsRepeaterElementPreparedEventArgs(element, info.Index));
        }
    }

    private void NotifyAllClearing()
    {
        var elements = _announced.ToArray();
        _announced.Clear();
        _prepared.Clear();
        foreach (var pair in elements)
        {
            ElementClearing?.Invoke(this, new FluentItemsRepeaterElementClearingEventArgs(pair.Key, pair.Value.Index));
        }
    }

    private void NotifyClearing(UIElement element)
    {
        if (!_announced.Remove(element, out var info))
        {
            _prepared.Remove(element);
            return;
        }

        _prepared.Remove(element);
        ElementClearing?.Invoke(this, new FluentItemsRepeaterElementClearingEventArgs(element, info.Index));
    }

    private bool ApplyLayoutToPanel()
    {
        var panel = ItemsHost as FluentLayoutPanel;
        if (panel is null) return false;

        _panel = panel;
        if (ReferenceEquals(panel.Layout, Layout)) return false;
        panel.Layout = Layout;
        return true;
    }

    private static void OnLayoutChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var repeater = (FluentItemsRepeater)sender;
        repeater.ApplyLayoutToPanel();
        repeater.InvalidateMeasure();
    }
}
