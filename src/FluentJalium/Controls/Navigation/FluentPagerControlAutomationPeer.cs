using Jalium.UI.Automation;
using Jalium.UI.Automation.Peers;
using Jalium.UI.Automation.Provider;
using Jalium.UI.Controls;

namespace FluentJalium.Controls.Navigation;

/// <summary>Exposes the upstream pager's single-selection contract without inventing item peers.</summary>
internal sealed class FluentPagerControlAutomationPeer : FrameworkElementAutomationPeer, ISelectionProvider
{
    public FluentPagerControlAutomationPeer(FluentPagerControl owner) : base(owner)
    {
    }

    public bool CanSelectMultiple => false;
    public bool IsSelectionRequired => true;

    // PagerControlAutomationPeer.cpp deliberately returns an empty array: numeric-panel positions do not map
    // cleanly to page indices, and ComboBox/NumberBox are separate input controls rather than selection items.
    public AutomationPeer[] GetSelection() => [];

    public override object? GetPattern(PatternInterface patternInterface) =>
        patternInterface == PatternInterface.Selection ? this : base.GetPattern(patternInterface);

    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Menu;
    protected override string GetClassNameCore() => nameof(FluentPagerControl);

    IRawElementProviderSimple[] ISelectionProvider.GetSelection() => [];
    bool ISelectionProvider.CanSelectMultiple => CanSelectMultiple;
    bool ISelectionProvider.IsSelectionRequired => IsSelectionRequired;
}
