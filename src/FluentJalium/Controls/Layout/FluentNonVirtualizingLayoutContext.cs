using Jalium.UI;

namespace FluentJalium.Controls;

/// <summary>Supplies every realized child to a non-virtualizing layout.</summary>
public sealed class FluentNonVirtualizingLayoutContext : FluentLayoutContext
{
    internal FluentNonVirtualizingLayoutContext()
    {
    }

    /// <summary>Gets a stable snapshot of the current host children.</summary>
    public IReadOnlyList<UIElement> Children { get; private set; } = [];

    internal void SetChildren(UIElement[] children) => Children = children;
}
