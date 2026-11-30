using FluentJalium.Motion;
using FluentJalium.Themes;
using Jalium.UI;
using Jalium.UI.Automation;
using Jalium.UI.Controls;
using Jalium.UI.Input;

namespace FluentJalium.Controls;

/// <summary>
/// A Jalium-native flat navigation pane with application-owned page content. Arrow keys move focus;
/// Button activation changes selection.
/// </summary>
public sealed class FluentNavigationView : ContentControl
{
    public static readonly DependencyProperty SelectedItemProperty = DependencyProperty.Register(
        nameof(SelectedItem), typeof(FluentNavigationItem), typeof(FluentNavigationView),
        new PropertyMetadata(null, OnSelectedItemChanged));

    public static readonly DependencyProperty IsPaneOpenProperty = DependencyProperty.Register(
        nameof(IsPaneOpen), typeof(bool), typeof(FluentNavigationView),
        new PropertyMetadata(true, OnPanePropertyChanged));

    public static readonly DependencyProperty PaneDisplayModeProperty = DependencyProperty.Register(
        nameof(PaneDisplayMode), typeof(NavigationViewPaneDisplayMode), typeof(FluentNavigationView),
        new FrameworkPropertyMetadata(
            NavigationViewPaneDisplayMode.Auto,
            FrameworkPropertyMetadataOptions.AffectsMeasure,
            OnPaneDisplayModeChanged));

    public static readonly DependencyProperty OpenPaneLengthProperty = DependencyProperty.Register(
        nameof(OpenPaneLength), typeof(double), typeof(FluentNavigationView),
        new PropertyMetadata(240d, OnPanePropertyChanged), IsPositiveLength);

    public static readonly DependencyProperty CompactPaneLengthProperty = DependencyProperty.Register(
        nameof(CompactPaneLength), typeof(double), typeof(FluentNavigationView),
        new PropertyMetadata(48d, OnPanePropertyChanged), IsPositiveLength);

    public static readonly DependencyProperty CompactModeThresholdWidthProperty = DependencyProperty.Register(
        nameof(CompactModeThresholdWidth), typeof(double), typeof(FluentNavigationView),
        new FrameworkPropertyMetadata(
            800d,
            FrameworkPropertyMetadataOptions.AffectsMeasure,
            OnCompactModeThresholdChanged),
        IsPositiveLength);

    public static readonly DependencyProperty IsSettingsVisibleProperty = DependencyProperty.Register(
        nameof(IsSettingsVisible), typeof(bool), typeof(FluentNavigationView),
        new PropertyMetadata(true, OnSettingsVisibleChanged));

    public static readonly DependencyProperty IsBackButtonVisibleProperty = DependencyProperty.Register(
        nameof(IsBackButtonVisible), typeof(bool), typeof(FluentNavigationView),
        new PropertyMetadata(false, OnBackButtonPropertyChanged));

    public static readonly DependencyProperty IsBackEnabledProperty = DependencyProperty.Register(
        nameof(IsBackEnabled), typeof(bool), typeof(FluentNavigationView),
        new PropertyMetadata(false, OnBackButtonPropertyChanged));

    private static readonly DependencyPropertyKey SettingsItemPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(SettingsItem), typeof(FluentNavigationItem), typeof(FluentNavigationView), new PropertyMetadata(null));

    public static readonly DependencyProperty SettingsItemProperty = SettingsItemPropertyKey.DependencyProperty;

    private Border? _paneRoot;
    private StackPanel? _menuPanel;
    private StackPanel? _footerPanel;
    private ScrollViewer? _menuScroll;
    private Canvas? _indicatorLayer;
    private Border? _indicatorBorder;
    private Button? _paneToggle;
    private Button? _backButton;
    private NavigationIndicatorAnimator? _indicator;
    private Border? _topPaneRoot;
    private StackPanel? _topMenuPanel;
    private StackPanel? _topFooterPanel;
    private ScrollViewer? _topMenuScroll;
    private Canvas? _topIndicatorLayer;
    private Border? _topIndicatorBorder;
    private Button? _topBackButton;
    private NavigationIndicatorAnimator? _topIndicator;
    private readonly FluentNavigationItem _settingsItem;
    private bool _syncSelection;
    private bool _listening;
    private bool _animateNextIndicator;
    private bool? _lastNarrow;
    private bool? _paneOpenBeforeTop;
    private NavigationViewPaneDisplayMode _lastPaneDisplayMode = NavigationViewPaneDisplayMode.Auto;

    public FluentNavigationView()
    {
        MenuItems = new FluentNavigationItemCollection(this);
        FooterMenuItems = new FluentNavigationItemCollection(this);
        UseTemplateContentManagement();

        // WinUI creates this item in code, not in the template, and appends it after the footer source
        // (NavigationView.cpp:866-907). It is owned by the view but never enters either public collection, so
        // adding it to MenuItems is rejected by the same owner check that rejects any other foreign item.
        // It must exist before DefaultStyleKey is set: applying the implicit style reaches RefreshItems, which
        // appends this item to the footer panel.
        _settingsItem = new FluentNavigationItem
        {
            Content = "Settings",
            Icon = new SymbolIcon { Symbol = Symbol.Setting },
            ToolTip = "Settings",
        };
        _settingsItem.Owner = this;
        _settingsItem.Click += OnItemInvoked;
        _settingsItem.PreviewKeyDown += OnItemPreviewKeyDown;
        SetValue(SettingsItemPropertyKey, _settingsItem);

        DefaultStyleKey = typeof(FluentNavigationView);
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        SizeChanged += OnSizeChanged;
    }

    public FluentNavigationItemCollection MenuItems { get; }
    public FluentNavigationItemCollection FooterMenuItems { get; }

    /// <summary>
    /// The built-in settings destination, appended after <see cref="FooterMenuItems"/>. Always the same instance;
    /// <see cref="IsSettingsVisible"/> only decides whether it is in the pane. It belongs to no public collection.
    /// </summary>
    public FluentNavigationItem SettingsItem => (FluentNavigationItem)GetValue(SettingsItemProperty)!;

    /// <summary>Whether the built-in settings destination is in the pane. WinUI's default is true.</summary>
    public bool IsSettingsVisible
    {
        get => (bool)GetValue(IsSettingsVisibleProperty)!;
        set => SetValue(IsSettingsVisibleProperty, value);
    }

    /// <summary>
    /// Whether the pane shows a back button beside the toggle. Upstream's tri-state Auto resolves against a
    /// navigation back stack this control does not have, so the choice here is collapsed or visible and Auto is
    /// not offered; the default is collapsed, which reserves no layout width.
    /// </summary>
    public bool IsBackButtonVisible
    {
        get => (bool)GetValue(IsBackButtonVisibleProperty)!;
        set => SetValue(IsBackButtonVisibleProperty, value);
    }

    /// <summary>Whether the back button is enabled. A visible but disabled back button still paints its glyph.</summary>
    public bool IsBackEnabled
    {
        get => (bool)GetValue(IsBackEnabledProperty)!;
        set => SetValue(IsBackEnabledProperty, value);
    }

    /// <summary>Raised when the back button is clicked. The view does not navigate; the host decides what back means.</summary>
    public event EventHandler? BackRequested;

    /// <summary>The selected destination, or null. Non-null values must belong to this view.</summary>
    public FluentNavigationItem? SelectedItem
    {
        get => (FluentNavigationItem?)GetValue(SelectedItemProperty);
        set
        {
            if (value != null && value.Owner != this)
                throw new ArgumentException("SelectedItem must belong to this navigation view.", nameof(value));
            SetValue(SelectedItemProperty, value);
        }
    }

    public bool IsPaneOpen
    {
        get => (bool)GetValue(IsPaneOpenProperty)!;
        set => SetValue(IsPaneOpenProperty, value);
    }

    /// <summary>Auto, Left, or Top. LeftCompact and LeftMinimal are not implemented by this control.</summary>
    public NavigationViewPaneDisplayMode PaneDisplayMode
    {
        get => (NavigationViewPaneDisplayMode)GetValue(PaneDisplayModeProperty)!;
        set => SetValue(PaneDisplayModeProperty, value);
    }

    public bool IsCompact => !IsTopNavigation && !IsPaneOpen;

    internal bool IsTopNavigation => PaneDisplayMode == NavigationViewPaneDisplayMode.Top;

    public double OpenPaneLength
    {
        get => (double)GetValue(OpenPaneLengthProperty)!;
        set => SetValue(OpenPaneLengthProperty, value);
    }

    public double CompactPaneLength
    {
        get => (double)GetValue(CompactPaneLengthProperty)!;
        set => SetValue(CompactPaneLengthProperty, value);
    }

    /// <summary>Width below which the pane initially collapses. Crossing it resets a manual toggle.</summary>
    public double CompactModeThresholdWidth
    {
        get => (double)GetValue(CompactModeThresholdWidthProperty)!;
        set => SetValue(CompactModeThresholdWidthProperty, value);
    }

    public event EventHandler<FluentNavigationSelectionChangedEventArgs>? SelectionChanged;

    public override void OnApplyTemplate()
    {
        ReleaseTemplateParts();
        base.OnApplyTemplate();
        _paneRoot = GetTemplateChild("PART_PaneRoot") as Border;
        _menuPanel = GetTemplateChild("PART_MenuItems") as StackPanel;
        _footerPanel = GetTemplateChild("PART_FooterMenuItems") as StackPanel;
        _menuScroll = GetTemplateChild("PART_MenuScrollViewer") as ScrollViewer;
        _indicatorLayer = GetTemplateChild("PART_IndicatorLayer") as Canvas;
        _indicatorBorder = GetTemplateChild("PART_SelectionIndicator") as Border;
        _paneToggle = GetTemplateChild("PART_PaneToggle") as Button;
        _backButton = GetTemplateChild("PART_BackButton") as Button;
        _topPaneRoot = GetTemplateChild("PART_TopPaneRoot") as Border;
        _topMenuPanel = GetTemplateChild("PART_TopMenuItems") as StackPanel;
        _topFooterPanel = GetTemplateChild("PART_TopFooterMenuItems") as StackPanel;
        _topMenuScroll = GetTemplateChild("PART_TopMenuScrollViewer") as ScrollViewer;
        _topIndicatorLayer = GetTemplateChild("PART_TopIndicatorLayer") as Canvas;
        _topIndicatorBorder = GetTemplateChild("PART_TopSelectionIndicator") as Border;
        _topBackButton = GetTemplateChild("PART_TopBackButton") as Button;
        if (_indicatorBorder != null) _indicator = new NavigationIndicatorAnimator(_indicatorBorder);
        if (_topIndicatorBorder != null) _topIndicator = new NavigationIndicatorAnimator(_topIndicatorBorder, horizontal: true);
        if (_paneToggle != null) _paneToggle.Click += OnPaneToggle;
        if (_backButton != null) _backButton.Click += OnBackClicked;
        if (_topBackButton != null) _topBackButton.Click += OnBackClicked;
        RefreshItems();
        UpdatePane();
        UpdateBackButton();
        if (_listening) OnThemeChanged();
    }

    protected override void OnTemplateChanged(ControlTemplate oldTemplate, ControlTemplate newTemplate)
    {
        ReleaseTemplateParts();
        base.OnTemplateChanged(oldTemplate, newTemplate);
    }

    internal void OnItemsChanged(object? previous, object? added)
    {
        if (previous != null) DetachContent(previous);
        var item = added as FluentNavigationItem;
        if (item != null)
        {
            item.Owner = this;
            item.Click += OnItemInvoked;
            item.PreviewKeyDown += OnItemPreviewKeyDown;
            ConfigureItem(item);
            if (item.ToolTip == null && item.Content is string label) item.ToolTip = label;
        }
        else if (added is UIElement element)
        {
            SetContentCompact(element, IsCompact);
        }
        RefreshItems();
        if (item?.IsSelected == true) SetCurrentValue(SelectedItemProperty, item);
    }

    internal void DetachItem(FluentNavigationItem item)
    {
        item.Click -= OnItemInvoked;
        item.PreviewKeyDown -= OnItemPreviewKeyDown;
        _menuPanel?.Children.Remove(item);
        _footerPanel?.Children.Remove(item);
        _topMenuPanel?.Children.Remove(item);
        _topFooterPanel?.Children.Remove(item);
        item.Owner = null;
        item.SetCompact(false);
        item.SetTop(false);
        item.SetIconOnly(false);
        item.SetCurrentValue(FluentNavigationItem.IsSelectedProperty, false);
        if (ReferenceEquals(SelectedItem, item)) SetCurrentValue(SelectedItemProperty, null);
    }

    /// <summary>
    /// Removes any pane content. A destination also loses its selection and its owner; a header or separator has
    /// neither, so it only leaves the panel and the compact state.
    /// </summary>
    internal void DetachContent(object content)
    {
        if (content is FluentNavigationItem item)
        {
            DetachItem(item);
            return;
        }
        if (content is not UIElement element) return;
        _menuPanel?.Children.Remove(element);
        _footerPanel?.Children.Remove(element);
        _topMenuPanel?.Children.Remove(element);
        _topFooterPanel?.Children.Remove(element);
        SetContentCompact(element, false);
    }

    internal void RefreshItems()
    {
        if (IsTopNavigation)
        {
            _menuPanel?.Children.Clear();
            _footerPanel?.Children.Clear();
            SynchronizePanel(_topMenuPanel, MenuItems);
            SynchronizePanel(_topFooterPanel, FooterMenuItems);
        }
        else
        {
            _topMenuPanel?.Children.Clear();
            _topFooterPanel?.Children.Clear();
            SynchronizePanel(_menuPanel, MenuItems);
            SynchronizePanel(_footerPanel, FooterMenuItems);
        }
        SyncSettingsItem();
        InvalidateMeasure();
        UpdateSelectionIndicator();
    }

    /// <summary>
    /// The settings destination trails the footer source. SynchronizePanel drops it because it belongs to no
    /// collection, so it is put back here rather than being made a member of FooterMenuItems.
    /// </summary>
    private void SyncSettingsItem()
    {
        var panel = IsTopNavigation ? _topFooterPanel : _footerPanel;
        if (panel == null) return;
        if (IsSettingsVisible)
        {
            if (!panel.Children.Contains(_settingsItem)) panel.Children.Add(_settingsItem);
        }
        else
        {
            panel.Children.Remove(_settingsItem);
        }
    }

    private static void OnSettingsVisibleChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var view = (FluentNavigationView)sender;
        var visible = (bool)args.NewValue!;
        view._settingsItem.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
        // Hiding the selected destination must not leave an orphaned selection behind.
        if (!visible && ReferenceEquals(view.SelectedItem, view._settingsItem))
            view.SetCurrentValue(SelectedItemProperty, null);
        view.SyncSettingsItem();
        view.UpdatePane();
        view.UpdateSelectionIndicator();
    }

    internal void OnItemSelectionChanged(FluentNavigationItem item, bool selected)
    {
        if (_syncSelection) return;
        if (selected) SetCurrentValue(SelectedItemProperty, item);
        else if (ReferenceEquals(SelectedItem, item)) SetCurrentValue(SelectedItemProperty, null);
    }

    private static void SynchronizePanel(StackPanel? panel, FluentNavigationItemCollection items)
    {
        if (panel == null) return;
        for (var index = panel.Children.Count - 1; index >= 0; index--)
            if (panel.Children[index] is not UIElement element || !items.Contains(element))
                panel.Children.RemoveAt(index);
        for (var index = 0; index < items.Count; index++)
        {
            if (items[index] is not UIElement element) continue;
            if (index < panel.Children.Count && ReferenceEquals(panel.Children[index], element)) continue;
            panel.Children.Remove(element);
            panel.Children.Insert(index, element);
        }
    }

    private IEnumerable<FluentNavigationItem> AllItems() =>
        MenuItems.OfType<FluentNavigationItem>().Concat(FooterMenuItems.OfType<FluentNavigationItem>()).Append(_settingsItem);

    private IEnumerable<UIElement> AllContent() =>
        MenuItems.Concat(FooterMenuItems).OfType<UIElement>().Append(_settingsItem);

    private void ConfigureItem(FluentNavigationItem item)
    {
        item.SetCompact(IsCompact);
        item.SetTop(IsTopNavigation);
        item.SetIconOnly(IsTopNavigation && ReferenceEquals(item, _settingsItem));
    }

    /// <summary>
    /// A group header names a section of the expanded pane; neither the compact pane nor the top strip has room
    /// for that name. A separator stays and switches shape when it is the opt-in top-capable type.
    /// </summary>
    private void SetContentCompact(UIElement element, bool compact)
    {
        if (element is NavigationViewItemHeader header)
            header.Visibility = compact || IsTopNavigation ? Visibility.Collapsed : Visibility.Visible;
        if (element is FluentNavigationSeparator separator)
            separator.SetTop(IsTopNavigation);
    }

    private static void OnSelectedItemChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var view = (FluentNavigationView)sender;
        if (view._syncSelection) return;
        var selected = (FluentNavigationItem?)args.NewValue;
        view._syncSelection = true;
        try
        {
            // A binding can set the DP without entering the CLR setter. Restore the previous
            // value before reporting an invalid destination so selection cannot become orphaned.
            if (selected != null && selected.Owner != view)
            {
                view.SetCurrentValue(SelectedItemProperty, args.OldValue);
                throw new ArgumentException("SelectedItem must belong to this navigation view.");
            }
            foreach (var item in view.AllItems())
                item.SetCurrentValue(FluentNavigationItem.IsSelectedProperty, ReferenceEquals(item, selected));
        }
        finally { view._syncSelection = false; }

        view._animateNextIndicator = view._listening;
        selected?.BringIntoView();
        view.UpdateSelectionIndicator();
        view.SelectionChanged?.Invoke(view, new FluentNavigationSelectionChangedEventArgs(
            (FluentNavigationItem?)args.OldValue, selected, ReferenceEquals(selected, view._settingsItem)));
    }

    private void OnItemInvoked(object sender, RoutedEventArgs args)
    {
        if (sender is FluentNavigationItem { IsEnabled: true } item && item.Owner == this)
            SetCurrentValue(SelectedItemProperty, item);
    }

    private void OnItemPreviewKeyDown(object sender, KeyEventArgs args)
    {
        if (args.KeyboardModifiers != ModifierKeys.None) return;
        var items = AllItems().Where(item => item.IsEnabled && item.IsVisible && item.Focusable).ToArray();
        var current = Array.FindIndex(items, item => ReferenceEquals(item, sender));
        if (current < 0 || items.Length == 0) return;
        var target = IsTopNavigation
            ? args.Key switch
            {
                Key.Right when FlowDirection == FlowDirection.LeftToRight => (current + 1) % items.Length,
                Key.Left when FlowDirection == FlowDirection.LeftToRight => (current + items.Length - 1) % items.Length,
                Key.Right when FlowDirection == FlowDirection.RightToLeft => (current + items.Length - 1) % items.Length,
                Key.Left when FlowDirection == FlowDirection.RightToLeft => (current + 1) % items.Length,
                Key.Home => 0,
                Key.End => items.Length - 1,
                _ => -1,
            }
            : args.Key switch
            {
                Key.Down => (current + 1) % items.Length,
                Key.Up => (current + items.Length - 1) % items.Length,
                Key.Home => 0,
                Key.End => items.Length - 1,
                _ => -1,
            };
        if (target < 0) return;
        items[target].BringIntoView();
        items[target].Focus();
        args.Handled = true;
    }

    private void OnPaneToggle(object sender, RoutedEventArgs args)
    {
        if (!IsTopNavigation) SetCurrentValue(IsPaneOpenProperty, !IsPaneOpen);
    }

    private void OnBackClicked(object sender, RoutedEventArgs args) => BackRequested?.Invoke(this, EventArgs.Empty);

    private static void OnBackButtonPropertyChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args) =>
        ((FluentNavigationView)sender).UpdateBackButton();

    /// <summary>
    /// Collapsed rather than hidden: a hidden back button would still reserve its 40 DIP beside the toggle and
    /// push the pane's first row out of line with the icon column below it.
    /// </summary>
    private void UpdateBackButton()
    {
        if (_backButton != null)
        {
            _backButton.Visibility = IsBackButtonVisible ? Visibility.Visible : Visibility.Collapsed;
            _backButton.IsEnabled = IsBackEnabled;
        }
        if (_topBackButton != null)
        {
            _topBackButton.Visibility = IsBackButtonVisible ? Visibility.Visible : Visibility.Collapsed;
            _topBackButton.IsEnabled = IsBackEnabled;
        }
    }

    private static void OnPanePropertyChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args) =>
        ((FluentNavigationView)sender).UpdatePane();

    private static void OnPaneDisplayModeChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var view = (FluentNavigationView)sender;
        var previous = view._lastPaneDisplayMode;
        var mode = (NavigationViewPaneDisplayMode)args.NewValue!;
        view._lastPaneDisplayMode = mode;
        view._lastNarrow = null;

        if (mode == NavigationViewPaneDisplayMode.Top && previous != NavigationViewPaneDisplayMode.Top)
        {
            view._paneOpenBeforeTop = view.IsPaneOpen;
            view.SetCurrentValue(IsPaneOpenProperty, false);
        }
        else if (previous == NavigationViewPaneDisplayMode.Top && mode != NavigationViewPaneDisplayMode.Top)
        {
            if (view._paneOpenBeforeTop.HasValue)
                view.SetCurrentValue(IsPaneOpenProperty, view._paneOpenBeforeTop.Value);
            view._paneOpenBeforeTop = null;
        }

        if (mode == NavigationViewPaneDisplayMode.Left
            && previous != NavigationViewPaneDisplayMode.Left
            && previous != NavigationViewPaneDisplayMode.Top)
            view.SetCurrentValue(IsPaneOpenProperty, true);

        view._indicator?.Hide();
        view._topIndicator?.Hide();
        view.RefreshItems();
        view.UpdatePane();
        view.UpdateSelectionIndicator();
        if (mode == NavigationViewPaneDisplayMode.Auto) view.AdaptPane(view.ActualWidth);
    }

    private void OnSizeChanged(object sender, SizeChangedEventArgs args) => AdaptPane(args.NewSize.Width);

    private static void OnCompactModeThresholdChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var view = (FluentNavigationView)sender;
        view.AdaptPane(view.ActualWidth);
    }

    private void AdaptPane(double width)
    {
        if (PaneDisplayMode != NavigationViewPaneDisplayMode.Auto || !double.IsFinite(width) || width <= 0) return;
        var narrow = width < CompactModeThresholdWidth;
        if (_lastNarrow == narrow) return;
        var applyAutomaticState = _lastNarrow.HasValue || !HasLocalValue(IsPaneOpenProperty);
        _lastNarrow = narrow;
        if (applyAutomaticState) SetCurrentValue(IsPaneOpenProperty, !narrow);
    }

    private void UpdatePane()
    {
        var top = IsTopNavigation;
        if (_paneRoot != null)
        {
            _paneRoot.Width = IsPaneOpen ? OpenPaneLength : CompactPaneLength;
            _paneRoot.Visibility = top ? Visibility.Collapsed : Visibility.Visible;
        }
        if (_topPaneRoot != null)
            _topPaneRoot.Visibility = top ? Visibility.Visible : Visibility.Collapsed;

        foreach (var content in AllContent())
        {
            if (content is FluentNavigationItem item) ConfigureItem(item);
            else SetContentCompact(content, IsCompact);
        }

        // Upstream's top settings item is icon-only; its accessible name and tooltip remain Settings.
        _settingsItem.Content = top ? null : "Settings";
        _settingsItem.ToolTip = "Settings";
        if (_paneToggle != null)
        {
            var label = IsPaneOpen ? "Collapse navigation" : "Expand navigation";
            _paneToggle.ToolTip = label;
            AutomationProperties.SetName(_paneToggle, label);
        }
        InvalidateMeasure();
    }

    private void OnLoaded(object sender, RoutedEventArgs args)
    {
        if (_listening) return;
        _listening = true;
        LayoutUpdated += OnLayoutUpdated;
        FluentThemeManager.Changed += OnThemeChanged;
        OnThemeChanged();
        UpdateSelectionIndicator();
    }

    private void OnUnloaded(object sender, RoutedEventArgs args)
    {
        if (!_listening) return;
        _listening = false;
        LayoutUpdated -= OnLayoutUpdated;
        FluentThemeManager.Changed -= OnThemeChanged;
        _animateNextIndicator = false;
        _indicator?.Hide();
        _topIndicator?.Hide();
    }

    private void OnLayoutUpdated(object? sender, EventArgs args) => UpdateSelectionIndicator();

    private void OnThemeChanged()
    {
        // The indicator's brush comes from the template's own {ThemeResource AccentFillColorDefaultBrush};
        // under in-place palette mutation there is nothing to repaint here. What genuinely depends on
        // the current settings is motion: an in-flight slide has to land instantly when motion is off.
        if (!FluentThemeManager.AnimationsEnabled)
        {
            _indicator?.Complete();
            _topIndicator?.Complete();
        }
    }

    private void UpdateSelectionIndicator()
    {
        var indicator = IsTopNavigation ? _topIndicator : _indicator;
        var layer = IsTopNavigation ? _topIndicatorLayer : _indicatorLayer;
        if (indicator == null || layer == null) return;
        var item = SelectedItem;
        if (item == null || !item.IsVisible)
        {
            _animateNextIndicator = false;
            indicator.Hide();
            return;
        }
        if (item.ActualWidth <= 0 || item.ActualHeight <= 0 || layer.ActualHeight <= 0) return;
        var transform = item.TransformToVisual(layer);
        if (transform == null) return;
        var position = IsTopNavigation
            ? transform.Transform(new Point(
                (item.ActualWidth - NavigationIndicatorAnimator.RestingWidth) / 2,
                item.ActualHeight - NavigationIndicatorAnimator.RestingThickness - 4))
            : transform.Transform(new Point(0, (item.ActualHeight - NavigationIndicatorAnimator.RestingHeight) / 2));

        // The shared layer spans the footer, so it cannot inherit the menu scroller's clip.
        // Suppress the bar while its selected menu row lies outside that viewport.
        if (MenuItems.Contains(item))
        {
            var scroll = IsTopNavigation ? _topMenuScroll : _menuScroll;
            if (scroll != null)
            {
                var scrollTransform = item.TransformToVisual(scroll);
                if (scrollTransform == null) return;
                var center = IsTopNavigation
                    ? scrollTransform.Transform(new Point(item.ActualWidth / 2, 0)).X
                    : scrollTransform.Transform(new Point(0, item.ActualHeight / 2)).Y;
                var extent = IsTopNavigation ? scroll.ActualWidth : scroll.ActualHeight;
                if (center < 0 || center > extent)
                {
                    indicator.Hide();
                    return;
                }
            }
        }

        indicator.MoveTo(position.X, position.Y,
            _animateNextIndicator && _listening && FluentThemeManager.AnimationsEnabled);
        _animateNextIndicator = false;
    }

    private void ReleaseTemplateParts()
    {
        if (_paneToggle != null) _paneToggle.Click -= OnPaneToggle;
        if (_backButton != null) _backButton.Click -= OnBackClicked;
        if (_topBackButton != null) _topBackButton.Click -= OnBackClicked;
        _indicator?.Dispose();
        _topIndicator?.Dispose();
        _indicator = null;
        _topIndicator = null;
        // Items are retained by the public collections, but must leave the discarded tree.
        _menuPanel?.Children.Clear();
        _footerPanel?.Children.Clear();
        _topMenuPanel?.Children.Clear();
        _topFooterPanel?.Children.Clear();
        _paneRoot = null;
        _menuPanel = null;
        _footerPanel = null;
        _menuScroll = null;
        _indicatorLayer = null;
        _indicatorBorder = null;
        _paneToggle = null;
        _backButton = null;
        _topPaneRoot = null;
        _topMenuPanel = null;
        _topFooterPanel = null;
        _topMenuScroll = null;
        _topIndicatorLayer = null;
        _topIndicatorBorder = null;
        _topBackButton = null;
    }

    private static bool IsPositiveLength(object? value) => value is double length && double.IsFinite(length) && length > 0;
}
