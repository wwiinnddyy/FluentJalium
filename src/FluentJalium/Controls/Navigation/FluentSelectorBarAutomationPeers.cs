using Jalium.UI.Automation;
using Jalium.UI.Automation.Peers;
using Jalium.UI.Automation.Provider;
using Jalium.UI.Controls;

namespace FluentJalium.Controls.Navigation;

internal sealed class FluentSelectorBarAutomationPeer : FrameworkElementAutomationPeer, ISelectionProvider
{
    public FluentSelectorBarAutomationPeer(FluentSelectorBar owner) : base(owner)
    {
    }

    private FluentSelectorBar OwnerSelectorBar => (FluentSelectorBar)Owner;

    public bool CanSelectMultiple => false;
    public bool IsSelectionRequired => false;

    public AutomationPeer[] GetSelection()
    {
        var selected = OwnerSelectorBar.SelectedItem;
        if (selected is null) return [];
        return [selected.GetAutomationPeer() ?? new FluentSelectorBarItemAutomationPeer(selected)];
    }

    public override object? GetPattern(PatternInterface patternInterface) =>
        patternInterface == PatternInterface.Selection ? this : base.GetPattern(patternInterface);

    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;
    protected override string GetClassNameCore() => nameof(FluentSelectorBar);
    protected override bool IsControlElementCore() => false;
    protected override bool IsContentElementCore() => false;

    IRawElementProviderSimple[] ISelectionProvider.GetSelection() =>
        GetSelection().Select(peer => ProviderFromPeer(peer)!).ToArray();

    bool ISelectionProvider.CanSelectMultiple => CanSelectMultiple;
    bool ISelectionProvider.IsSelectionRequired => IsSelectionRequired;
}

internal sealed class FluentSelectorBarItemsControlAutomationPeer : ItemsControlAutomationPeer, ISelectionProvider
{
    public FluentSelectorBarItemsControlAutomationPeer(FluentSelectorBarItemsControl owner) : base(owner)
    {
    }

    private FluentSelectorBarItemsControl OwnerItems => (FluentSelectorBarItemsControl)Owner;

    public bool CanSelectMultiple => false;
    public bool IsSelectionRequired => false;

    public AutomationPeer[] GetSelection()
    {
        var selected = OwnerItems.ItemsSource?.Cast<FluentSelectorBarItem>().FirstOrDefault(static item => item.IsSelected);
        return selected is null ? [] : [FindOrCreateItemAutomationPeer(selected)];
    }

    public override object? GetPattern(PatternInterface patternInterface) =>
        patternInterface == PatternInterface.Selection ? this : base.GetPattern(patternInterface);

    protected override ItemAutomationPeer CreateItemAutomationPeer(object item) =>
        item is FluentSelectorBarItem selectorItem
            ? new FluentSelectorBarItemAutomationPeer(selectorItem, this)
            : throw new InvalidOperationException("SelectorBar only supports FluentSelectorBarItem containers.");

    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.List;
    protected override string GetClassNameCore() => "SelectorBarItemsView";

    IRawElementProviderSimple[] ISelectionProvider.GetSelection() =>
        GetSelection().Select(peer => ProviderFromPeer(peer)!).ToArray();

    bool ISelectionProvider.CanSelectMultiple => CanSelectMultiple;
    bool ISelectionProvider.IsSelectionRequired => IsSelectionRequired;
}

internal sealed class FluentSelectorBarItemAutomationPeer : ItemAutomationPeer, ISelectionItemProvider
{
    public FluentSelectorBarItemAutomationPeer(FluentSelectorBarItem item, ItemsControlAutomationPeer itemsPeer) : base(item, itemsPeer)
    {
    }

    public FluentSelectorBarItemAutomationPeer(FluentSelectorBarItem item) : base(item)
    {
    }

    private FluentSelectorBarItem ItemOwner => (FluentSelectorBarItem)Item;
    public bool IsSelected => ItemOwner.IsSelected;
    public AutomationPeer? SelectionContainer => ItemsControlAutomationPeer ?? ItemOwner.Owner?.ItemsView?.GetAutomationPeer();

    public void Select() => ItemOwner.Select();
    public void AddToSelection() => Select();
    public void RemoveFromSelection() => ItemOwner.IsSelected = false;

    public override object? GetPattern(PatternInterface patternInterface) =>
        patternInterface == PatternInterface.SelectionItem ? this : base.GetPattern(patternInterface);

    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.ListItem;
    protected override string GetClassNameCore() => nameof(FluentSelectorBarItem);
    protected override string GetAutomationIdCore() => AutomationProperties.GetAutomationId(ItemOwner);
    protected override string GetLocalizedControlTypeCore() => "Selector bar item";

    protected override string GetNameCore()
    {
        var name = AutomationProperties.GetName(ItemOwner);
        if (!string.IsNullOrEmpty(name)) return name;
        if (!string.IsNullOrEmpty(ItemOwner.Text)) return ItemOwner.Text;
        var childName = ItemOwner.Child?.GetAutomationPeer()?.GetName();
        if (!string.IsNullOrEmpty(childName)) return childName;
        return GetLocalizedControlTypeCore();
    }

    bool ISelectionItemProvider.IsSelected => IsSelected;
    IRawElementProviderSimple ISelectionItemProvider.SelectionContainer =>
        SelectionContainer is { } container ? ProviderFromPeer(container)! : null!;
    void ISelectionItemProvider.Select() => Select();
    void ISelectionItemProvider.AddToSelection() => AddToSelection();
    void ISelectionItemProvider.RemoveFromSelection() => RemoveFromSelection();
}
