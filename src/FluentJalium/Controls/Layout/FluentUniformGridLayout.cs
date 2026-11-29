using Jalium.UI;
using Jalium.UI.Controls;

namespace FluentJalium.Controls;

/// <summary>Alignment of items within a uniform-grid line.</summary>
public enum FluentUniformGridLayoutItemsJustification
{
    Start,
    Center,
    End,
    SpaceAround,
    SpaceBetween,
    SpaceEvenly
}

/// <summary>Stretch behavior for uniform-grid cells.</summary>
public enum FluentUniformGridLayoutItemsStretch
{
    None,
    Fill,
    Uniform
}

/// <summary>Places children in equally sized cells, wrapping by width or height.</summary>
public class FluentUniformGridLayout : FluentNonVirtualizingLayout
{
    /// <summary>Identifies the <see cref="Orientation"/> dependency property.</summary>
    public static readonly DependencyProperty OrientationProperty = DependencyProperty.Register(
        nameof(Orientation), typeof(Orientation), typeof(FluentUniformGridLayout),
        new PropertyMetadata(Orientation.Horizontal, OnGeometryChanged));

    /// <summary>Identifies the <see cref="MinItemWidth"/> dependency property.</summary>
    public static readonly DependencyProperty MinItemWidthProperty = DependencyProperty.Register(
        nameof(MinItemWidth), typeof(double), typeof(FluentUniformGridLayout), new PropertyMetadata(0d, OnGeometryChanged));

    /// <summary>Identifies the <see cref="MinItemHeight"/> dependency property.</summary>
    public static readonly DependencyProperty MinItemHeightProperty = DependencyProperty.Register(
        nameof(MinItemHeight), typeof(double), typeof(FluentUniformGridLayout), new PropertyMetadata(0d, OnGeometryChanged));

    /// <summary>Identifies the <see cref="MinRowSpacing"/> dependency property.</summary>
    public static readonly DependencyProperty MinRowSpacingProperty = DependencyProperty.Register(
        nameof(MinRowSpacing), typeof(double), typeof(FluentUniformGridLayout), new PropertyMetadata(0d, OnGeometryChanged));

    /// <summary>Identifies the <see cref="MinColumnSpacing"/> dependency property.</summary>
    public static readonly DependencyProperty MinColumnSpacingProperty = DependencyProperty.Register(
        nameof(MinColumnSpacing), typeof(double), typeof(FluentUniformGridLayout), new PropertyMetadata(0d, OnGeometryChanged));

    /// <summary>Identifies the <see cref="ItemsJustification"/> dependency property.</summary>
    public static readonly DependencyProperty ItemsJustificationProperty = DependencyProperty.Register(
        nameof(ItemsJustification), typeof(FluentUniformGridLayoutItemsJustification), typeof(FluentUniformGridLayout),
        new PropertyMetadata(FluentUniformGridLayoutItemsJustification.Start, OnGeometryChanged));

    /// <summary>Identifies the <see cref="ItemsStretch"/> dependency property.</summary>
    public static readonly DependencyProperty ItemsStretchProperty = DependencyProperty.Register(
        nameof(ItemsStretch), typeof(FluentUniformGridLayoutItemsStretch), typeof(FluentUniformGridLayout),
        new PropertyMetadata(FluentUniformGridLayoutItemsStretch.None, OnGeometryChanged));

    /// <summary>Identifies the <see cref="MaximumRowsOrColumns"/> dependency property.</summary>
    public static readonly DependencyProperty MaximumRowsOrColumnsProperty = DependencyProperty.Register(
        nameof(MaximumRowsOrColumns), typeof(int), typeof(FluentUniformGridLayout), new PropertyMetadata(-1, OnGeometryChanged));

    /// <summary>Gets or sets the wrapping direction.</summary>
    public Orientation Orientation
    {
        get => (Orientation)GetValue(OrientationProperty)!;
        set => SetValue(OrientationProperty, value);
    }

    /// <summary>Gets or sets the minimum cell width; zero derives it from the first item.</summary>
    public double MinItemWidth
    {
        get => (double)GetValue(MinItemWidthProperty)!;
        set => SetValue(MinItemWidthProperty, value);
    }

    /// <summary>Gets or sets the minimum cell height; zero derives it from the first item.</summary>
    public double MinItemHeight
    {
        get => (double)GetValue(MinItemHeightProperty)!;
        set => SetValue(MinItemHeightProperty, value);
    }

    /// <summary>Gets or sets the minimum gap between rows.</summary>
    public double MinRowSpacing
    {
        get => (double)GetValue(MinRowSpacingProperty)!;
        set => SetValue(MinRowSpacingProperty, value);
    }

    /// <summary>Gets or sets the minimum gap between columns.</summary>
    public double MinColumnSpacing
    {
        get => (double)GetValue(MinColumnSpacingProperty)!;
        set => SetValue(MinColumnSpacingProperty, value);
    }

    /// <summary>Gets or sets alignment within each grid line.</summary>
    public FluentUniformGridLayoutItemsJustification ItemsJustification
    {
        get => (FluentUniformGridLayoutItemsJustification)GetValue(ItemsJustificationProperty)!;
        set => SetValue(ItemsJustificationProperty, value);
    }

    /// <summary>Gets or sets how cells consume spare space.</summary>
    public FluentUniformGridLayoutItemsStretch ItemsStretch
    {
        get => (FluentUniformGridLayoutItemsStretch)GetValue(ItemsStretchProperty)!;
        set => SetValue(ItemsStretchProperty, value);
    }

    /// <summary>Gets or sets the maximum items per line; -1 is unlimited and zero becomes one.</summary>
    public int MaximumRowsOrColumns
    {
        get => (int)GetValue(MaximumRowsOrColumnsProperty)!;
        set => SetValue(MaximumRowsOrColumnsProperty, value);
    }

    /// <inheritdoc/>
    protected override void InitializeForContextCore(FluentLayoutContext context)
    {
        context.SetLayoutState(context.LayoutState as FluentUniformGridState ?? new FluentUniformGridState());
    }

    /// <inheritdoc/>
    protected override Size MeasureOverride(FluentNonVirtualizingLayoutContext context, Size availableSize)
    {
        var state = State(context);
        state.Bounds.Reset(context.Children);
        if (state.Bounds.Elements.Length == 0)
        {
            state.Bounds.Desired = default;
            return default;
        }

        var horizontal = Orientation == Orientation.Horizontal;
        var availableMinor = horizontal ? availableSize.Width : availableSize.Height;
        var minorSpacing = horizontal ? MinColumnSpacing : MinRowSpacing;
        var first = state.Bounds.Elements[0];
        first.Measure(availableSize);
        var width = MinItemWidth > 0 ? MinItemWidth : first.DesiredSize.Width;
        var height = MinItemHeight > 0 ? MinItemHeight : first.DesiredSize.Height;
        var count = Limit(state.Bounds.Elements.Length, availableMinor, horizontal ? width : height, minorSpacing);
        state.ItemsPerLine = count;
        state.Cell = Stretch(width, height, availableMinor, count, horizontal ? minorSpacing : 0, horizontal ? 0 : minorSpacing);

        var major = 0d;
        var extentMinor = 0d;
        for (var index = 0; index < state.Bounds.Elements.Length; index++)
        {
            var child = state.Bounds.Elements[index];
            var measureSize = state.Cell;
            if (ItemsStretch != FluentUniformGridLayoutItemsStretch.None)
            {
                measureSize = Stretch(width, height, availableMinor, count, horizontal ? minorSpacing : 0, horizontal ? 0 : minorSpacing);
            }

            child.Measure(measureSize);
            var line = index / count;
            var column = index % count;
            var lineCount = Math.Min(count, state.Bounds.Elements.Length - line * count);
            var (offset, gap) = FluentLayoutGeometry.Align(
                lineCount, availableMinor, lineCount * state.Cell.Width + (lineCount - 1) * minorSpacing,
                minorSpacing, (int)ItemsJustification);
            var x = offset + column * (state.Cell.Width + gap);
            var y = line * (state.Cell.Height + (horizontal ? MinRowSpacing : minorSpacing));
            state.Bounds.Rects[index] = horizontal
                ? new Rect(x, y, state.Cell.Width, state.Cell.Height)
                : new Rect(y, x, state.Cell.Width, state.Cell.Height);
            extentMinor = Math.Max(extentMinor, x + state.Cell.Width);
            major = Math.Max(major, y + state.Cell.Height);
        }

        state.Bounds.Desired = horizontal
            ? new Size(double.IsInfinity(availableMinor) ? extentMinor : availableMinor, major)
            : new Size(major, double.IsInfinity(availableMinor) ? extentMinor : availableMinor);
        return state.Bounds.Desired;
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(FluentNonVirtualizingLayoutContext context, Size finalSize)
    {
        var state = State(context);
        var horizontal = Orientation == Orientation.Horizontal;
        var availableMinor = horizontal ? finalSize.Width : finalSize.Height;
        var minorSpacing = FluentLayoutGeometry.NonNegative(horizontal ? MinColumnSpacing : MinRowSpacing);
        var majorSpacing = FluentLayoutGeometry.NonNegative(horizontal ? MinRowSpacing : MinColumnSpacing);
        for (var index = 0; index < state.Bounds.Elements.Length; index++)
        {
            var line = index / state.ItemsPerLine;
            var column = index % state.ItemsPerLine;
            var lineCount = Math.Min(state.ItemsPerLine, state.Bounds.Elements.Length - line * state.ItemsPerLine);
            var (offset, gap) = FluentLayoutGeometry.Align(
                lineCount, availableMinor, lineCount * state.Cell.Width + (lineCount - 1) * minorSpacing,
                minorSpacing, (int)ItemsJustification);
            var minor = offset + column * (state.Cell.Width + gap);
            var major = line * (state.Cell.Height + majorSpacing);
            state.Bounds.Elements[index].Arrange(horizontal
                ? new Rect(minor + context.ArrangeOffset.X, major + context.ArrangeOffset.Y, state.Cell.Width, state.Cell.Height)
                : new Rect(major + context.ArrangeOffset.X, minor + context.ArrangeOffset.Y, state.Cell.Width, state.Cell.Height));
        }

        return finalSize;
    }

    private FluentUniformGridState State(FluentLayoutContext context)
    {
        if (context.LayoutState is FluentUniformGridState state)
        {
            return state;
        }

        state = new FluentUniformGridState();
        context.SetLayoutState(state);
        return state;
    }

    private int Limit(int itemCount, double availableMinor, double minorSize, double spacing)
    {
        var maximum = MaximumRowsOrColumns < 0 ? int.MaxValue : Math.Max(1, MaximumRowsOrColumns);
        if (double.IsInfinity(availableMinor))
        {
            return Math.Min(itemCount, maximum);
        }

        var basedOnSize = Math.Max(1, (int)(availableMinor / Math.Max(0.0001, minorSize + FluentLayoutGeometry.NonNegative(spacing))));
        return Math.Min(maximum, basedOnSize);
    }

    private Size Stretch(double width, double height, double availableMinor, int count, double horizontalSpacing, double verticalSpacing)
    {
        if (ItemsStretch == FluentUniformGridLayoutItemsStretch.None || double.IsInfinity(availableMinor))
        {
            return new Size(width, height);
        }

        var horizontal = Orientation == Orientation.Horizontal;
        var minorSize = horizontal ? width : height;
        var spacing = horizontal ? horizontalSpacing : verticalSpacing;
        var extra = Math.Max(0, availableMinor - (count * (minorSize + spacing) - spacing)) / count;
        if (ItemsStretch == FluentUniformGridLayoutItemsStretch.Fill)
        {
            return horizontal ? new Size(width + extra, height) : new Size(width, height + extra);
        }

        var majorExtra = minorSize > 0 ? (horizontal ? height : width) * extra / minorSize : 0;
        return horizontal ? new Size(width + extra, height + majorExtra) : new Size(width + majorExtra, height + extra);
    }

    private static void OnGeometryChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args) =>
        ((FluentUniformGridLayout)sender).InvalidateMeasure();

    private sealed class FluentUniformGridState
    {
        internal FluentLayoutBounds Bounds { get; } = new();
        internal Size Cell { get; set; }
        internal int ItemsPerLine { get; set; } = 1;
    }
}
