using Jalium.UI;

namespace FluentJalium.Controls;

/// <summary>Provides measure and arrange behavior for a <see cref="FluentLayoutPanel"/>.</summary>
public class FluentLayout : DependencyObject
{
    /// <summary>Raised when a layout requires a new measure pass.</summary>
    public event EventHandler? MeasureInvalidated;

    /// <summary>Raised when a layout requires a new arrange pass.</summary>
    public event EventHandler? ArrangeInvalidated;

    /// <summary>Initializes state for one layout context.</summary>
    public void InitializeForContext(FluentLayoutContext context) => InitializeForContextCore(context);

    /// <summary>Releases state for one layout context.</summary>
    public void UninitializeForContext(FluentLayoutContext context) => UninitializeForContextCore(context);

    /// <summary>Measures the children in <paramref name="context"/>.</summary>
    public Size Measure(FluentLayoutContext context, Size availableSize) => MeasureOverride(context, availableSize);

    /// <summary>Arranges the children in <paramref name="context"/>.</summary>
    public Size Arrange(FluentLayoutContext context, Size finalSize) => ArrangeOverride(context, finalSize);

    /// <summary>When overridden, initializes per-context state.</summary>
    protected virtual void InitializeForContextCore(FluentLayoutContext context)
    {
    }

    /// <summary>When overridden, releases per-context state.</summary>
    protected virtual void UninitializeForContextCore(FluentLayoutContext context)
    {
    }

    /// <summary>When overridden, measures and returns the desired layout size.</summary>
    protected virtual Size MeasureOverride(FluentLayoutContext context, Size availableSize) => default;

    /// <summary>When overridden, arranges children and returns the occupied size.</summary>
    protected virtual Size ArrangeOverride(FluentLayoutContext context, Size finalSize) => finalSize;

    /// <summary>Requests another measure pass from the owning panel.</summary>
    protected void InvalidateMeasure() => MeasureInvalidated?.Invoke(this, EventArgs.Empty);

    /// <summary>Requests another arrange pass from the owning panel.</summary>
    protected void InvalidateArrange() => ArrangeInvalidated?.Invoke(this, EventArgs.Empty);
}
