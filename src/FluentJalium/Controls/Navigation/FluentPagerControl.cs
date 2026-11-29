using System.Windows.Input;
using Jalium.UI;
using Jalium.UI.Automation;
using Jalium.UI.Automation.Peers;
using Jalium.UI.Controls;
using Jalium.UI.Input;
using Jalium.UI.Media;
using Jalium.UI.Shapes;
using Jalium.UI.Threading;

namespace FluentJalium.Controls.Navigation;

/// <summary>
/// A native-control PagerControl foundation: ComboBox, NumberBox and numeric Button modes with first, previous,
/// next and last navigation. The 26.11.0 runtime has no PagerControl or ItemsRepeater, so button-panel mode is an
/// explicitly non-virtualized StackPanel of native buttons.
/// </summary>
/// <remarks>
/// Public names and zero-based selection follow the pinned WinUI contract. In particular the property is
/// <see cref="SelectedPageIndex"/>, not SelectedIndex. Displayed page numbers are one-based.
/// </remarks>
public class FluentPagerControl : Control
{
    private const string DefaultStyleResourceKey = "DefaultPagerControlStyle";
    private const string NavigationButtonStyleKey = "PagerControlPageNavigationButtonStyle";
    private const string NumberButtonStyleKey = "PagerControlNumberPanelButtonStyle";
    private const string EllipsisStyleKey = "PagerControlNumberPanelEllipsisStyle";
    private const int AutoComboBoxThreshold = 10;
    private const int InfiniteComboBoxMinimum = 100;
    private const int MaximumInfinitePageIndex = int.MaxValue - 2;

    /// <summary>Identifies the <see cref="DisplayMode"/> dependency property.</summary>
    public static readonly DependencyProperty DisplayModeProperty = DependencyProperty.Register(
        nameof(DisplayMode), typeof(FluentPagerControlDisplayMode), typeof(FluentPagerControl),
        new PropertyMetadata(FluentPagerControlDisplayMode.Auto, OnDisplayModeChanged));

    /// <summary>Identifies the <see cref="NumberOfPages"/> dependency property.</summary>
    public static readonly DependencyProperty NumberOfPagesProperty = DependencyProperty.Register(
        nameof(NumberOfPages), typeof(int), typeof(FluentPagerControl),
        new PropertyMetadata(0, OnNumberOfPagesChanged));

    /// <summary>Identifies the <see cref="SelectedPageIndex"/> dependency property.</summary>
    public static readonly DependencyProperty SelectedPageIndexProperty = DependencyProperty.Register(
        nameof(SelectedPageIndex), typeof(int), typeof(FluentPagerControl),
        new PropertyMetadata(0, OnSelectedPageIndexChanged));

    /// <summary>Identifies the <see cref="FirstButtonVisibility"/> dependency property.</summary>
    public static readonly DependencyProperty FirstButtonVisibilityProperty = DependencyProperty.Register(
        nameof(FirstButtonVisibility), typeof(FluentPagerControlButtonVisibility), typeof(FluentPagerControl),
        new PropertyMetadata(FluentPagerControlButtonVisibility.Visible, OnButtonVisibilityChanged));

    /// <summary>Identifies the <see cref="PreviousButtonVisibility"/> dependency property.</summary>
    public static readonly DependencyProperty PreviousButtonVisibilityProperty = DependencyProperty.Register(
        nameof(PreviousButtonVisibility), typeof(FluentPagerControlButtonVisibility), typeof(FluentPagerControl),
        new PropertyMetadata(FluentPagerControlButtonVisibility.Visible, OnButtonVisibilityChanged));

    /// <summary>Identifies the <see cref="NextButtonVisibility"/> dependency property.</summary>
    public static readonly DependencyProperty NextButtonVisibilityProperty = DependencyProperty.Register(
        nameof(NextButtonVisibility), typeof(FluentPagerControlButtonVisibility), typeof(FluentPagerControl),
        new PropertyMetadata(FluentPagerControlButtonVisibility.Visible, OnButtonVisibilityChanged));

    /// <summary>Identifies the <see cref="LastButtonVisibility"/> dependency property.</summary>
    public static readonly DependencyProperty LastButtonVisibilityProperty = DependencyProperty.Register(
        nameof(LastButtonVisibility), typeof(FluentPagerControlButtonVisibility), typeof(FluentPagerControl),
        new PropertyMetadata(FluentPagerControlButtonVisibility.Visible, OnButtonVisibilityChanged));

    /// <summary>Identifies the <see cref="FirstButtonCommand"/> dependency property.</summary>
    public static readonly DependencyProperty FirstButtonCommandProperty = DependencyProperty.Register(
        nameof(FirstButtonCommand), typeof(ICommand), typeof(FluentPagerControl), new PropertyMetadata(null));

    /// <summary>Identifies the <see cref="PreviousButtonCommand"/> dependency property.</summary>
    public static readonly DependencyProperty PreviousButtonCommandProperty = DependencyProperty.Register(
        nameof(PreviousButtonCommand), typeof(ICommand), typeof(FluentPagerControl), new PropertyMetadata(null));

    /// <summary>Identifies the <see cref="NextButtonCommand"/> dependency property.</summary>
    public static readonly DependencyProperty NextButtonCommandProperty = DependencyProperty.Register(
        nameof(NextButtonCommand), typeof(ICommand), typeof(FluentPagerControl), new PropertyMetadata(null));

    /// <summary>Identifies the <see cref="LastButtonCommand"/> dependency property.</summary>
    public static readonly DependencyProperty LastButtonCommandProperty = DependencyProperty.Register(
        nameof(LastButtonCommand), typeof(ICommand), typeof(FluentPagerControl), new PropertyMetadata(null));

    /// <summary>Identifies the <see cref="FirstButtonStyle"/> dependency property.</summary>
    public static readonly DependencyProperty FirstButtonStyleProperty = DependencyProperty.Register(
        nameof(FirstButtonStyle), typeof(Style), typeof(FluentPagerControl), new PropertyMetadata(null));

    /// <summary>Identifies the <see cref="PreviousButtonStyle"/> dependency property.</summary>
    public static readonly DependencyProperty PreviousButtonStyleProperty = DependencyProperty.Register(
        nameof(PreviousButtonStyle), typeof(Style), typeof(FluentPagerControl), new PropertyMetadata(null));

    /// <summary>Identifies the <see cref="NextButtonStyle"/> dependency property.</summary>
    public static readonly DependencyProperty NextButtonStyleProperty = DependencyProperty.Register(
        nameof(NextButtonStyle), typeof(Style), typeof(FluentPagerControl), new PropertyMetadata(null));

    /// <summary>Identifies the <see cref="LastButtonStyle"/> dependency property.</summary>
    public static readonly DependencyProperty LastButtonStyleProperty = DependencyProperty.Register(
        nameof(LastButtonStyle), typeof(Style), typeof(FluentPagerControl), new PropertyMetadata(null));

    /// <summary>Identifies the <see cref="ButtonPanelAlwaysShowFirstLastPageIndex"/> dependency property.</summary>
    public static readonly DependencyProperty ButtonPanelAlwaysShowFirstLastPageIndexProperty = DependencyProperty.Register(
        nameof(ButtonPanelAlwaysShowFirstLastPageIndex), typeof(bool), typeof(FluentPagerControl),
        new PropertyMetadata(true, OnButtonPanelOptionsChanged));

    /// <summary>Identifies the <see cref="PrefixText"/> dependency property.</summary>
    public static readonly DependencyProperty PrefixTextProperty = DependencyProperty.Register(
        nameof(PrefixText), typeof(string), typeof(FluentPagerControl), new PropertyMetadata("Page"));

    /// <summary>Identifies the <see cref="SuffixText"/> dependency property.</summary>
    public static readonly DependencyProperty SuffixTextProperty = DependencyProperty.Register(
        nameof(SuffixText), typeof(string), typeof(FluentPagerControl), new PropertyMetadata("of"));

    private static readonly DependencyPropertyKey TemplateSettingsPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(TemplateSettings), typeof(FluentPagerControlTemplateSettings), typeof(FluentPagerControl),
        new PropertyMetadata(null));

    /// <summary>Identifies the read-only <see cref="TemplateSettings"/> dependency property.</summary>
    public static readonly DependencyProperty TemplateSettingsProperty = TemplateSettingsPropertyKey.DependencyProperty;

    private readonly FluentPagerControlTemplateSettings _templateSettings = new();
    private readonly List<Button> _numberButtons = [];
    private Button? _firstButton;
    private Button? _previousButton;
    private Button? _nextButton;
    private Button? _lastButton;
    private ComboBox? _comboBox;
    private NumberBox? _numberBox;
    private StackPanel? _boxPanels;
    private StackPanel? _numberPanelHost;
    private Rectangle? _numberPanelIndicator;
    private TextBlock? _suffixTextLabel;
    private TextBlock? _totalNumberOfPagesLabel;
    private Style? _appliedDefaultStyle;
    private bool _synchronizingInputs;
    private bool _normalizingSelection;
    private bool _updatingTemplateSettings;
    private bool _updatingNumberPanel;
    private bool _updatingIndicator;
    private bool _indicatorUpdateQueued;
    private bool _templateApplied;
    private bool _initialSelectionReported;

    /// <summary>Creates a pager and opts into the named default style without replacing an explicit style.</summary>
    public FluentPagerControl()
    {
        SetValue(TemplateSettingsPropertyKey, _templateSettings);
        KeyDown += OnKeyDownHandler;
        ApplyDefaultStyle();
        Loaded += OnLoaded;
    }

    /// <summary>Raised after the selected page settles, including the initial template application.</summary>
    public event EventHandler<FluentPagerControlSelectedIndexChangedEventArgs>? SelectedIndexChanged;

    /// <summary>Gets or sets which page input is displayed.</summary>
    public FluentPagerControlDisplayMode DisplayMode
    {
        get => (FluentPagerControlDisplayMode)GetValue(DisplayModeProperty)!;
        set => SetValue(DisplayModeProperty, value);
    }

    /// <summary>Gets or sets the finite page count. A negative value means an unbounded pager.</summary>
    public int NumberOfPages
    {
        get => (int)GetValue(NumberOfPagesProperty)!;
        set => SetValue(NumberOfPagesProperty, value);
    }

    /// <summary>Gets or sets the zero-based selected page index.</summary>
    public int SelectedPageIndex
    {
        get => (int)GetValue(SelectedPageIndexProperty)!;
        set => SetValue(SelectedPageIndexProperty, value);
    }

    /// <summary>Gets or sets first-button visibility.</summary>
    public FluentPagerControlButtonVisibility FirstButtonVisibility
    {
        get => (FluentPagerControlButtonVisibility)GetValue(FirstButtonVisibilityProperty)!;
        set => SetValue(FirstButtonVisibilityProperty, value);
    }

    /// <summary>Gets or sets previous-button visibility.</summary>
    public FluentPagerControlButtonVisibility PreviousButtonVisibility
    {
        get => (FluentPagerControlButtonVisibility)GetValue(PreviousButtonVisibilityProperty)!;
        set => SetValue(PreviousButtonVisibilityProperty, value);
    }

    /// <summary>Gets or sets next-button visibility.</summary>
    public FluentPagerControlButtonVisibility NextButtonVisibility
    {
        get => (FluentPagerControlButtonVisibility)GetValue(NextButtonVisibilityProperty)!;
        set => SetValue(NextButtonVisibilityProperty, value);
    }

    /// <summary>Gets or sets last-button visibility. Infinite mode always collapses this button.</summary>
    public FluentPagerControlButtonVisibility LastButtonVisibility
    {
        get => (FluentPagerControlButtonVisibility)GetValue(LastButtonVisibilityProperty)!;
        set => SetValue(LastButtonVisibilityProperty, value);
    }

    /// <summary>Gets or sets the command executed after first-page navigation.</summary>
    public ICommand? FirstButtonCommand
    {
        get => (ICommand?)GetValue(FirstButtonCommandProperty);
        set => SetValue(FirstButtonCommandProperty, value);
    }

    /// <summary>Gets or sets the command executed after previous-page navigation.</summary>
    public ICommand? PreviousButtonCommand
    {
        get => (ICommand?)GetValue(PreviousButtonCommandProperty);
        set => SetValue(PreviousButtonCommandProperty, value);
    }

    /// <summary>Gets or sets the command executed after next-page navigation.</summary>
    public ICommand? NextButtonCommand
    {
        get => (ICommand?)GetValue(NextButtonCommandProperty);
        set => SetValue(NextButtonCommandProperty, value);
    }

    /// <summary>Gets or sets the command executed after last-page navigation.</summary>
    public ICommand? LastButtonCommand
    {
        get => (ICommand?)GetValue(LastButtonCommandProperty);
        set => SetValue(LastButtonCommandProperty, value);
    }

    /// <summary>Gets or sets the style applied to the first-page button.</summary>
    public Style? FirstButtonStyle
    {
        get => (Style?)GetValue(FirstButtonStyleProperty);
        set => SetValue(FirstButtonStyleProperty, value);
    }

    /// <summary>Gets or sets the style applied to the previous-page button.</summary>
    public Style? PreviousButtonStyle
    {
        get => (Style?)GetValue(PreviousButtonStyleProperty);
        set => SetValue(PreviousButtonStyleProperty, value);
    }

    /// <summary>Gets or sets the style applied to the next-page button.</summary>
    public Style? NextButtonStyle
    {
        get => (Style?)GetValue(NextButtonStyleProperty);
        set => SetValue(NextButtonStyleProperty, value);
    }

    /// <summary>Gets or sets the style applied to the last-page button.</summary>
    public Style? LastButtonStyle
    {
        get => (Style?)GetValue(LastButtonStyleProperty);
        set => SetValue(LastButtonStyleProperty, value);
    }

    /// <summary>Gets or sets whether finite button-panel patterns retain the first and last pages.</summary>
    public bool ButtonPanelAlwaysShowFirstLastPageIndex
    {
        get => (bool)GetValue(ButtonPanelAlwaysShowFirstLastPageIndexProperty)!;
        set => SetValue(ButtonPanelAlwaysShowFirstLastPageIndexProperty, value);
    }

    /// <summary>Gets or sets text before the current-page input. The initial value is the invariant English "Page".</summary>
    public string PrefixText
    {
        get => (string)GetValue(PrefixTextProperty)!;
        set => SetValue(PrefixTextProperty, value);
    }

    /// <summary>Gets or sets text between the current page and total. The initial value is the invariant English "of".</summary>
    public string SuffixText
    {
        get => (string)GetValue(SuffixTextProperty)!;
        set => SetValue(SuffixTextProperty, value);
    }

    /// <summary>Gets the stable page and number-panel collections used by templates.</summary>
    public FluentPagerControlTemplateSettings TemplateSettings =>
        (FluentPagerControlTemplateSettings)GetValue(TemplateSettingsProperty)!;

    internal Button? NumberButtonFromPage(int pageIndex)
    {
        foreach (var button in _numberButtons)
        {
            if (button.Content is int pageNumber && pageNumber - 1 == pageIndex)
            {
                return button;
            }
        }

        return null;
    }

    /// <inheritdoc />
    protected override AutomationPeer? OnCreateAutomationPeer() => new FluentPagerControlAutomationPeer(this);

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _templateApplied = true;
        ReleaseTemplateParts();

        if (string.IsNullOrEmpty(PrefixText)) SetCurrentValue(PrefixTextProperty, "Page");
        if (string.IsNullOrEmpty(SuffixText)) SetCurrentValue(SuffixTextProperty, "of");

        _firstButton = GetTemplateChild("FirstPageButton") as Button;
        _previousButton = GetTemplateChild("PreviousPageButton") as Button;
        _nextButton = GetTemplateChild("NextPageButton") as Button;
        _lastButton = GetTemplateChild("LastPageButton") as Button;
        _boxPanels = GetTemplateChild("BoxPanels") as StackPanel;
        _comboBox = GetTemplateChild("ComboBoxDisplay") as ComboBox;
        _numberBox = GetTemplateChild("NumberBoxDisplay") as NumberBox;
        _numberPanelHost = GetTemplateChild("NumberPanelItemsRepeater") as StackPanel;
        _numberPanelIndicator = GetTemplateChild("NumberPanelCurrentPageIndicator") as Rectangle;
        _suffixTextLabel = GetTemplateChild("SuffixTextLabel") as TextBlock;
        _totalNumberOfPagesLabel = GetTemplateChild("TotalNumberOfPagesLabel") as TextBlock;

        if (_firstButton is not null)
        {
            _firstButton.Click -= OnFirstButtonClicked;
            _firstButton.Click += OnFirstButtonClicked;
            AutomationProperties.SetName(_firstButton, "First page");
        }

        if (_previousButton is not null)
        {
            _previousButton.Click -= OnPreviousButtonClicked;
            _previousButton.Click += OnPreviousButtonClicked;
            AutomationProperties.SetName(_previousButton, "Previous page");
        }

        if (_nextButton is not null)
        {
            _nextButton.Click -= OnNextButtonClicked;
            _nextButton.Click += OnNextButtonClicked;
            AutomationProperties.SetName(_nextButton, "Next page");
        }

        if (_lastButton is not null)
        {
            _lastButton.Click -= OnLastButtonClicked;
            _lastButton.Click += OnLastButtonClicked;
            AutomationProperties.SetName(_lastButton, "Last page");
        }

        if (_comboBox is not null)
        {
            _comboBox.ItemsSource = _templateSettings.Pages;
            _comboBox.SelectionChanged -= OnComboBoxSelectionChanged;
            _comboBox.SelectionChanged += OnComboBoxSelectionChanged;
            AutomationProperties.SetName(_comboBox, "Page");
        }

        if (_numberBox is not null)
        {
            _numberBox.ValueChanged -= OnNumberBoxValueChanged;
            _numberBox.ValueChanged += OnNumberBoxValueChanged;
            AutomationProperties.SetName(_numberBox, "Page");
        }

        if (_numberPanelIndicator is not null)
        {
            _numberPanelIndicator.IsHitTestVisible = false;
        }

        if (string.IsNullOrEmpty(AutomationProperties.GetName(this)))
        {
            AutomationProperties.SetName(this, "Pager");
        }

        UpdateTemplateSettings();
        SynchronizeInputs();
        UpdateVisualState();
        UpdateNavigationButtons();
        UpdateNumberPanelIndicator();

        // PagerControl.cpp:175 reports the initial template application as a transition from -1. A style
        // applied by the constructor must wait for Loaded so callers can subscribe before the initial report.
        if (IsLoaded) ReportInitialSelection();
    }

    /// <inheritdoc />
    protected override void OnTemplateChanged(ControlTemplate oldTemplate, ControlTemplate newTemplate)
    {
        ReleaseTemplateParts();
        base.OnTemplateChanged(oldTemplate, newTemplate);
    }

    private void OnLoaded(object sender, RoutedEventArgs args)
    {
        ApplyDefaultStyle();
        UpdateTemplateSettings();
        UpdateNumberPanelIndicator();
        if (_templateApplied) ReportInitialSelection();
    }

    private void ReleaseTemplateParts()
    {
        if (_firstButton is not null) _firstButton.Click -= OnFirstButtonClicked;
        if (_previousButton is not null) _previousButton.Click -= OnPreviousButtonClicked;
        if (_nextButton is not null) _nextButton.Click -= OnNextButtonClicked;
        if (_lastButton is not null) _lastButton.Click -= OnLastButtonClicked;
        if (_comboBox is not null)
        {
            _comboBox.SelectionChanged -= OnComboBoxSelectionChanged;
            _comboBox.ItemsSource = null;
        }

        if (_numberBox is not null) _numberBox.ValueChanged -= OnNumberBoxValueChanged;
        if (_numberPanelHost is not null)
        {
            _numberPanelHost.Children.Clear();
        }

        foreach (var button in _numberButtons) button.Click -= OnNumberButtonClick;
        _numberButtons.Clear();
        _templateSettings.NumberPanelItems.Clear();

        _firstButton = null;
        _previousButton = null;
        _nextButton = null;
        _lastButton = null;
        _comboBox = null;
        _numberBox = null;
        _boxPanels = null;
        _numberPanelHost = null;
        _numberPanelIndicator = null;
        _suffixTextLabel = null;
        _totalNumberOfPagesLabel = null;
    }

    private FluentPagerControlDisplayMode EffectiveDisplayMode => DisplayMode == FluentPagerControlDisplayMode.Auto
        ? NumberOfPages >= 0 && NumberOfPages < AutoComboBoxThreshold
            ? FluentPagerControlDisplayMode.ComboBox
            : FluentPagerControlDisplayMode.NumberBox
        : DisplayMode;

    private static void OnDisplayModeChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args) =>
        ((FluentPagerControl)sender).UpdateAfterOptionsChanged();

    private static void OnNumberOfPagesChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var pager = (FluentPagerControl)sender;
        var pages = pager.NumberOfPages;
        if (pages >= 0 && pages < pager.SelectedPageIndex)
        {
            pager.SetValue(SelectedPageIndexProperty, Math.Max(0, pages - 1));
        }

        pager.UpdateAfterOptionsChanged();
    }

    private static void OnSelectedPageIndexChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var pager = (FluentPagerControl)sender;
        if (pager._normalizingSelection)
        {
            pager.UpdateAfterOptionsChanged();
            return;
        }

        var requested = (int)args.NewValue!;
        var clamped = pager.Clamp(requested);
        if (clamped != requested)
        {
            var previous = (int)args.OldValue!;
            pager._normalizingSelection = true;
            try
            {
                pager.SetValue(SelectedPageIndexProperty, clamped);
            }
            finally
            {
                pager._normalizingSelection = false;
            }

            pager.RaiseSelectedIndexChanged(previous);
            return;
        }

        pager.UpdateAfterOptionsChanged();
        if (requested != (int)args.OldValue!)
        {
            pager.RaiseSelectedIndexChanged((int)args.OldValue!);
        }
    }

    private static void OnButtonVisibilityChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args) =>
        ((FluentPagerControl)sender).UpdateNavigationButtons();

    private static void OnButtonPanelOptionsChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args) =>
        ((FluentPagerControl)sender).UpdateTemplateSettings();

    private int Clamp(int index)
    {
        var pages = NumberOfPages;
        if (pages == 0) return 0;
        if (index < 0) return 0;
        if (pages > 0) return Math.Min(index, pages - 1);
        return Math.Min(index, MaximumInfinitePageIndex);
    }

    private void UpdateAfterOptionsChanged()
    {
        UpdateTemplateSettings();
        SynchronizeInputs();
        UpdateVisualState();
        UpdateNavigationButtons();
        UpdateNumberPanelIndicator();
    }

    private void UpdateTemplateSettings()
    {
        if (_updatingTemplateSettings) return;
        _updatingTemplateSettings = true;
        try
        {
            var mode = EffectiveDisplayMode;
            if (mode is FluentPagerControlDisplayMode.ComboBox or FluentPagerControlDisplayMode.Auto)
            {
                UpdatePages();
            }

            if (EffectiveDisplayMode == FluentPagerControlDisplayMode.ButtonPanel)
            {
                RebuildNumberPanel();
            }
        }
        finally
        {
            _updatingTemplateSettings = false;
        }
    }

    private void UpdatePages()
    {
        var pages = NumberOfPages;
        var desired = pages < 0 ? Math.Max(InfiniteComboBoxMinimum, _templateSettings.Pages.Count) : pages;
        while (_templateSettings.Pages.Count > desired)
        {
            _templateSettings.Pages.RemoveAt(_templateSettings.Pages.Count - 1);
        }

        while (_templateSettings.Pages.Count < desired)
        {
            _templateSettings.Pages.Add(_templateSettings.Pages.Count + 1);
        }
    }

    private void RebuildNumberPanel()
    {
        if (_updatingNumberPanel) return;
        _updatingNumberPanel = true;
        try
        {
            foreach (var button in _numberButtons) button.Click -= OnNumberButtonClick;
            _numberButtons.Clear();
            _numberPanelHost?.Children.Clear();
            _templateSettings.NumberPanelItems.Clear();

            var pages = NumberOfPages;
            var selected = SelectedPageIndex;
            if (pages < 0)
            {
                if (selected < 3)
                {
                    for (var page = 1; page <= 5; page++) AppendNumberButton(page);
                }
                else
                {
                    AppendNumberButton(1);
                    AppendEllipsis();
                    AppendNumberButton(selected);
                    AppendNumberButton(selected + 1);
                    AppendNumberButton(selected + 2);
                }
            }
            else if (pages < 8)
            {
                for (var page = 1; page <= pages; page++) AppendNumberButton(page);
            }
            else if (selected < 4)
            {
                for (var page = 1; page <= 5; page++) AppendNumberButton(page);
                if (ButtonPanelAlwaysShowFirstLastPageIndex)
                {
                    AppendEllipsis();
                    AppendNumberButton(pages);
                }
            }
            else if (selected >= pages - 4)
            {
                if (ButtonPanelAlwaysShowFirstLastPageIndex)
                {
                    AppendNumberButton(1);
                    AppendEllipsis();
                }

                for (var page = pages - 4; page <= pages; page++) AppendNumberButton(page);
            }
            else
            {
                if (ButtonPanelAlwaysShowFirstLastPageIndex)
                {
                    AppendNumberButton(1);
                    AppendEllipsis();
                }

                AppendNumberButton(selected);
                AppendNumberButton(selected + 1);
                AppendNumberButton(selected + 2);
                if (ButtonPanelAlwaysShowFirstLastPageIndex)
                {
                    AppendEllipsis();
                    AppendNumberButton(pages);
                }
            }
        }
        finally
        {
            _updatingNumberPanel = false;
        }

        UpdateNumberPanelIndicator();
        QueueNumberPanelIndicatorUpdate();
    }

    private void AppendNumberButton(int pageNumber)
    {
        var button = new Button
        {
            Content = pageNumber,
            Margin = new Thickness(0, 0, 5, 0),
            Style = TryFindResource(NumberButtonStyleKey) as Style,
        };
        button.Click += OnNumberButtonClick;
        AutomationProperties.SetName(button, $"Page {pageNumber}");
        button.SetValue(AutomationProperties.PositionInSetProperty, pageNumber);
        button.SetValue(AutomationProperties.SizeOfSetProperty, NumberOfPages < 0 ? 0 : NumberOfPages);
        _numberButtons.Add(button);
        _templateSettings.NumberPanelItems.Add(button);
        _numberPanelHost?.Children.Add(button);
    }

    private void AppendEllipsis()
    {
        var ellipsis = new TextBlock
        {
            Text = "…",
            Margin = new Thickness(0, 0, 5, 0),
            Style = TryFindResource(EllipsisStyleKey) as Style,
        };
        _templateSettings.NumberPanelItems.Add(ellipsis);
        _numberPanelHost?.Children.Add(ellipsis);
    }

    private void OnNumberButtonClick(object sender, RoutedEventArgs args)
    {
        if (sender is Button { Content: int pageNumber })
        {
            SelectedPageIndex = pageNumber - 1;
        }
    }

    private void SynchronizeInputs()
    {
        if (_synchronizingInputs) return;
        _synchronizingInputs = true;
        try
        {
            if (_comboBox is not null)
            {
                _comboBox.IsEnabled = NumberOfPages != 0;
                _comboBox.SelectedIndex = NumberOfPages == 0 || SelectedPageIndex >= _templateSettings.Pages.Count
                    ? -1
                    : SelectedPageIndex;
            }

            if (_numberBox is not null)
            {
                _numberBox.Minimum = 1;
                _numberBox.Maximum = NumberOfPages < 0 ? MaximumInfinitePageIndex + 1 : Math.Max(1, NumberOfPages);
                _numberBox.IsEnabled = NumberOfPages != 0;
                _numberBox.Value = SelectedPageIndex + 1;
            }
        }
        finally
        {
            _synchronizingInputs = false;
        }
    }

    private void OnComboBoxSelectionChanged(object sender, SelectionChangedEventArgs args)
    {
        if (!_synchronizingInputs && !_updatingTemplateSettings && sender is ComboBox comboBox && comboBox.SelectedIndex >= 0)
        {
            SelectedPageIndex = comboBox.SelectedIndex;
        }
    }

    private void OnNumberBoxValueChanged(object sender, EventArgs args)
    {
        if (_synchronizingInputs || NumberOfPages == 0 || sender is not NumberBox numberBox)
        {
            return;
        }

        var value = numberBox.Value;
        if (double.IsFinite(value))
        {
            SelectedPageIndex = (int)value - 1;
        }
    }

    private void UpdateVisualState()
    {
        var mode = EffectiveDisplayMode;
        var showBoxes = mode is not FluentPagerControlDisplayMode.ButtonPanel;
        if (_boxPanels is not null) _boxPanels.Visibility = showBoxes ? Visibility.Visible : Visibility.Collapsed;
        if (_comboBox is not null) _comboBox.Visibility = mode == FluentPagerControlDisplayMode.ComboBox ? Visibility.Visible : Visibility.Collapsed;
        if (_numberBox is not null) _numberBox.Visibility = mode == FluentPagerControlDisplayMode.NumberBox ? Visibility.Visible : Visibility.Collapsed;
        if (_numberPanelHost is not null) _numberPanelHost.Visibility = mode == FluentPagerControlDisplayMode.ButtonPanel ? Visibility.Visible : Visibility.Collapsed;

        var infinite = NumberOfPages < 0;
        if (_suffixTextLabel is not null) _suffixTextLabel.Visibility = infinite ? Visibility.Collapsed : Visibility.Visible;
        if (_totalNumberOfPagesLabel is not null)
        {
            _totalNumberOfPagesLabel.Text = NumberOfPages.ToString();
            _totalNumberOfPagesLabel.Visibility = infinite ? Visibility.Collapsed : Visibility.Visible;
        }
        if (mode != FluentPagerControlDisplayMode.ButtonPanel && _numberPanelIndicator is not null)
        {
            _numberPanelIndicator.Visibility = Visibility.Collapsed;
        }
    }

    private void UpdateNavigationButtons()
    {
        var pages = NumberOfPages;
        var selected = SelectedPageIndex;
        var empty = pages == 0;
        var atFirst = empty || selected == 0;
        var atLast = pages > 0 && selected >= pages - 1;
        var canNext = !empty && (pages < 0 ? selected < MaximumInfinitePageIndex : selected < pages - 1);
        var canLast = pages > 0 && selected < pages - 1;

        ApplyNavigationButton(_firstButton, FirstButtonVisibility, atFirst, !empty && !atFirst);
        ApplyNavigationButton(_previousButton, PreviousButtonVisibility, atFirst, !empty && !atFirst);
        ApplyNavigationButton(_nextButton, NextButtonVisibility, pages > 0 && atLast, canNext);
        ApplyNavigationButton(_lastButton, LastButtonVisibility, pages > 0 && atLast, canLast, forceCollapsed: pages < 0);
    }

    private static void ApplyNavigationButton(
        Button? button,
        FluentPagerControlButtonVisibility visibility,
        bool atEdge,
        bool canNavigate,
        bool forceCollapsed = false)
    {
        if (button is null) return;
        var hidden = visibility == FluentPagerControlButtonVisibility.HiddenOnEdge && atEdge;
        button.Visibility = forceCollapsed || visibility == FluentPagerControlButtonVisibility.Hidden
            ? Visibility.Collapsed
            : Visibility.Visible;
        button.Opacity = hidden ? 0 : 1;
        button.IsEnabled = canNavigate && !hidden;
    }

    private void OnFirstButtonClicked(object sender, RoutedEventArgs args)
    {
        if (NumberOfPages == 0 || SelectedPageIndex == 0) return;
        SelectedPageIndex = 0;
        FirstButtonCommand?.Execute(null);
    }

    private void OnPreviousButtonClicked(object sender, RoutedEventArgs args)
    {
        if (NumberOfPages == 0 || SelectedPageIndex == 0) return;
        SelectedPageIndex = Math.Max(0, SelectedPageIndex - 1);
        PreviousButtonCommand?.Execute(null);
    }

    private void OnNextButtonClicked(object sender, RoutedEventArgs args)
    {
        var pages = NumberOfPages;
        if (pages == 0 || (pages > 0 && SelectedPageIndex >= pages - 1) || SelectedPageIndex >= MaximumInfinitePageIndex)
        {
            return;
        }

        SelectedPageIndex++;
        NextButtonCommand?.Execute(null);
    }

    private void OnLastButtonClicked(object sender, RoutedEventArgs args)
    {
        var pages = NumberOfPages;
        if (pages <= 0 || SelectedPageIndex >= pages - 1) return;
        SelectedPageIndex = pages - 1;
        LastButtonCommand?.Execute(null);
    }

    private void QueueNumberPanelIndicatorUpdate()
    {
        if (_indicatorUpdateQueued) return;
        _indicatorUpdateQueued = true;
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () =>
        {
            _indicatorUpdateQueued = false;
            UpdateNumberPanelIndicator();
        });
    }

    private void UpdateNumberPanelIndicator()
    {
        if (_updatingIndicator || _numberPanelHost is null || _numberPanelIndicator is null) return;
        if (EffectiveDisplayMode != FluentPagerControlDisplayMode.ButtonPanel || _numberPanelHost.Visibility != Visibility.Visible)
        {
            _numberPanelIndicator.Visibility = Visibility.Collapsed;
            return;
        }

        var selectedButton = NumberButtonFromPage(SelectedPageIndex);
        if (selectedButton is null || selectedButton.ActualWidth <= 0)
        {
            _numberPanelIndicator.Visibility = Visibility.Collapsed;
            return;
        }

        _updatingIndicator = true;
        try
        {
            var transform = selectedButton.TransformToVisual(_numberPanelHost);
            if (transform is null)
            {
                _numberPanelIndicator.Visibility = Visibility.Collapsed;
                return;
            }

            var position = transform.Transform(new Point(0, 0));
            _numberPanelIndicator.Margin = new Thickness(position.X, 0, 0, 0);
            _numberPanelIndicator.Width = selectedButton.ActualWidth;
            _numberPanelIndicator.Visibility = Visibility.Visible;
        }
        finally
        {
            _updatingIndicator = false;
        }
    }

    private void OnKeyDownHandler(object sender, KeyEventArgs args)
    {
        if (args.Key is not (Key.Left or Key.Right)) return;
        if (args.Source is NumberBox || args.OriginalSource is NumberBox ||
            _numberBox?.IsKeyboardFocusWithin == true || _comboBox?.IsKeyboardFocusWithin == true)
        {
            return;
        }

        var current = args.Source as UIElement ?? Keyboard.FocusedElement as UIElement ?? this;
        KeyboardNavigation.MoveFocus(current, args.Key == Key.Left
            ? FocusNavigationDirection.Left
            : FocusNavigationDirection.Right);
        args.Handled = true;
    }

    private void ReportInitialSelection()
    {
        if (_initialSelectionReported) return;
        _initialSelectionReported = true;
        RaiseSelectedIndexChanged(-1);
    }

    private void RaiseSelectedIndexChanged(int previousPageIndex)
    {
        UIElementAutomationPeer.FromElement(this)?.RaiseAutomationEvent(AutomationEvents.SelectionPatternOnInvalidated);
        SelectedIndexChanged?.Invoke(
            this, new FluentPagerControlSelectedIndexChangedEventArgs(previousPageIndex, SelectedPageIndex));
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
}
