using Jalium.UI;
using Jalium.UI.Controls;

namespace FluentJalium.Controls;

/// <summary>A native panel whose measure and arrange passes are delegated to a <see cref="FluentLayout"/>.</summary>
public class FluentLayoutPanel : Panel
{
    /// <summary>Identifies the <see cref="Layout"/> dependency property.</summary>
    public static readonly DependencyProperty LayoutProperty = DependencyProperty.Register(
        nameof(Layout), typeof(FluentLayout), typeof(FluentLayoutPanel), new PropertyMetadata(null, OnLayoutChanged));

    /// <summary>Identifies the <see cref="Padding"/> dependency property.</summary>
    public static readonly DependencyProperty PaddingProperty = DependencyProperty.Register(
        nameof(Padding), typeof(Thickness), typeof(FluentLayoutPanel), new PropertyMetadata(default(Thickness), OnPaddingChanged));

    private readonly FluentNonVirtualizingLayoutContext _context = new();
    private FluentLayout? _initializedLayout;

    /// <summary>Gets or sets the layout that measures and arranges the children.</summary>
    public FluentLayout? Layout
    {
        get => (FluentLayout?)GetValue(LayoutProperty);
        set => SetValue(LayoutProperty, value);
    }

    /// <summary>Gets or sets the inset around the laid-out children.</summary>
    public Thickness Padding
    {
        get => (Thickness)GetValue(PaddingProperty)!;
        set => SetValue(PaddingProperty, value);
    }

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        SetChildren();
        _context.ArrangeOffset = default;
        var inset = Inset(availableSize);
        var desired = Layout?.Measure(_context, inset.Available) ?? MeasureWithoutLayout(inset.Available);
        return new Size(desired.Width + inset.Total.Width, desired.Height + inset.Total.Height);
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        SetChildren();
        var inset = Inset(finalSize);
        if (Layout is null)
        {
            var rect = new Rect(inset.Left, inset.Top, inset.Available.Width, inset.Available.Height);
            foreach (var child in _context.Children)
            {
                child.Arrange(rect);
            }

            return finalSize;
        }

        _context.ArrangeOffset = new Point(inset.Left, inset.Top);
        var arranged = Layout.Arrange(_context, inset.Available);
        return new Size(arranged.Width + inset.Total.Width, arranged.Height + inset.Total.Height);
    }

    private Size MeasureWithoutLayout(Size availableSize)
    {
        var width = 0d;
        var height = 0d;
        foreach (var child in _context.Children)
        {
            child.Measure(availableSize);
            width = Math.Max(width, child.DesiredSize.Width);
            height = Math.Max(height, child.DesiredSize.Height);
        }

        return new Size(width, height);
    }

    private void SetChildren()
    {
        if (!ReferenceEquals(_initializedLayout, Layout))
        {
            AttachLayout();
        }

        _context.SetChildren(Children.OfType<UIElement>().ToArray());
    }

    private void AttachLayout()
    {
        if (_initializedLayout is not null)
        {
            _initializedLayout.UninitializeForContext(_context);
            _initializedLayout.MeasureInvalidated -= OnLayoutMeasureInvalidated;
            _initializedLayout.ArrangeInvalidated -= OnLayoutArrangeInvalidated;
        }

        _initializedLayout = Layout;
        if (_initializedLayout is not null)
        {
            _initializedLayout.InitializeForContext(_context);
            _initializedLayout.MeasureInvalidated += OnLayoutMeasureInvalidated;
            _initializedLayout.ArrangeInvalidated += OnLayoutArrangeInvalidated;
        }
    }

    private (Size Available, Size Total, double Left, double Top) Inset(Size size)
    {
        var total = new Size(
            Math.Max(0, Padding.Left + Padding.Right),
            Math.Max(0, Padding.Top + Padding.Bottom));
        return (
            new Size(Math.Max(0, size.Width - total.Width), Math.Max(0, size.Height - total.Height)),
            total,
            Math.Max(0, Padding.Left),
            Math.Max(0, Padding.Top));
    }

    private void OnLayoutMeasureInvalidated(object? sender, EventArgs args) => InvalidateMeasure();

    private void OnLayoutArrangeInvalidated(object? sender, EventArgs args) => InvalidateArrange();

    private static void OnLayoutChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var panel = (FluentLayoutPanel)sender;
        panel.AttachLayout();
        panel.InvalidateMeasure();
        panel.InvalidateArrange();
    }

    private static void OnPaddingChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var panel = (FluentLayoutPanel)sender;
        panel.InvalidateMeasure();
        panel.InvalidateArrange();
    }
}
