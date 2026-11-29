using System.Collections.ObjectModel;
using System.Collections.Specialized;
using Jalium.UI;
using Jalium.UI.Controls;
using Jalium.UI.Controls.Primitives;
using Jalium.UI.Input;

namespace FluentJalium.Controls.Navigation;

/// <summary>
/// A non-virtualizing vertical scroll bar with offset annotations and a pointer-driven detail label.
/// </summary>
/// <remarks>
/// <para>
/// This is the Astra foundation for WinUI's <c>AnnotatedScrollBar</c>. Jalium.UI 26.11.0 has no corresponding
/// control or <c>IScrollController</c>, so the native <see cref="RangeBase"/> supplies value coercion and change
/// notifications while this type supplies annotation layout, input, and the host bridge methods
/// <see cref="SetValues"/> and <see cref="SetIsScrollable"/>.
/// </para>
/// <para>
/// The default style deliberately remains outside the tab order, as upstream does. Keyboard operation is an
/// Astra adaptation and works when the control is focused programmatically or an application opts it into tab
/// navigation. Mouse, touch, and pen use the native capture API for their device because this runtime has no
/// generic pointer-capture API.
/// </para>
/// </remarks>
public class FluentAnnotatedScrollBar : RangeBase
{
    private const string DefaultStyleResourceKey = "DefaultAnnotatedScrollBarStyle";
    private const double DefaultViewportToSmallChangeRatio = 8;
    private const double TouchToolTipOffset = 22;
    private const uint MousePointerId = 1;

    /// <summary>Identifies the <see cref="Labels"/> dependency property.</summary>
    public static readonly DependencyProperty LabelsProperty = DependencyProperty.Register(
        nameof(Labels), typeof(IList<FluentAnnotatedScrollBarLabel>), typeof(FluentAnnotatedScrollBar),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsArrange, OnLabelsChanged));

    /// <summary>Identifies the <see cref="LabelTemplate"/> dependency property.</summary>
    public static readonly DependencyProperty LabelTemplateProperty = DependencyProperty.Register(
        nameof(LabelTemplate), typeof(DataTemplate), typeof(FluentAnnotatedScrollBar),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsArrange, OnLabelTemplateChanged));

    /// <summary>Identifies the <see cref="DetailLabelTemplate"/> dependency property.</summary>
    public static readonly DependencyProperty DetailLabelTemplateProperty = DependencyProperty.Register(
        nameof(DetailLabelTemplate), typeof(DataTemplate), typeof(FluentAnnotatedScrollBar),
        new PropertyMetadata(null, OnDetailLabelTemplateChanged));

    /// <summary>Identifies the <see cref="ViewportSize"/> dependency property.</summary>
    public static readonly DependencyProperty ViewportSizeProperty = DependencyProperty.Register(
        nameof(ViewportSize), typeof(double), typeof(FluentAnnotatedScrollBar),
        new FrameworkPropertyMetadata(0d, FrameworkPropertyMetadataOptions.AffectsArrange, OnViewportSizeChanged, null),
        IsValidViewportSize);

    private readonly ObservableCollection<FluentAnnotatedScrollBarLabel> _defaultLabels = [];
    private readonly List<double> _labelSizes = [];
    private Style? _appliedDefaultStyle;
    private Grid? _verticalGrid;
    private Grid? _labelsGrid;
    private Border? _verticalThumb;
    private Border? _verticalThumbGhost;
    private Border? _tooltipRail;
    private ContentPresenter? _tooltipContentPresenter;
    private ToolTip? _detailLabelToolTip;
    private RepeatButton? _incrementButton;
    private RepeatButton? _decrementButton;
    private DataTemplate? _defaultDetailLabelTemplate;
    private double _scrollOffsetToLabelOffsetFactor;
    private double _lastHoverOffset = double.NaN;
    private PointerDeviceType? _activeDevice;
    private uint _activePointerId;
    private bool _isScrollable;

    /// <summary>Creates an annotated scroll bar with upstream's empty range and small-change defaults.</summary>
    public FluentAnnotatedScrollBar()
    {
        DefaultStyleKey = typeof(FluentAnnotatedScrollBar);
        SetValue(LabelsProperty, _defaultLabels);
        SetCurrentValue(MaximumProperty, 0d);
        SetCurrentValue(SmallChangeProperty, 0d);

        PreviewMouseLeftButtonDown += OnMouseDown;
        PreviewMouseMove += OnMouseMove;
        PreviewMouseLeftButtonUp += OnMouseUp;
        LostMouseCapture += OnLostMouseCapture;
        PreviewTouchDown += OnTouchDown;
        PreviewTouchMove += OnTouchMove;
        PreviewTouchUp += OnTouchUp;
        LostTouchCapture += OnLostTouchCapture;
        PreviewPointerDown += OnPointerDown;
        PreviewPointerMove += OnPointerMove;
        PreviewPointerUp += OnPointerUp;
        PreviewPointerCancel += OnPointerCancel;
        LostStylusCapture += OnLostStylusCapture;
        PreviewKeyDown += OnKeyDown;
        SizeChanged += (_, _) => UpdateAnchoredElements();
        Loaded += (_, _) => ApplyDefaultStyle();
        Unloaded += (_, _) => CancelInteraction();
        IsEnabledChanged += (_, _) =>
        {
            if (!IsEnabled) CancelInteraction();
        };

        ApplyDefaultStyle();
    }

    /// <summary>Gets or sets the annotation collection.</summary>
    /// <remarks>
    /// The default value is an <see cref="ObservableCollection{T}"/>. Assigning a plain
    /// <see cref="IList{T}"/> is supported, but later mutations of a non-observable list are not detected;
    /// assign a new list after such a mutation.
    /// </remarks>
    public IList<FluentAnnotatedScrollBarLabel> Labels
    {
        get => GetValue(LabelsProperty) as IList<FluentAnnotatedScrollBarLabel> ?? _defaultLabels;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            SetValue(LabelsProperty, value);
        }
    }

    /// <summary>Gets or sets the data template used for every annotation.</summary>
    /// <remarks>WinUI projects this member as <c>IElementFactory</c>; that interface is absent here.</remarks>
    public DataTemplate? LabelTemplate
    {
        get => (DataTemplate?)GetValue(LabelTemplateProperty);
        set => SetValue(LabelTemplateProperty, value);
    }

    /// <summary>Gets or sets the data template used for detail-label content.</summary>
    /// <remarks>WinUI projects this member as <c>IElementFactory</c>; that interface is absent here.</remarks>
    public DataTemplate? DetailLabelTemplate
    {
        get => (DataTemplate?)GetValue(DetailLabelTemplateProperty);
        set => SetValue(DetailLabelTemplateProperty, value);
    }

    /// <summary>Gets or sets the viewport length used by marker and small-change calculations.</summary>
    public double ViewportSize
    {
        get => (double)GetValue(ViewportSizeProperty)!;
        set => SetValue(ViewportSizeProperty, value);
    }

    /// <summary>Gets whether the host currently permits scrolling.</summary>
    public bool IsScrollable => _isScrollable;

    /// <summary>Raised before a click, drag, repeat-button, or keyboard request is applied.</summary>
    public event EventHandler<FluentAnnotatedScrollBarScrollingEventArgs>? Scrolling;

    /// <summary>Raised while a pointer is over the track to obtain detail-label content.</summary>
    public event EventHandler<FluentAnnotatedScrollBarDetailLabelRequestedEventArgs>? DetailLabelRequested;

    /// <summary>
    /// Applies host-reported minimum, maximum, offset, and viewport values.
    /// </summary>
    /// <remarks>
    /// This is the Astra replacement for the unavailable <c>IScrollController.SetValues</c> host bridge. It
    /// preserves current bindings by using current values. Unlike upstream's controller implementation, it
    /// does not queue requests behind correlation IDs or defer the reported offset while operations are pending.
    /// </remarks>
    public void SetValues(double minOffset, double maxOffset, double offset, double viewportLength)
    {
        if (!double.IsFinite(minOffset) || !double.IsFinite(maxOffset) || !double.IsFinite(offset) ||
            !double.IsFinite(viewportLength))
        {
            throw new ArgumentException("Scroll values must be finite.", nameof(minOffset));
        }

        if (maxOffset < minOffset)
        {
            throw new ArgumentException("maxOffset cannot be smaller than minOffset.", nameof(maxOffset));
        }

        if (viewportLength < 0)
        {
            throw new ArgumentException("viewportLength cannot be negative.", nameof(viewportLength));
        }

        offset = Math.Max(minOffset, offset);
        offset = Math.Min(maxOffset, offset);
        SetCurrentValue(MinimumProperty, minOffset);
        SetCurrentValue(MaximumProperty, maxOffset);
        SetCurrentValue(ViewportSizeProperty, viewportLength);
        SetCurrentValue(ValueProperty, offset);
        UpdateAnchoredElements();
    }

    /// <summary>
    /// Sets whether local interaction may update <see cref="Value"/> when no host synchronously handles
    /// <see cref="Scrolling"/>.
    /// </summary>
    /// <remarks>
    /// This is the Astra replacement for the unavailable <c>IScrollController.SetIsScrollable</c> method. A host
    /// can instead leave this false and call <see cref="SetValues"/> from its <see cref="Scrolling"/> handler.
    /// </remarks>
    public void SetIsScrollable(bool isScrollable)
    {
        _isScrollable = isScrollable;
        if (!isScrollable) CancelInteraction();
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        DetachTemplateParts();

        _verticalGrid = GetTemplateChild("PART_VerticalGrid") as Grid;
        _labelsGrid = GetTemplateChild("PART_LabelsGrid") as Grid;
        _verticalThumb = GetTemplateChild("PART_VerticalThumb") as Border;
        _verticalThumbGhost = GetTemplateChild("PART_VerticalThumbGhost") as Border;
        _tooltipRail = GetTemplateChild("PART_ToolTipRail") as Border;
        _detailLabelToolTip = GetTemplateChild("PART_DetailLabelToolTip") as ToolTip
            ?? (_tooltipRail is null ? null : ToolTipService.GetToolTip(_tooltipRail) as ToolTip);
        // ToolTip property content is outside the bar's visual tree, so template lookup can miss it.
        _tooltipContentPresenter = GetTemplateChild("PART_TooltipContentPresenter") as ContentPresenter
            ?? _detailLabelToolTip?.Content as ContentPresenter;
        _incrementButton = GetTemplateChild("PART_VerticalIncrementRepeatButton") as RepeatButton;
        _decrementButton = GetTemplateChild("PART_VerticalDecrementRepeatButton") as RepeatButton;
        _defaultDetailLabelTemplate = _tooltipContentPresenter?.ContentTemplate;

        if (_labelsGrid is not null) _labelsGrid.SizeChanged += OnPartSizeChanged;
        if (_verticalGrid is not null)
        {
            _verticalGrid.SizeChanged += OnPartSizeChanged;
            _verticalGrid.PointerMoved += OnGridPointerMoved;
            _verticalGrid.MouseEnter += OnGridMouseEnter;
            _verticalGrid.MouseLeave += OnGridMouseLeave;
        }

        if (_verticalThumb is not null) _verticalThumb.SizeChanged += OnPartSizeChanged;
        if (_detailLabelToolTip is not null)
        {
            _detailLabelToolTip.PlacementTarget = _tooltipRail;
            _detailLabelToolTip.Opened += OnDetailLabelToolTipOpened;
        }

        if (_incrementButton is not null) _incrementButton.Click += OnIncrementButtonClick;
        if (_decrementButton is not null) _decrementButton.Click += OnDecrementButtonClick;

        UpdateDetailLabelContentTemplate();
        RebuildLabels();
        UpdateAnchoredElements();
    }

    /// <inheritdoc />
    protected override void OnMinimumChanged(double oldMinimum, double newMinimum)
    {
        base.OnMinimumChanged(oldMinimum, newMinimum);
        UpdateAnchoredElements();
        InvalidateArrange();
    }

    /// <inheritdoc />
    protected override void OnMaximumChanged(double oldMaximum, double newMaximum)
    {
        base.OnMaximumChanged(oldMaximum, newMaximum);
        UpdateAnchoredElements();
        InvalidateArrange();
    }

    /// <inheritdoc />
    protected override void OnValueChanged(double oldValue, double newValue)
    {
        base.OnValueChanged(oldValue, newValue);
        UpdateAnchoredElements();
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

        if (TryFindResource(DefaultStyleResourceKey) is not Style style) return;
        _appliedDefaultStyle = style;
        SetCurrentValue(StyleProperty, style);
    }

    private static bool IsValidViewportSize(object? value) =>
        value is double length && double.IsFinite(length) && length >= 0;

    private static void OnLabelsChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var bar = (FluentAnnotatedScrollBar)sender;
        if (args.OldValue is INotifyCollectionChanged oldCollection) oldCollection.CollectionChanged -= bar.OnLabelsCollectionChanged;
        if (args.NewValue is INotifyCollectionChanged newCollection) newCollection.CollectionChanged += bar.OnLabelsCollectionChanged;
        bar.RebuildLabels();
    }

    private static void OnLabelTemplateChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        ((FluentAnnotatedScrollBar)sender).RebuildLabels();
    }

    private static void OnDetailLabelTemplateChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        ((FluentAnnotatedScrollBar)sender).UpdateDetailLabelContentTemplate();
    }

    private static void OnViewportSizeChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        ((FluentAnnotatedScrollBar)sender).UpdateAnchoredElements();
    }

    private void OnLabelsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs args) => RebuildLabels();

    private void RebuildLabels()
    {
        if (_labelsGrid is null) return;
        _labelsGrid.Children.Clear();
        _labelSizes.Clear();

        foreach (var label in Labels)
        {
            var presenter = new ContentPresenter
            {
                Content = label,
                ContentTemplate = LabelTemplate,
                HorizontalAlignment = HorizontalAlignment.Right,
            };
            presenter.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            _labelSizes.Add(presenter.DesiredSize.Height);
            presenter.Margin = new Thickness(0, GetLabelVerticalOffset(label), 0, 0);
            _labelsGrid.Children.Add(presenter);
        }

        UpdateLabelContainers();
    }

    private double GetLabelVerticalOffset(FluentAnnotatedScrollBarLabel label) =>
        double.IsFinite(label.ScrollOffset) ? label.ScrollOffset * _scrollOffsetToLabelOffsetFactor : 0;

    private void UpdateLabelContainers()
    {
        if (_labelsGrid is null || _labelSizes.Count != _labelsGrid.Children.Count) return;
        var height = _labelsGrid.ActualHeight;
        for (var index = 0; index < _labelsGrid.Children.Count; index++)
        {
            var label = Labels[index];
            ((FrameworkElement)_labelsGrid.Children[index]).Margin = new Thickness(0, GetLabelVerticalOffset(label), 0, 0);
        }

        // Upstream walks from the bottom toward the top. The bottom-most displayed label wins an ordinary
        // collision; the first label displaces a middle label, but never the last label.
        var previousLabelTop = -1d;
        var previousLabelIndex = _labelsGrid.Children.Count;
        for (var index = _labelsGrid.Children.Count - 1; index >= 0; index--)
        {
            var current = (FrameworkElement)_labelsGrid.Children[index];
            var top = current.Margin.Top;
            var bottom = top + _labelSizes[index];
            var outOfBounds = top < 0 || bottom > height;
            var colliding = previousLabelTop >= 0 && previousLabelTop <= bottom;

            if (height > 0 && (outOfBounds || !double.IsFinite(Labels[index].ScrollOffset)))
            {
                current.Visibility = Visibility.Collapsed;
            }
            else if (height > 0 && colliding)
            {
                var collapseIndex = index;
                if (index == 0 && previousLabelIndex < _labelsGrid.Children.Count - 1) collapseIndex = previousLabelIndex;
                ((FrameworkElement)_labelsGrid.Children[collapseIndex]).Visibility = Visibility.Collapsed;
            }
            else
            {
                current.Visibility = Visibility.Visible;
                previousLabelTop = top;
                previousLabelIndex = index;
            }
        }
    }

    private void UpdateAnchoredElements()
    {
        UpdateScrollOffsetToLabelOffsetFactor();
        if (_verticalThumb is not null)
        {
            var offset = Value * _scrollOffsetToLabelOffsetFactor;
            _verticalThumb.Margin = new Thickness(0, double.IsFinite(offset) ? offset : 0, 0, 0);
        }

        UpdateLabelContainers();
    }

    private void UpdateScrollOffsetToLabelOffsetFactor()
    {
        var range = Maximum - Minimum;
        if (range == 0) range = 1;
        if (_labelsGrid is null || _verticalThumb is null || !double.IsFinite(range) || range < 0 ||
            !double.IsFinite(ViewportSize))
        {
            _scrollOffsetToLabelOffsetFactor = 0;
            return;
        }

        var denominator = ViewportSize + range;
        if (denominator <= 0 || !double.IsFinite(denominator))
        {
            _scrollOffsetToLabelOffsetFactor = 0;
            return;
        }

        var factor = (_labelsGrid.ActualHeight - _verticalThumb.ActualHeight) / range *
            (1 - ViewportSize / denominator);
        _scrollOffsetToLabelOffsetFactor = double.IsFinite(factor) && factor >= 0 ? factor : 0;
    }

    private void UpdateDetailLabelContentTemplate()
    {
        if (_tooltipContentPresenter is not null)
        {
            _tooltipContentPresenter.ContentTemplate = DetailLabelTemplate ?? _defaultDetailLabelTemplate;
        }
    }

    private void OnPartSizeChanged(object? sender, SizeChangedEventArgs args) => UpdateAnchoredElements();

    private void OnIncrementButtonClick(object? sender, RoutedEventArgs args) => ScrollBy(-GetSmallChange(), FluentAnnotatedScrollBarScrollingEventKind.IncrementButton);

    private void OnDecrementButtonClick(object? sender, RoutedEventArgs args) => ScrollBy(GetSmallChange(), FluentAnnotatedScrollBarScrollingEventKind.DecrementButton);

    private double GetSmallChange()
    {
        if (SmallChange == 0)
        {
            var effective = ViewportSize / DefaultViewportToSmallChangeRatio;
            SetCurrentValue(SmallChangeProperty, effective);
            return effective;
        }

        return SmallChange;
    }

    private void ScrollBy(double delta, FluentAnnotatedScrollBarScrollingEventKind kind)
    {
        var target = Value + delta;
        if (kind == FluentAnnotatedScrollBarScrollingEventKind.IncrementButton) target = Math.Max(Minimum, target);
        else target = Math.Min(Maximum, target);
        RequestScroll(target, kind);
    }

    private void RequestScroll(double offset, FluentAnnotatedScrollBarScrollingEventKind kind)
    {
        var args = new FluentAnnotatedScrollBarScrollingEventArgs(offset, kind);
        Scrolling?.Invoke(this, args);
        if (args.Cancel || !_isScrollable || !IsEnabled || !double.IsFinite(offset)) return;
        SetCurrentValue(ValueProperty, offset);
    }

    private void OnMouseDown(object? sender, MouseButtonEventArgs args)
    {
        if (args.ChangedButton != MouseButton.Left || !CanBeginInput(args)) return;
        args.Handled = true;
        BeginInteraction(PointerDeviceType.Mouse, MousePointerId, args.GetPosition(_labelsGrid));
    }

    private void OnMouseMove(object? sender, MouseEventArgs args)
    {
        if (_activeDevice == PointerDeviceType.Mouse)
        {
            args.Handled = true;
            MoveInteraction(args.GetPosition(_labelsGrid), PointerDeviceType.Mouse);
            return;
        }

        if (_labelsGrid is not null &&
            (IsWithinVerticalGrid(args.OriginalSource) || IsWithinVerticalGrid(args.Source)))
        {
            UpdateHoverVisuals(args.GetPosition(_labelsGrid), PointerDeviceType.Mouse);
        }
    }

    private void OnMouseUp(object? sender, MouseButtonEventArgs args)
    {
        if (_activeDevice != PointerDeviceType.Mouse || args.ChangedButton != MouseButton.Left) return;
        args.Handled = true;
        EndInteraction();
    }

    private void OnLostMouseCapture(object? sender, MouseEventArgs args)
    {
        if (_activeDevice == PointerDeviceType.Mouse) CancelInteraction();
    }

    private void OnTouchDown(object? sender, TouchEventArgs args)
    {
        if (!CanBeginInput(args)) return;
        args.Handled = true;
        BeginInteraction(PointerDeviceType.Touch, (uint)args.TouchDevice.Id, args.GetTouchPoint(_labelsGrid).Position);
    }

    private void OnTouchMove(object? sender, TouchEventArgs args)
    {
        if (_activeDevice != PointerDeviceType.Touch || _activePointerId != (uint)args.TouchDevice.Id) return;
        args.Handled = true;
        MoveInteraction(args.GetTouchPoint(_labelsGrid).Position, PointerDeviceType.Touch);
    }

    private void OnTouchUp(object? sender, TouchEventArgs args)
    {
        if (_activeDevice != PointerDeviceType.Touch || _activePointerId != (uint)args.TouchDevice.Id) return;
        args.Handled = true;
        EndInteraction();
    }

    private void OnLostTouchCapture(object? sender, TouchEventArgs args)
    {
        if (_activeDevice == PointerDeviceType.Touch && _activePointerId == (uint)args.TouchDevice.Id) CancelInteraction();
    }

    private void OnPointerDown(object? sender, RoutedEventArgs args)
    {
        if (args is not PointerEventArgs pointerArgs) return;
        if (pointerArgs.Pointer.PointerDeviceType != PointerDeviceType.Pen || !pointerArgs.Pointer.IsInContact || !CanBeginInput(args)) return;
        args.Handled = true;
        BeginInteraction(PointerDeviceType.Pen, pointerArgs.Pointer.PointerId, pointerArgs.GetCurrentPoint(_labelsGrid).Position);
    }

    private void OnPointerMove(object? sender, RoutedEventArgs args)
    {
        if (args is not PointerEventArgs pointerArgs) return;
        if (_activeDevice != PointerDeviceType.Pen || _activePointerId != pointerArgs.Pointer.PointerId) return;
        args.Handled = true;
        MoveInteraction(pointerArgs.GetCurrentPoint(_labelsGrid).Position, PointerDeviceType.Pen);
    }

    private void OnPointerUp(object? sender, RoutedEventArgs args)
    {
        if (args is not PointerEventArgs pointerArgs) return;
        if (_activeDevice != PointerDeviceType.Pen || _activePointerId != pointerArgs.Pointer.PointerId) return;
        args.Handled = true;
        EndInteraction();
    }

    private void OnPointerCancel(object? sender, RoutedEventArgs args)
    {
        if (args is not PointerEventArgs pointerArgs || _activeDevice is null) return;
        if (_activePointerId == pointerArgs.Pointer.PointerId || _activeDevice == PointerDeviceType.Mouse)
        {
            args.Handled = true;
            CancelInteraction();
        }
    }

    private void OnLostStylusCapture(object? sender, StylusEventArgs args)
    {
        if (_activeDevice == PointerDeviceType.Pen) CancelInteraction();
    }

    private void OnGridPointerMoved(object? sender, RoutedEventArgs args)
    {
        if (args is not PointerEventArgs pointerArgs || _activeDevice is not null || pointerArgs.Pointer.PointerDeviceType == PointerDeviceType.Mouse) return;
        UpdateHoverVisuals(pointerArgs.GetCurrentPoint(_labelsGrid).Position, pointerArgs.Pointer.PointerDeviceType);
    }

    private void OnGridMouseEnter(object? sender, MouseEventArgs args) =>
        UpdateHoverVisuals(args.GetPosition(_labelsGrid), PointerDeviceType.Mouse);

    private void OnGridMouseLeave(object? sender, MouseEventArgs args)
    {
        if (_activeDevice is null) HideHoverVisuals();
    }

    private bool CanBegin(object? source) =>
        IsEnabled && _activeDevice is null && _labelsGrid is not null && IsWithinVerticalGrid(source);

    private bool CanBeginInput(RoutedEventArgs args) => CanBegin(args.OriginalSource) || CanBegin(args.Source);

    private bool IsWithinVerticalGrid(object? source) =>
        _verticalGrid is not null && (ReferenceEquals(source, _verticalGrid) ||
            source is DependencyObject element && _verticalGrid.IsAncestorOf(element));

    private void BeginInteraction(PointerDeviceType device, uint pointerId, Point point)
    {
        if (_labelsGrid is null || !IsEnabled) return;
        var captured = device switch
        {
            PointerDeviceType.Mouse => CaptureMouse(),
            PointerDeviceType.Touch => Touch.GetDevice((int)pointerId) is { } touch && CaptureTouch(touch),
            PointerDeviceType.Pen => CaptureStylus(),
            _ => false,
        };
        if (!captured) return;

        _activeDevice = device;
        _activePointerId = pointerId;
        Focus();
        var local = ClampToGrid(point);
        RequestScroll(GetScrollOffsetFromPointerOffset(local.Y), FluentAnnotatedScrollBarScrollingEventKind.Click);
    }

    private void MoveInteraction(Point point, PointerDeviceType device)
    {
        var local = ClampToGrid(point);
        UpdateHoverVisuals(local, device);
        RequestScroll(GetScrollOffsetFromPointerOffset(local.Y), FluentAnnotatedScrollBarScrollingEventKind.Drag);
    }

    private double GetScrollOffsetFromPointerOffset(double offset)
    {
        if (_scrollOffsetToLabelOffsetFactor > 0) return offset / _scrollOffsetToLabelOffsetFactor;
        return offset == 0 ? 0 : Maximum + ViewportSize;
    }

    private Point ClampToGrid(Point point)
    {
        if (_labelsGrid is null) return default;
        return new Point(
            Math.Clamp(point.X, 0, _labelsGrid.ActualWidth),
            Math.Clamp(point.Y, 0, _labelsGrid.ActualHeight));
    }

    private void EndInteraction()
    {
        var device = _activeDevice;
        var pointerId = _activePointerId;
        ClearInteraction();
        ReleaseCapture(device, pointerId);
        HideHoverVisuals();
    }

    private void CancelInteraction()
    {
        if (_activeDevice is null) return;
        var device = _activeDevice;
        var pointerId = _activePointerId;
        ClearInteraction();
        ReleaseCapture(device, pointerId);
        HideHoverVisuals();
    }

    private void ClearInteraction()
    {
        _activeDevice = null;
        _activePointerId = 0;
        _lastHoverOffset = double.NaN;
    }

    private void ReleaseCapture(PointerDeviceType? device, uint pointerId)
    {
        switch (device)
        {
            case PointerDeviceType.Mouse:
                ReleaseMouseCapture();
                break;
            case PointerDeviceType.Touch:
                if (Touch.GetDevice((int)pointerId) is { } touch) ReleaseTouchCapture(touch);
                break;
            case PointerDeviceType.Pen:
                ReleaseStylusCapture();
                break;
        }
    }

    private void UpdateHoverVisuals(Point point, PointerDeviceType device)
    {
        if (_labelsGrid is null) return;
        var offset = Math.Clamp(point.Y, 0, _labelsGrid.ActualHeight);
        if (_detailLabelToolTip?.IsOpen == true && offset == _lastHoverOffset) return;
        _lastHoverOffset = offset;

        if (_verticalThumbGhost is not null)
        {
            _verticalThumbGhost.Margin = new Thickness(0, offset, 0, 0);
            _verticalThumbGhost.Visibility = Visibility.Visible;
        }

        var tooltipOffset = device == PointerDeviceType.Touch ? offset - TouchToolTipOffset : offset;
        ShowToolTipAtOffset(tooltipOffset);
    }

    private void HideHoverVisuals()
    {
        _lastHoverOffset = double.NaN;
        if (_detailLabelToolTip is not null) _detailLabelToolTip.IsOpen = false;
        if (_verticalThumbGhost is not null) _verticalThumbGhost.Visibility = Visibility.Collapsed;
    }

    private void ShowToolTipAtOffset(double offsetFromTop)
    {
        if (DetailLabelRequested is null || _tooltipContentPresenter is null || _detailLabelToolTip is null)
        {
            if (_detailLabelToolTip is not null) _detailLabelToolTip.IsOpen = false;
            return;
        }

        var factor = _scrollOffsetToLabelOffsetFactor;
        var scrollOffset = factor > 0
            ? Math.Min(offsetFromTop / factor, Maximum + ViewportSize)
            : offsetFromTop == 0 ? 0 : Maximum + ViewportSize;
        var args = new FluentAnnotatedScrollBarDetailLabelRequestedEventArgs(scrollOffset);
        DetailLabelRequested.Invoke(this, args);
        if (args.Content is null)
        {
            _detailLabelToolTip.IsOpen = false;
            return;
        }

        _tooltipContentPresenter.Content = args.Content;
        _tooltipContentPresenter.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        var width = _tooltipContentPresenter.DesiredSize.Width;
        if (!double.IsFinite(width)) width = 360;
        _detailLabelToolTip.PlacementRectangle = new Rect(-width / 2 + 2, offsetFromTop, 0, 0);
        _detailLabelToolTip.IsOpen = true;
    }

    private void OnDetailLabelToolTipOpened(object? sender, RoutedEventArgs args)
    {
        if (DetailLabelRequested is null && _detailLabelToolTip is not null) _detailLabelToolTip.IsOpen = false;
    }

    private void OnKeyDown(object? sender, KeyEventArgs args)
    {
        if (args.Handled || !IsEnabled) return;
        if (args.Key == Key.Escape && _activeDevice is not null)
        {
            args.Handled = true;
            CancelInteraction();
            return;
        }

        double target;
        FluentAnnotatedScrollBarScrollingEventKind kind;
        switch (args.Key)
        {
            case Key.Up:
                target = Value - GetSmallChange();
                kind = FluentAnnotatedScrollBarScrollingEventKind.IncrementButton;
                break;
            case Key.Down:
                target = Value + GetSmallChange();
                kind = FluentAnnotatedScrollBarScrollingEventKind.DecrementButton;
                break;
            case Key.PageUp:
                target = Value - GetLargeChange();
                kind = FluentAnnotatedScrollBarScrollingEventKind.IncrementButton;
                break;
            case Key.PageDown:
                target = Value + GetLargeChange();
                kind = FluentAnnotatedScrollBarScrollingEventKind.DecrementButton;
                break;
            case Key.Home:
                target = Minimum;
                kind = FluentAnnotatedScrollBarScrollingEventKind.IncrementButton;
                break;
            case Key.End:
                target = Maximum;
                kind = FluentAnnotatedScrollBarScrollingEventKind.DecrementButton;
                break;
            default:
                return;
        }

        args.Handled = true;
        RequestScroll(target, kind);
    }

    private double GetLargeChange() => LargeChange == 0 ? ViewportSize : LargeChange;

    private void DetachTemplateParts()
    {
        if (_labelsGrid is not null) _labelsGrid.SizeChanged -= OnPartSizeChanged;
        if (_verticalGrid is not null)
        {
            _verticalGrid.SizeChanged -= OnPartSizeChanged;
            _verticalGrid.PointerMoved -= OnGridPointerMoved;
            _verticalGrid.MouseEnter -= OnGridMouseEnter;
            _verticalGrid.MouseLeave -= OnGridMouseLeave;
        }

        if (_verticalThumb is not null) _verticalThumb.SizeChanged -= OnPartSizeChanged;
        if (_detailLabelToolTip is not null)
        {
            _detailLabelToolTip.IsOpen = false;
            _detailLabelToolTip.Opened -= OnDetailLabelToolTipOpened;
        }

        if (_incrementButton is not null) _incrementButton.Click -= OnIncrementButtonClick;
        if (_decrementButton is not null) _decrementButton.Click -= OnDecrementButtonClick;
        _labelsGrid = null;
        _verticalThumb = null;
        _verticalThumbGhost = null;
        _tooltipRail = null;
        _tooltipContentPresenter = null;
        _detailLabelToolTip = null;
        _incrementButton = null;
        _decrementButton = null;
        _defaultDetailLabelTemplate = null;
        _verticalGrid = null;
        _labelSizes.Clear();
    }
}
