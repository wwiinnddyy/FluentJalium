using Jalium.UI;
using Jalium.UI.Automation;
using Jalium.UI.Controls;
using Jalium.UI.Input;
using Jalium.UI.Media;

namespace FluentJalium.Controls.Navigation;

/// <summary>Describes how an open or compact SplitView pane occupies space.</summary>
public enum FluentSplitViewDisplayMode
{
    /// <summary>The pane overlays content while open and takes no space while closed.</summary>
    Overlay = 0,

    /// <summary>The pane reserves its open width and takes no space while closed.</summary>
    Inline = 1,

    /// <summary>The pane overlays content while open and reserves its compact width while closed.</summary>
    CompactOverlay = 2,

    /// <summary>The pane reserves its open width while open and its compact width while closed.</summary>
    CompactInline = 3,
}

/// <summary>Identifies the side on which a SplitView pane appears.</summary>
public enum FluentSplitViewPanePlacement
{
    /// <summary>Places the pane on the left.</summary>
    Left = 0,

    /// <summary>Places the pane on the right.</summary>
    Right = 1,
}

/// <summary>
/// Hosts a pane and content with WinUI SplitView's four display modes. The runtime has no native
/// SplitView, so geometry is owned here and <c>Styles/SplitView.jalxaml</c> supplies only native parts.
/// </summary>
public class FluentSplitView : ContentControl
{
    private const string DefaultStyleResourceKey = "DefaultSplitViewStyle";
    private const double DefaultOpenPaneLength = 320d;
    private const double DefaultCompactPaneLength = 48d;

    public static readonly DependencyProperty PaneProperty = DependencyProperty.Register(
        nameof(Pane), typeof(UIElement), typeof(FluentSplitView), new PropertyMetadata(null, OnPaneChanged));

    public static readonly DependencyProperty IsPaneOpenProperty = DependencyProperty.Register(
        nameof(IsPaneOpen), typeof(bool), typeof(FluentSplitView),
        new PropertyMetadata(false, OnIsPaneOpenChanged));

    public static readonly DependencyProperty OpenPaneLengthProperty = DependencyProperty.Register(
        nameof(OpenPaneLength), typeof(double), typeof(FluentSplitView),
        new PropertyMetadata(DefaultOpenPaneLength, OnGeometryChanged), static value => IsOpenPaneLength(value));

    public static readonly DependencyProperty CompactPaneLengthProperty = DependencyProperty.Register(
        nameof(CompactPaneLength), typeof(double), typeof(FluentSplitView),
        new PropertyMetadata(DefaultCompactPaneLength, OnGeometryChanged), static value => IsFiniteLength(value));

    public static readonly DependencyProperty PanePlacementProperty = DependencyProperty.Register(
        nameof(PanePlacement), typeof(FluentSplitViewPanePlacement), typeof(FluentSplitView),
        new PropertyMetadata(FluentSplitViewPanePlacement.Left, OnGeometryChanged),
        static value => IsPanePlacement(value));

    public static readonly DependencyProperty DisplayModeProperty = DependencyProperty.Register(
        nameof(DisplayMode), typeof(FluentSplitViewDisplayMode), typeof(FluentSplitView),
        new PropertyMetadata(FluentSplitViewDisplayMode.CompactInline, OnDisplayModeChanged),
        static value => IsDisplayMode(value));

    public static readonly DependencyProperty PaneBackgroundProperty = DependencyProperty.Register(
        nameof(PaneBackground), typeof(Brush), typeof(FluentSplitView), new PropertyMetadata(null));

    private Grid? _root;
    private Border? _paneRoot;
    private ContentPresenter? _panePresenter;
    private Grid? _contentRoot;
    private Button? _closeButton;
    private Button? _lightDismissButton;
    private Border? _paneBorder;
    private Style? _appliedDefaultStyle;
    private double _measuredPaneLength;
    private WeakReference<DependencyObject>? _previousFocus;
    private UIElement? _logicalPane;
    private UIElement? _desiredPane;
    private bool _publishingPane;

    /// <summary>Occurs immediately when <see cref="IsPaneOpen"/> changes from false to true.</summary>
    public event EventHandler? PaneOpening;

    /// <summary>Occurs immediately when <see cref="IsPaneOpen"/> changes from true to false.</summary>
    public event EventHandler? PaneClosed;

    public FluentSplitView()
    {
        UseTemplateContentManagement();
        DefaultStyleKey = typeof(FluentSplitView);
        ApplyDefaultStyle();

        PreviewKeyDown += OnPreviewKeyDown;
        SizeChanged += OnSizeChanged;
        Loaded += (_, _) => ApplyDefaultStyle();
    }

    /// <summary>Gets or sets the UIElement shown in the pane.</summary>
    public UIElement? Pane
    {
        get => GetValue(PaneProperty) as UIElement;
        set => SetValue(PaneProperty, value);
    }

    /// <summary>Gets or sets whether the pane is open.</summary>
    public bool IsPaneOpen
    {
        get => (bool)GetValue(IsPaneOpenProperty)!;
        set => SetValue(IsPaneOpenProperty, value);
    }

    /// <summary>Gets or sets the open pane width. NaN measures the pane content to determine its width.</summary>
    public double OpenPaneLength
    {
        get => (double)GetValue(OpenPaneLengthProperty)!;
        set => SetValue(OpenPaneLengthProperty, value);
    }

    /// <summary>Gets or sets the width reserved by a closed compact pane.</summary>
    public double CompactPaneLength
    {
        get => (double)GetValue(CompactPaneLengthProperty)!;
        set => SetValue(CompactPaneLengthProperty, value);
    }

    /// <summary>
    /// Gets or sets <see cref="OpenPaneLength"/>. This is an Astra convenience alias; WinUI has no
    /// PaneLength dependency property.
    /// </summary>
    public double PaneLength
    {
        get => OpenPaneLength;
        set => OpenPaneLength = value;
    }

    /// <summary>Gets or sets the side on which the pane appears.</summary>
    public FluentSplitViewPanePlacement PanePlacement
    {
        get => (FluentSplitViewPanePlacement)GetValue(PanePlacementProperty)!;
        set => SetValue(PanePlacementProperty, value);
    }

    /// <summary>Gets or sets the pane display mode.</summary>
    public FluentSplitViewDisplayMode DisplayMode
    {
        get => (FluentSplitViewDisplayMode)GetValue(DisplayModeProperty)!;
        set => SetValue(DisplayModeProperty, value);
    }

    /// <summary>Gets or sets the pane background. The default style supplies the theme surface.</summary>
    public Brush? PaneBackground
    {
        get => GetValue(PaneBackgroundProperty) as Brush;
        set => SetValue(PaneBackgroundProperty, value);
    }

    public override void OnApplyTemplate()
    {
        ReleaseTemplateParts();
        base.OnApplyTemplate();

        _root = GetTemplateChild("PART_RootGrid") as Grid;
        _paneRoot = GetTemplateChild("PART_PaneRoot") as Border;
        _panePresenter = GetTemplateChild("PART_PanePresenter") as ContentPresenter;
        _contentRoot = GetTemplateChild("PART_ContentRoot") as Grid;
        _closeButton = GetTemplateChild("PART_CloseButton") as Button;
        _lightDismissButton = GetTemplateChild("PART_LightDismissButton") as Button;
        _paneBorder = GetTemplateChild("PART_PaneBorder") as Border;

        if (_panePresenter is not null)
        {
            _panePresenter.Content = Pane;
            if (!ReferenceEquals(Pane, _logicalPane))
            {
                _panePresenter.Content = _logicalPane;
            }
        }

        if (_closeButton is not null)
        {
            AutomationProperties.SetName(_closeButton, "Close pane");
            _closeButton.Click += OnCloseButtonClick;
        }

        if (_lightDismissButton is not null)
        {
            AutomationProperties.SetName(_lightDismissButton, "Light dismiss");
            _lightDismissButton.Click += OnLightDismissClick;
        }

        UpdatePaneGeometry();
        if (IsPaneOpen && IsLightDismissible)
        {
            FocusPane();
        }
    }

    protected override void OnTemplateChanged(ControlTemplate oldTemplate, ControlTemplate newTemplate)
    {
        RestoreFocus();
        ReleaseTemplateParts();
        base.OnTemplateChanged(oldTemplate, newTemplate);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        if (double.IsNaN(OpenPaneLength))
        {
            if (Pane is { } pane)
            {
                pane.Measure(availableSize);
                _measuredPaneLength = double.IsFinite(pane.DesiredSize.Width)
                    ? Math.Max(0, pane.DesiredSize.Width)
                    : 0;
            }
            else
            {
                _measuredPaneLength = 0;
            }
        }

        UpdatePaneGeometry();
        return base.MeasureOverride(availableSize);
    }

    private static void OnPaneChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var view = (FluentSplitView)sender;
        if (view._publishingPane)
        {
            view._desiredPane = args.NewValue as UIElement;
            return;
        }

        view.PublishPane(args.NewValue as UIElement);
        view._measuredPaneLength = 0;
        view.UpdatePaneGeometry();
        view.InvalidateMeasure();
    }

    private void PublishPane(UIElement? pane)
    {
        if (!CanOwnPane(pane))
        {
            SetCurrentValue(PaneProperty, _logicalPane);
            return;
        }

        if (ReferenceEquals(_logicalPane, pane))
        {
            UpdatePanePresenter();
            return;
        }

        _publishingPane = true;
        _desiredPane = pane;
        try
        {
            if (_logicalPane is { } previous)
            {
                _logicalPane = null;
                RemoveLogicalChild(previous);
            }

            if (ReferenceEquals(_desiredPane, pane) && pane is not null)
            {
                _logicalPane = pane;
                AddLogicalChild(pane);
            }
        }
        finally
        {
            _publishingPane = false;
            var desired = _desiredPane;
            _desiredPane = null;
            if (!ReferenceEquals(desired, _logicalPane) || !ReferenceEquals(desired, Pane))
            {
                PublishPane(desired);
            }
        }

        UpdatePanePresenter();
    }

    private bool CanOwnPane(UIElement? pane)
    {
        if (pane is null) return true;
        if (ReferenceEquals(pane, this)) return false;
        var parent = LogicalTreeHelper.GetParent(pane);
        if (parent is null || ReferenceEquals(parent, this)) return true;

        // A pane that is still leaving our own presenter has no logical parent yet; its visual parent is a
        // transient implementation detail, not evidence that another host owns it.
        return ReferenceEquals(parent, _panePresenter) && ReferenceEquals(_panePresenter.Content, pane);
    }

    private void UpdatePanePresenter()
    {
        if (_panePresenter is null) return;
        _panePresenter.Content = _logicalPane;
        if (!ReferenceEquals(_logicalPane, Pane))
        {
            _panePresenter.Content = _logicalPane;
        }
    }

    private static void OnIsPaneOpenChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var view = (FluentSplitView)sender;
        view.UpdatePaneGeometry();
        view.InvalidateMeasure();

        if (args.NewValue is true)
        {
            view.PaneOpening?.Invoke(view, EventArgs.Empty);
            if (view.IsLightDismissible)
            {
                view.FocusPane();
            }
        }
        else
        {
            view.RestoreFocus();
            view.PaneClosed?.Invoke(view, EventArgs.Empty);
        }
    }

    private static void OnGeometryChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var view = (FluentSplitView)sender;
        view.UpdatePaneGeometry();
        view.InvalidateMeasure();
    }

    private static void OnDisplayModeChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var view = (FluentSplitView)sender;
        var wasLightDismissible = IsLightDismissMode((FluentSplitViewDisplayMode)args.OldValue!);
        view.UpdatePaneGeometry();
        view.InvalidateMeasure();

        if (view.IsPaneOpen && view.IsLightDismissible && !wasLightDismissible)
        {
            view.FocusPane();
        }
        else if (!view.IsLightDismissible)
        {
            view.RestoreFocus();
        }
    }

    private void UpdatePaneGeometry()
    {
        var compact = IsCompactMode;
        var overlay = IsOverlayMode;
        var paneWidth = IsPaneOpen ? EffectiveOpenPaneLength : CompactPaneLength;
        var paneVisible = IsPaneOpen || compact;
        var right = PanePlacement == FluentSplitViewPanePlacement.Right;

        if (_paneRoot is not null)
        {
            _paneRoot.Width = paneWidth;
            _paneRoot.Visibility = paneVisible ? Visibility.Visible : Visibility.Collapsed;
            _paneRoot.HorizontalAlignment = right ? HorizontalAlignment.Right : HorizontalAlignment.Left;
        }

        // CompactOverlay keeps only the compact slot reserved while the expanded pane overlays content.
        var reservedWidth = IsPaneOpen
            ? overlay ? (compact ? CompactPaneLength : 0) : paneWidth
            : compact ? CompactPaneLength : 0;

        if (_root?.ColumnDefinitions.Count >= 2)
        {
            var paneColumn = new GridLength(reservedWidth);
            var contentColumn = new GridLength(1, GridUnitType.Star);
            _root.ColumnDefinitions[0].Width = right ? contentColumn : paneColumn;
            _root.ColumnDefinitions[1].Width = right ? paneColumn : contentColumn;
        }

        if (_contentRoot is not null)
        {
            var reservesContentColumn = reservedWidth > 0;
            Grid.SetColumn(_contentRoot, reservesContentColumn ? (right ? 0 : 1) : 0);
            Grid.SetColumnSpan(_contentRoot, reservesContentColumn ? 1 : 2);
        }

        var showOpenAffordances = IsPaneOpen && paneWidth > 0;
        if (_closeButton is not null)
        {
            _closeButton.Visibility = showOpenAffordances ? Visibility.Visible : Visibility.Collapsed;
        }

        if (_paneBorder is not null)
        {
            _paneBorder.Visibility = showOpenAffordances ? Visibility.Visible : Visibility.Collapsed;
            _paneBorder.HorizontalAlignment = right ? HorizontalAlignment.Left : HorizontalAlignment.Right;
        }

        if (_lightDismissButton is not null)
        {
            _lightDismissButton.Visibility = CanLightDismiss() ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    private double EffectiveOpenPaneLength => double.IsNaN(OpenPaneLength)
        ? Math.Max(0, _measuredPaneLength)
        : OpenPaneLength;

    private bool IsCompactMode => DisplayMode is FluentSplitViewDisplayMode.CompactInline
        or FluentSplitViewDisplayMode.CompactOverlay;

    private bool IsOverlayMode => DisplayMode is FluentSplitViewDisplayMode.Overlay
        or FluentSplitViewDisplayMode.CompactOverlay;

    private bool IsLightDismissible => IsOverlayMode;

    private bool CanLightDismiss() => IsPaneOpen && IsLightDismissible;

    private static bool IsLightDismissMode(FluentSplitViewDisplayMode mode) =>
        mode is FluentSplitViewDisplayMode.Overlay or FluentSplitViewDisplayMode.CompactOverlay;

    private void OnCloseButtonClick(object sender, RoutedEventArgs args)
    {
        if (IsPaneOpen)
        {
            SetCurrentValue(IsPaneOpenProperty, false);
        }
    }

    private void OnLightDismissClick(object sender, RoutedEventArgs args)
    {
        if (CanLightDismiss())
        {
            SetCurrentValue(IsPaneOpenProperty, false);
        }
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs args)
    {
        if (args.Handled || !IsEnabled || args.Key != Key.Escape || !CanLightDismiss())
        {
            return;
        }

        SetCurrentValue(IsPaneOpenProperty, false);
        args.Handled = true;
    }

    private void OnSizeChanged(object sender, SizeChangedEventArgs args)
    {
        if ((args.PreviousSize.Width != 0 || args.PreviousSize.Height != 0) && CanLightDismiss())
        {
            SetCurrentValue(IsPaneOpenProperty, false);
        }
    }

    private void FocusPane()
    {
        if (_previousFocus is null && FocusManager.GetFocusedElement(this) is DependencyObject focused &&
            !ReferenceEquals(focused, this) && !ReferenceEquals(focused, _paneRoot))
        {
            _previousFocus = new WeakReference<DependencyObject>(focused);
        }

        _paneRoot?.Focus();
    }

    private void RestoreFocus()
    {
        if (_previousFocus is null)
        {
            if (_paneRoot?.IsFocused == true)
            {
                Keyboard.ClearFocus();
            }
            return;
        }

        var previous = _previousFocus;
        _previousFocus = null;
        if (previous.TryGetTarget(out var target) &&
            target is UIElement { IsVisible: true, IsEnabled: true, Focusable: true } element)
        {
            element.Focus();
        }
        else if (_paneRoot?.IsFocused == true)
        {
            Keyboard.ClearFocus();
        }
    }

    private void ReleaseTemplateParts()
    {
        if (_closeButton is not null)
        {
            _closeButton.Click -= OnCloseButtonClick;
        }

        if (_lightDismissButton is not null)
        {
            _lightDismissButton.Click -= OnLightDismissClick;
        }

        _root = null;
        _paneRoot = null;
        _panePresenter = null;
        _contentRoot = null;
        _closeButton = null;
        _lightDismissButton = null;
        _paneBorder = null;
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

    private static bool IsOpenPaneLength(object? value) =>
        value is double length && (double.IsNaN(length) || IsFiniteLength(value));

    private static bool IsFiniteLength(object? value) =>
        value is double length && double.IsFinite(length) && length >= 0;

    private static bool IsPanePlacement(object? value) =>
        value is FluentSplitViewPanePlacement placement &&
        placement is FluentSplitViewPanePlacement.Left or FluentSplitViewPanePlacement.Right;

    private static bool IsDisplayMode(object? value) =>
        value is FluentSplitViewDisplayMode mode &&
        mode is FluentSplitViewDisplayMode.Overlay or FluentSplitViewDisplayMode.Inline
            or FluentSplitViewDisplayMode.CompactOverlay or FluentSplitViewDisplayMode.CompactInline;
}
