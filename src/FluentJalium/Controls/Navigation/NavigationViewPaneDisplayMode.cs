namespace FluentJalium.Controls;

/// <summary>
/// The navigation layout. Auto keeps the existing width-responsive left pane, Left pins the expanded pane,
/// and Top places destinations in a horizontal strip. WinUI also exposes LeftCompact and LeftMinimal; this
/// type does not implement those two modes.
/// </summary>
public enum NavigationViewPaneDisplayMode
{
    Auto = 0,
    Left = 1,
    Top = 2,
}
