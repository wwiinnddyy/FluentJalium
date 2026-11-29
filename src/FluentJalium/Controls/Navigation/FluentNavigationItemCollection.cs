using System.Collections.ObjectModel;
using Jalium.UI;

namespace FluentJalium.Controls;

/// <summary>
/// A navigation view's ordered, mutable pane content. WinUI's MenuItems is a list of objects, not a list of
/// destinations: a group header and a separator sit in the same order as the items and are not selectable.
/// An element belongs to exactly one collection. Mutations synchronously update the pane and selection on the
/// UI thread.
/// </summary>
public sealed class FluentNavigationItemCollection : Collection<object>
{
    private readonly FluentNavigationView _owner;

    internal FluentNavigationItemCollection(FluentNavigationView owner) => _owner = owner;

    protected override void InsertItem(int index, object item)
    {
        ValidateNewItem(item);
        base.InsertItem(index, item);
        _owner.OnItemsChanged(null, item);
    }

    protected override void SetItem(int index, object item)
    {
        var previous = this[index];
        if (ReferenceEquals(previous, item)) return;
        ValidateNewItem(item);
        base.SetItem(index, item);
        _owner.OnItemsChanged(previous, item);
    }

    protected override void RemoveItem(int index)
    {
        var previous = this[index];
        base.RemoveItem(index);
        _owner.OnItemsChanged(previous, null);
    }

    protected override void ClearItems()
    {
        var previous = this.ToArray();
        base.ClearItems();
        foreach (var item in previous) _owner.DetachContent(item);
        _owner.RefreshItems();
    }

    private static void ValidateNewItem(object item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (item is not UIElement element)
            throw new ArgumentException("Pane content must be a UIElement: a navigation item, a group header or a separator.", nameof(item));
        if (element.VisualParent != null || element is FluentNavigationItem { Owner: not null })
            throw new InvalidOperationException("Remove the navigation item from its existing parent before inserting it.");
    }
}