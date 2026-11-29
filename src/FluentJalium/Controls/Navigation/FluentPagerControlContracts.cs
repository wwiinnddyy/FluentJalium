using System.Collections.ObjectModel;
using Jalium.UI;

namespace FluentJalium.Controls.Navigation;

/// <summary>Selects the input used to display and change the current page.</summary>
/// <remarks>WinUI's <c>PagerControlDisplayMode</c>. Auto chooses ComboBox below ten finite pages and NumberBox otherwise.</remarks>
public enum FluentPagerControlDisplayMode
{
    /// <summary>Choose ComboBox or NumberBox from <see cref="FluentPagerControl.NumberOfPages"/>.</summary>
    Auto,
    /// <summary>Show a native ComboBox.</summary>
    ComboBox,
    /// <summary>Show a native NumberBox.</summary>
    NumberBox,
    /// <summary>Show numeric page buttons.</summary>
    ButtonPanel,
}

/// <summary>Controls whether a navigation button is shown at the edge of the pager.</summary>
public enum FluentPagerControlButtonVisibility
{
    /// <summary>Show the button, disabling it when its navigation direction is unavailable.</summary>
    Visible,
    /// <summary>Hide the button without reclaiming its layout slot at the relevant edge.</summary>
    HiddenOnEdge,
    /// <summary>Remove the button from layout.</summary>
    Hidden,
}

/// <summary>Carries the zero-based page indices before and after a selection change.</summary>
public sealed class FluentPagerControlSelectedIndexChangedEventArgs : EventArgs
{
    internal FluentPagerControlSelectedIndexChangedEventArgs(int previousPageIndex, int newPageIndex)
    {
        PreviousPageIndex = previousPageIndex;
        NewPageIndex = newPageIndex;
    }

    /// <summary>Gets the previously selected zero-based page index.</summary>
    public int PreviousPageIndex { get; }

    /// <summary>Gets the newly selected zero-based page index.</summary>
    public int NewPageIndex { get; }
}

/// <summary>Owns the page lists exposed by <see cref="FluentPagerControl.TemplateSettings"/>.</summary>
/// <remarks>
/// The lists mirror WinUI's mutable vectors. They are replaced in place by the pager, so template bindings keep
/// observing the same instances. Number-panel entries are the native elements realized by this control's
/// non-virtualized StackPanel, not a promise of repeater virtualization.
/// </remarks>
public class FluentPagerControlTemplateSettings : DependencyObject
{
    /// <summary>Creates an empty template-settings object.</summary>
    public FluentPagerControlTemplateSettings()
    {
    }

    /// <summary>Gets the one-based page values used by ComboBox mode.</summary>
    public ObservableCollection<object> Pages { get; } = [];

    /// <summary>Gets the native buttons and ellipsis elements used by button-panel mode.</summary>
    public ObservableCollection<object> NumberPanelItems { get; } = [];
}
