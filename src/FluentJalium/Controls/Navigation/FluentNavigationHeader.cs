using Jalium.UI.Controls;

namespace FluentJalium.Controls;

/// <summary>
/// A group header for the navigation pane. This type exists for one call, and the call is a measured gap rather
/// than a preference: the native <see cref="NavigationViewItemHeader"/> leaves ContentControl in direct content
/// management, so it stores a ControlTemplate and never builds it. Measured on 26.11.0 by handing the same
/// ControlTemplate instance to both types - the native one reports Template non-null and still zero visual
/// children, while a subclass that opts into template content management builds one child and a live HeaderText
/// part. IsEnabled makes no difference to either reading. The separator beside it needs no such subclass: it is
/// Control-derived and builds its template.
/// </summary>
public sealed class FluentNavigationHeader : NavigationViewItemHeader
{
    public FluentNavigationHeader() => UseTemplateContentManagement();
}