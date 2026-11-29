using Jalium.UI;

namespace FluentJalium.Controls;

/// <summary>Base class for layouts that measure and arrange every child.</summary>
public abstract class FluentNonVirtualizingLayout : FluentLayout
{
    /// <inheritdoc/>
    protected sealed override Size MeasureOverride(FluentLayoutContext context, Size availableSize)
    {
        ArgumentNullException.ThrowIfNull(context);
        return context is FluentNonVirtualizingLayoutContext nonVirtualizing
            ? MeasureOverride(nonVirtualizing, availableSize)
            : throw new ArgumentException("The context must be non-virtualizing.", nameof(context));
    }

    /// <inheritdoc/>
    protected sealed override Size ArrangeOverride(FluentLayoutContext context, Size finalSize)
    {
        ArgumentNullException.ThrowIfNull(context);
        return context is FluentNonVirtualizingLayoutContext nonVirtualizing
            ? ArrangeOverride(nonVirtualizing, finalSize)
            : throw new ArgumentException("The context must be non-virtualizing.", nameof(context));
    }

    /// <summary>When overridden, measures every child.</summary>
    protected virtual Size MeasureOverride(FluentNonVirtualizingLayoutContext context, Size availableSize) => default;

    /// <summary>When overridden, arranges every child.</summary>
    protected virtual Size ArrangeOverride(FluentNonVirtualizingLayoutContext context, Size finalSize) => finalSize;
}
