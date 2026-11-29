using Jalium.UI;
using Jalium.UI.Controls;

namespace FluentJalium.Controls;

/// <summary>Stacks every child in one line.</summary>
public class FluentStackLayout : FluentNonVirtualizingLayout
{
    /// <summary>Identifies the <see cref="Orientation"/> dependency property.</summary>
    public static readonly DependencyProperty OrientationProperty = DependencyProperty.Register(
        nameof(Orientation), typeof(Orientation), typeof(FluentStackLayout),
        new PropertyMetadata(Orientation.Vertical, OnGeometryChanged));

    /// <summary>Identifies the <see cref="Spacing"/> dependency property.</summary>
    public static readonly DependencyProperty SpacingProperty = DependencyProperty.Register(
        nameof(Spacing), typeof(double), typeof(FluentStackLayout), new PropertyMetadata(0d, OnGeometryChanged));

    /// <summary>Gets or sets the stacking direction.</summary>
    public Orientation Orientation
    {
        get => (Orientation)GetValue(OrientationProperty)!;
        set => SetValue(OrientationProperty, value);
    }

    /// <summary>Gets or sets the gap between adjacent children.</summary>
    public double Spacing
    {
        get => (double)GetValue(SpacingProperty)!;
        set => SetValue(SpacingProperty, value);
    }

    /// <inheritdoc/>
    protected override Size MeasureOverride(FluentNonVirtualizingLayoutContext context, Size availableSize)
    {
        var bounds = Bounds(context);
        bounds.Reset(context.Children);
        var spacing = FluentLayoutGeometry.NonNegative(Spacing);
        if (Orientation == Orientation.Horizontal)
        {
            var major = 0d;
            var minor = 0d;
            for (var index = 0; index < bounds.Elements.Length; index++)
            {
                var child = bounds.Elements[index];
                child.Measure(availableSize);
                bounds.Rects[index] = new Rect(major, 0, child.DesiredSize.Width, child.DesiredSize.Height);
                major += child.DesiredSize.Width + (index + 1 < bounds.Elements.Length ? spacing : 0);
                minor = Math.Max(minor, child.DesiredSize.Height);
            }

            bounds.Desired = new Size(major, double.IsInfinity(availableSize.Height) ? minor : availableSize.Height);
        }
        else
        {
            var major = 0d;
            var minor = 0d;
            for (var index = 0; index < bounds.Elements.Length; index++)
            {
                var child = bounds.Elements[index];
                child.Measure(availableSize);
                bounds.Rects[index] = new Rect(0, major, child.DesiredSize.Width, child.DesiredSize.Height);
                major += child.DesiredSize.Height + (index + 1 < bounds.Elements.Length ? spacing : 0);
                minor = Math.Max(minor, child.DesiredSize.Width);
            }

            bounds.Desired = new Size(double.IsInfinity(availableSize.Width) ? minor : availableSize.Width, major);
        }

        return bounds.Desired;
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(FluentNonVirtualizingLayoutContext context, Size finalSize)
    {
        var bounds = Bounds(context);
        if (Orientation == Orientation.Horizontal)
        {
            var infiniteHeight = double.IsInfinity(finalSize.Height);
            for (var index = 0; index < bounds.Elements.Length; index++)
            {
                var rect = bounds.Rects[index];
                bounds.Elements[index].Arrange(new Rect(
                    rect.X + context.ArrangeOffset.X,
                    context.ArrangeOffset.Y,
                    rect.Width,
                    infiniteHeight ? rect.Height : Math.Max(finalSize.Height, rect.Height)));
            }
        }
        else
        {
            var infiniteWidth = double.IsInfinity(finalSize.Width);
            for (var index = 0; index < bounds.Elements.Length; index++)
            {
                var rect = bounds.Rects[index];
                bounds.Elements[index].Arrange(new Rect(
                    context.ArrangeOffset.X,
                    rect.Y + context.ArrangeOffset.Y,
                    infiniteWidth ? rect.Width : Math.Max(finalSize.Width, rect.Width),
                    rect.Height));
            }
        }

        return finalSize;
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
        ((FluentStackLayout)sender).InvalidateMeasure();
}
