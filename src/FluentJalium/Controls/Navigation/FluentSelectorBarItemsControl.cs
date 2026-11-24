using Jalium.UI;
using Jalium.UI.Automation.Peers;
using Jalium.UI.Controls;

namespace FluentJalium.Controls.Navigation;

internal sealed class FluentSelectorBarItemsControl : ItemsControl
{
    protected override bool IsItemItsOwnContainerOverride(object item) => item is FluentSelectorBarItem;

    protected override DependencyObject GetContainerForItemOverride() => new FluentSelectorBarItem();

    protected override AutomationPeer? OnCreateAutomationPeer() => new FluentSelectorBarItemsControlAutomationPeer(this);
}

internal sealed class FluentSelectorBarPanel : StackPanel
{
    protected override UIElementCollection CreateUIElementCollection(FrameworkElement logicalParent) =>
        new UIElementCollection(this, null);
}
