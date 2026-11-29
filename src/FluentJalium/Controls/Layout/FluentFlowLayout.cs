using Jalium.UI;
using Jalium.UI.Controls;

namespace FluentJalium.Controls;

/// <summary>Line alignment for <see cref="FluentFlowLayout"/>.</summary>
public enum FluentFlowLayoutLineAlignment
{
    Start,
    Center,
    End,
    SpaceAround,
    SpaceBetween,
    SpaceEvenly
}

/// <summary>Wraps variable-sized children into lines.</summary>
public class FluentFlowLayout : FluentNonVirtualizingLayout
{
    /// <summary>Identifies the <see cref="Orientation"/> dependency property.</summary>
    public static readonly DependencyProperty OrientationProperty = DependencyProperty.Register(
        nameof(Orientation), typeof(Orientation), typeof(FluentFlowLayout),
        new PropertyMetadata(Orientation.Horizontal, OnGeometryChanged));

    /// <summary>Identifies the <see cref="LineSpacing"/> dependency property.</summary>
    public static readonly DependencyProperty LineSpacingProperty = DependencyProperty.Register(
        nameof(LineSpacing), typeof(double), typeof(FluentFlowLayout), new PropertyMetadata(0d, OnGeometryChanged));

    /// <summary>Identifies the <see cref="MinItemSpacing"/> dependency property.</summary>
    public static readonly DependencyProperty MinItemSpacingProperty = DependencyProperty.Register(
        nameof(MinItemSpacing), typeof(double), typeof(FluentFlowLayout), new PropertyMetadata(0d, OnGeometryChanged));

    /// <summary>Identifies the <see cref="LineAlignment"/> dependency property.</summary>
    public static readonly DependencyProperty LineAlignmentProperty = DependencyProperty.Register(
        nameof(LineAlignment), typeof(FluentFlowLayoutLineAlignment), typeof(FluentFlowLayout),
        new PropertyMetadata(FluentFlowLayoutLineAlignment.Start, OnGeometryChanged));

    /// <summary>Gets or sets the wrapping direction.</summary>
    public Orientation Orientation
    {
        get => (Orientation)GetValue(OrientationProperty)!;
        set => SetValue(OrientationProperty, value);
    }

    /// <summary>Gets or sets the gap between lines.</summary>
    public double LineSpacing
    {
        get => (double)GetValue(LineSpacingProperty)!;
        set => SetValue(LineSpacingProperty, value);
    }

    /// <summary>Gets or sets the minimum gap between items on a line.</summary>
    public double MinItemSpacing
    {
        get => (double)GetValue(MinItemSpacingProperty)!;
        set => SetValue(MinItemSpacingProperty, value);
    }

    /// <summary>Gets or sets alignment within each line.</summary>
    public FluentFlowLayoutLineAlignment LineAlignment
    {
        get => (FluentFlowLayoutLineAlignment)GetValue(LineAlignmentProperty)!;
        set => SetValue(LineAlignmentProperty, value);
    }

    /// <inheritdoc/>
    protected override Size MeasureOverride(FluentNonVirtualizingLayoutContext context, Size availableSize)
    {
        var bounds = Bounds(context);
        bounds.Reset(context.Children);
        var horizontal = Orientation == Orientation.Horizontal;
        var availableMinor = horizontal ? availableSize.Width : availableSize.Height;
        var spacing = FluentLayoutGeometry.NonNegative(MinItemSpacing);
        var lineSpacing = FluentLayoutGeometry.NonNegative(LineSpacing);
        var lineStart = 0;
        var lineMinor = 0d;
        var lineMajor = 0d;
        var major = 0d;
        var extentMinor = 0d;

        for (var index = 0; index < bounds.Elements.Length; index++)
        {
            var child = bounds.Elements[index];
            child.Measure(availableSize);
            var desired = child.DesiredSize;
            var itemMinor = horizontal ? desired.Width : desired.Height;
            var itemMajor = horizontal ? desired.Height : desired.Width;
            var count = index - lineStart;
            var remaining = double.IsInfinity(availableMinor)
                ? double.PositiveInfinity
                : availableMinor - lineMinor - (count > 0 ? spacing : 0);
            if (count > 0 && itemMinor > remaining)
            {
                bounds.Lines.Add(new FluentLayoutLine(lineStart, count, lineMinor, lineMajor, spacing));
                major += lineMajor + lineSpacing;
                lineStart = index;
                lineMinor = 0;
                lineMajor = 0;
            }

            var minorStart = lineMinor + (index > lineStart ? spacing : 0);
            bounds.Rects[index] = FluentLayoutGeometry.OrientedRect(minorStart, major, itemMinor, itemMajor, horizontal);
            lineMinor = minorStart + itemMinor;
            lineMajor = Math.Max(lineMajor, itemMajor);
            extentMinor = Math.Max(extentMinor, lineMinor);
        }

        if (bounds.Elements.Length > 0)
        {
            bounds.Lines.Add(new FluentLayoutLine(lineStart, bounds.Elements.Length - lineStart, lineMinor, lineMajor, spacing));
            major += lineMajor;
        }

        bounds.Desired = FluentLayoutGeometry.Oriented(
            double.IsInfinity(availableMinor) ? extentMinor : availableMinor,
            major,
            horizontal);
        return bounds.Desired;
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(FluentNonVirtualizingLayoutContext context, Size finalSize)
    {
        var bounds = Bounds(context);
        var horizontal = Orientation == Orientation.Horizontal;
        var availableMinor = horizontal ? finalSize.Width : finalSize.Height;
        var lineSpacing = FluentLayoutGeometry.NonNegative(LineSpacing);
        var major = 0d;
        foreach (var line in bounds.Lines)
        {
            var (offset, gap) = FluentLayoutGeometry.Align(
                line.Count, availableMinor, line.Minor, line.Spacing, (int)LineAlignment);
            var minor = offset;
            for (var index = line.Start; index < line.Start + line.Count; index++)
            {
                var rect = bounds.Rects[index];
                bounds.Elements[index].Arrange(FluentLayoutGeometry.OrientedRect(
                    minor + (horizontal ? context.ArrangeOffset.X : context.ArrangeOffset.Y),
                    major + (horizontal ? context.ArrangeOffset.Y : context.ArrangeOffset.X),
                    rect.Width,
                    rect.Height,
                    horizontal));
                minor += rect.Width + gap;
            }

            major += line.Major + lineSpacing;
        }

        return FluentLayoutGeometry.Oriented(availableMinor, Math.Max(0, major - lineSpacing), horizontal);
    }

    private FluentLayoutBounds Bounds(FluentLayoutContext context)
    {
        if (context.LayoutState is FluentLayoutBounds bounds)
        {
            return bounds;
        }

        bounds = new FluentLayoutBounds();
        context.SetLayoutState(bounds);
        return bounds;
    }

    private static void OnGeometryChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args) =>
        ((FluentFlowLayout)sender).InvalidateMeasure();
}
