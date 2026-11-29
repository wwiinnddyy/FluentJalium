using Jalium.UI;
using Jalium.UI.Controls;

namespace FluentJalium.Controls.Navigation;

/// <summary>Identifies the pane shown when the view cannot use a split configuration.</summary>
public enum FluentTwoPaneViewPriority
{
    /// <summary>Shows the first pane.</summary>
    Pane1,

    /// <summary>Shows the second pane.</summary>
    Pane2,
}

/// <summary>Describes the active two-pane configuration.</summary>
public enum FluentTwoPaneViewMode
{
    /// <summary>Only the priority pane is shown.</summary>
    SinglePane,

    /// <summary>The panes are arranged horizontally.</summary>
    Wide,

    /// <summary>The panes are arranged vertically.</summary>
    Tall,
}

/// <summary>Describes the pane order in a wide configuration.</summary>
public enum FluentTwoPaneViewWideModeConfiguration
{
    /// <summary>Keeps the single-pane configuration.</summary>
    SinglePane,

    /// <summary>Places the first pane on the left.</summary>
    LeftRight,

    /// <summary>Places the second pane on the left.</summary>
    RightLeft,
}

/// <summary>Describes the pane order in a tall configuration.</summary>
public enum FluentTwoPaneViewTallModeConfiguration
{
    /// <summary>Keeps the single-pane configuration.</summary>
    SinglePane,

    /// <summary>Places the first pane on top.</summary>
    TopBottom,

    /// <summary>Places the second pane on top.</summary>
    BottomTop,
}

/// <summary>Hosts two panes and chooses a single, wide, or tall arrangement from the available size.</summary>
public class FluentTwoPaneView : Control
{
    private const string DefaultStyleResourceKey = "DefaultTwoPaneViewStyle";
    private Grid? _root;
    private ScrollViewer? _pane1;
    private ScrollViewer? _pane2;
    private Style? _appliedDefaultStyle;
    private ViewMode _currentMode = ViewMode.None;

    /// <summary>Identifies the <see cref="Pane1"/> dependency property.</summary>
    public static readonly DependencyProperty Pane1Property = DependencyProperty.Register(
        nameof(Pane1), typeof(UIElement), typeof(FluentTwoPaneView), new PropertyMetadata(null, OnGeometryChanged));

    /// <summary>Identifies the <see cref="Pane2"/> dependency property.</summary>
    public static readonly DependencyProperty Pane2Property = DependencyProperty.Register(
        nameof(Pane2), typeof(UIElement), typeof(FluentTwoPaneView), new PropertyMetadata(null, OnGeometryChanged));

    /// <summary>Identifies the <see cref="Pane1Length"/> dependency property.</summary>
    public static readonly DependencyProperty Pane1LengthProperty = DependencyProperty.Register(
        nameof(Pane1Length), typeof(GridLength), typeof(FluentTwoPaneView),
        new PropertyMetadata(new GridLength(1, GridUnitType.Auto), OnGeometryChanged));

    /// <summary>Identifies the <see cref="Pane2Length"/> dependency property.</summary>
    public static readonly DependencyProperty Pane2LengthProperty = DependencyProperty.Register(
        nameof(Pane2Length), typeof(GridLength), typeof(FluentTwoPaneView),
        new PropertyMetadata(new GridLength(1, GridUnitType.Star), OnGeometryChanged));

    /// <summary>Identifies the <see cref="PanePriority"/> dependency property.</summary>
    public static readonly DependencyProperty PanePriorityProperty = DependencyProperty.Register(
        nameof(PanePriority), typeof(FluentTwoPaneViewPriority), typeof(FluentTwoPaneView),
        new PropertyMetadata(FluentTwoPaneViewPriority.Pane1, OnGeometryChanged));

    private static readonly DependencyPropertyKey ModePropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(Mode), typeof(FluentTwoPaneViewMode), typeof(FluentTwoPaneView),
        new PropertyMetadata(FluentTwoPaneViewMode.SinglePane));

    /// <summary>Identifies the <see cref="Mode"/> dependency property.</summary>
    public static readonly DependencyProperty ModeProperty = ModePropertyKey.DependencyProperty;

    /// <summary>Identifies the <see cref="WideModeConfiguration"/> dependency property.</summary>
    public static readonly DependencyProperty WideModeConfigurationProperty = DependencyProperty.Register(
        nameof(WideModeConfiguration), typeof(FluentTwoPaneViewWideModeConfiguration), typeof(FluentTwoPaneView),
        new PropertyMetadata(FluentTwoPaneViewWideModeConfiguration.LeftRight, OnGeometryChanged));

    /// <summary>Identifies the <see cref="TallModeConfiguration"/> dependency property.</summary>
    public static readonly DependencyProperty TallModeConfigurationProperty = DependencyProperty.Register(
        nameof(TallModeConfiguration), typeof(FluentTwoPaneViewTallModeConfiguration), typeof(FluentTwoPaneView),
        new PropertyMetadata(FluentTwoPaneViewTallModeConfiguration.TopBottom, OnGeometryChanged));

    /// <summary>Identifies the <see cref="MinWideModeWidth"/> dependency property.</summary>
    public static readonly DependencyProperty MinWideModeWidthProperty = DependencyProperty.Register(
        nameof(MinWideModeWidth), typeof(double), typeof(FluentTwoPaneView),
        new PropertyMetadata(641d, OnGeometryChanged, static (_, value) => Math.Max(0, (double)value!)));

    /// <summary>Identifies the <see cref="MinTallModeHeight"/> dependency property.</summary>
    public static readonly DependencyProperty MinTallModeHeightProperty = DependencyProperty.Register(
        nameof(MinTallModeHeight), typeof(double), typeof(FluentTwoPaneView),
        new PropertyMetadata(641d, OnGeometryChanged, static (_, value) => Math.Max(0, (double)value!)));

    /// <summary>Creates a two-pane view and applies its named style when available.</summary>
    public FluentTwoPaneView()
    {
        SizeChanged += OnSizeChanged;
        ApplyDefaultStyle();
        Loaded += (_, _) => ApplyDefaultStyle();
    }

    /// <summary>Raised when <see cref="Mode"/> changes.</summary>
    public event EventHandler? ModeChanged;

    /// <summary>Gets or sets the first pane content.</summary>
    public UIElement? Pane1
    {
        get => (UIElement?)GetValue(Pane1Property);
        set => SetValue(Pane1Property, value);
    }

    /// <summary>Gets or sets the second pane content.</summary>
    public UIElement? Pane2
    {
        get => (UIElement?)GetValue(Pane2Property);
        set => SetValue(Pane2Property, value);
    }

    /// <summary>Gets or sets the first pane's grid length.</summary>
    public GridLength Pane1Length
    {
        get => (GridLength)GetValue(Pane1LengthProperty)!;
        set => SetValue(Pane1LengthProperty, value);
    }

    /// <summary>Gets or sets the second pane's grid length.</summary>
    public GridLength Pane2Length
    {
        get => (GridLength)GetValue(Pane2LengthProperty)!;
        set => SetValue(Pane2LengthProperty, value);
    }

    /// <summary>Gets or sets the pane shown in single-pane mode.</summary>
    public FluentTwoPaneViewPriority PanePriority
    {
        get => (FluentTwoPaneViewPriority)GetValue(PanePriorityProperty)!;
        set => SetValue(PanePriorityProperty, value);
    }

    /// <summary>Gets the active arrangement.</summary>
    public FluentTwoPaneViewMode Mode => (FluentTwoPaneViewMode)GetValue(ModeProperty)!;

    /// <summary>Gets or sets the wide-mode pane order.</summary>
    public FluentTwoPaneViewWideModeConfiguration WideModeConfiguration
    {
        get => (FluentTwoPaneViewWideModeConfiguration)GetValue(WideModeConfigurationProperty)!;
        set => SetValue(WideModeConfigurationProperty, value);
    }

    /// <summary>Gets or sets the tall-mode pane order.</summary>
    public FluentTwoPaneViewTallModeConfiguration TallModeConfiguration
    {
        get => (FluentTwoPaneViewTallModeConfiguration)GetValue(TallModeConfigurationProperty)!;
        set => SetValue(TallModeConfigurationProperty, value);
    }

    /// <summary>Gets or sets the exclusive lower bound for wide mode.</summary>
    public double MinWideModeWidth
    {
        get => (double)GetValue(MinWideModeWidthProperty)!;
        set => SetValue(MinWideModeWidthProperty, value);
    }

    /// <summary>Gets or sets the exclusive lower bound for tall mode.</summary>
    public double MinTallModeHeight
    {
        get => (double)GetValue(MinTallModeHeightProperty)!;
        set => SetValue(MinTallModeHeightProperty, value);
    }

    /// <inheritdoc/>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _root = GetTemplateChild("PART_RootGrid") as Grid;
        _pane1 = GetTemplateChild("PART_Pane1ScrollViewer") as ScrollViewer;
        _pane2 = GetTemplateChild("PART_Pane2ScrollViewer") as ScrollViewer;
        UpdateMode();
    }

    private void OnSizeChanged(object sender, SizeChangedEventArgs args) => UpdateMode();

    private void UpdateMode()
    {
        if (_root is null || _pane1 is null || _pane2 is null)
        {
            return;
        }

        _pane1!.Content = Pane1;
        _pane2!.Content = Pane2;
        var mode = PanePriority == FluentTwoPaneViewPriority.Pane1 ? ViewMode.Pane1Only : ViewMode.Pane2Only;
        if (ActualWidth > MinWideModeWidth && WideModeConfiguration != FluentTwoPaneViewWideModeConfiguration.SinglePane)
        {
            mode = WideModeConfiguration == FluentTwoPaneViewWideModeConfiguration.LeftRight
                ? ViewMode.LeftRight
                : ViewMode.RightLeft;
        }
        else if (ActualHeight > MinTallModeHeight && TallModeConfiguration != FluentTwoPaneViewTallModeConfiguration.SinglePane)
        {
            mode = TallModeConfiguration == FluentTwoPaneViewTallModeConfiguration.TopBottom
                ? ViewMode.TopBottom
                : ViewMode.BottomTop;
        }

        UpdateRowsColumns(mode);
        if (mode == _currentMode)
        {
            return;
        }

        _currentMode = mode;
        var publicMode = mode is ViewMode.LeftRight or ViewMode.RightLeft
            ? FluentTwoPaneViewMode.Wide
            : mode is ViewMode.TopBottom or ViewMode.BottomTop
                ? FluentTwoPaneViewMode.Tall
                : FluentTwoPaneViewMode.SinglePane;
        if (publicMode == Mode)
        {
            return;
        }

        SetValue(ModePropertyKey, publicMode);
        ModeChanged?.Invoke(this, EventArgs.Empty);
    }

    private void UpdateRowsColumns(ViewMode mode)
    {
        var columns = _root!.ColumnDefinitions;
        var rows = _root.RowDefinitions;
        var columnLeft = columns[0];
        var columnMiddle = columns[1];
        var columnRight = columns[2];
        var rowTop = rows[0];
        var rowMiddle = rows[1];
        var rowBottom = rows[2];
        var pane1 = _pane1!;
        var pane2 = _pane2!;
        columnMiddle.Width = new GridLength(0);
        rowMiddle.Height = new GridLength(0);

        switch (mode)
        {
            case ViewMode.LeftRight:
            case ViewMode.RightLeft:
                var first = mode == ViewMode.LeftRight;
                columnLeft.Width = first ? Pane1Length : Pane2Length;
                columnRight.Width = first ? Pane2Length : Pane1Length;
                rowTop.Height = new GridLength(1, GridUnitType.Star);
                Place(pane1, first ? 0 : 2, 0);
                Place(pane2, first ? 2 : 0, 0);
                break;
            case ViewMode.TopBottom:
            case ViewMode.BottomTop:
                var top = mode == ViewMode.TopBottom;
                columnLeft.Width = new GridLength(1, GridUnitType.Star);
                rowTop.Height = top ? Pane1Length : Pane2Length;
                rowBottom.Height = top ? Pane2Length : Pane1Length;
                Place(pane1, 0, top ? 0 : 2);
                Place(pane2, 0, top ? 2 : 0);
                break;
            default:
                columnLeft.Width = new GridLength(1, GridUnitType.Star);
                rowTop.Height = new GridLength(1, GridUnitType.Star);
                Place(pane1, 0, 0);
                Place(pane2, 0, 0);
                pane1.Visibility = PanePriority == FluentTwoPaneViewPriority.Pane1
                    ? Visibility.Visible
                    : Visibility.Collapsed;
                pane2.Visibility = PanePriority == FluentTwoPaneViewPriority.Pane2
                    ? Visibility.Visible
                    : Visibility.Collapsed;
                break;
        }

        _root!.InvalidateMeasure();
        _root.InvalidateArrange();
    }

    private static void Place(ScrollViewer pane, int column, int row)
    {
        Grid.SetColumn(pane, column);
        Grid.SetRow(pane, row);
        pane.Visibility = Visibility.Visible;
    }

    private static void OnGeometryChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var view = (FluentTwoPaneView)sender;
        view.UpdateMode();
        view.InvalidateMeasure();
    }

    private void ApplyDefaultStyle()
    {
        if ((Style is not null || _appliedDefaultStyle is not null) &&
            !ReferenceEquals(Style, _appliedDefaultStyle))
        {
            return;
        }

        if (_appliedDefaultStyle is null &&
            !ReferenceEquals(ReadLocalValue(StyleProperty), DependencyProperty.UnsetValue))
        {
            return;
        }

        if (TryFindResource(DefaultStyleResourceKey) is Style style)
        {
            _appliedDefaultStyle = style;
            SetCurrentValue(StyleProperty, style);
        }
    }

    private enum ViewMode
    {
        None,
        Pane1Only,
        Pane2Only,
        LeftRight,
        RightLeft,
        TopBottom,
        BottomTop,
    }
}
