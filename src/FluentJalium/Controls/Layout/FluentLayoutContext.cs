using Jalium.UI;

namespace FluentJalium.Controls;

/// <summary>Carries state owned by one layout and one items host.</summary>
public class FluentLayoutContext : DependencyObject
{
    private object? _layoutState;

    /// <summary>Gets or sets state scoped to this context.</summary>
    public object? LayoutState
    {
        get => _layoutState;
        protected set => _layoutState = value;
    }

    internal Point ArrangeOffset { get; set; }

    internal void SetLayoutState(object? state) => _layoutState = state;
}
