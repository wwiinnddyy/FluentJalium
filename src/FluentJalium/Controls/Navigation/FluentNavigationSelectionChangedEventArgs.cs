namespace FluentJalium.Controls;

public sealed class FluentNavigationSelectionChangedEventArgs : EventArgs
{
    internal FluentNavigationSelectionChangedEventArgs(
        FluentNavigationItem? previousItem, FluentNavigationItem? selectedItem, bool isSettingsSelected)
    {
        PreviousItem = previousItem;
        SelectedItem = selectedItem;
        IsSettingsSelected = isSettingsSelected;
    }

    public FluentNavigationItem? PreviousItem { get; }
    public FluentNavigationItem? SelectedItem { get; }

    /// <summary>
    /// Whether the new selection is the built-in settings destination. WinUI carries this beside the item because
    /// the settings item is created in code and is not a member of either public collection.
    /// </summary>
    public bool IsSettingsSelected { get; }
}