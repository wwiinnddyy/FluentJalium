using System.Windows.Input;
using FluentJalium.Controls.Navigation;
using FluentJalium.Tests.Pixel;
using FluentJalium.Themes;
using Jalium.UI;
using Jalium.UI.Automation;
using Jalium.UI.Automation.Peers;
using Jalium.UI.Automation.Provider;
using Jalium.UI.Controls;
using Jalium.UI.Input;
using Jalium.UI.Media;
using Jalium.UI.Shapes;

namespace FluentJalium.Tests;

/// <summary>
/// Contract and realized-tree tests for the PagerControl foundation. These are in-process assertions, not visual
/// parity or hardware-input evidence; pointer/touch painting and physical keyboard traversal remain separate gates.
/// </summary>
[Collection(AstraThemeRuntimeCollection.Name)]
public sealed class AstraPagerControlTests
{
    private readonly AstraThemeRuntimeFixture _fixture;

    public AstraPagerControlTests(AstraThemeRuntimeFixture fixture)
    {
        _fixture = fixture;
        _fixture.Run(() =>
        {
            FluentThemeManager.ApplyTheme(FluentThemeVariant.Light);
            FluentThemeManager.ApplyAccent(null);
        });
    }

    [Fact]
    public void The_default_template_exposes_the_upstream_parts_and_native_inputs()
    {
        _fixture.Run(() =>
        {
            var pager = Pager(5);
            Assert.NotNull(PixelHarness.Named(pager, "RootGrid"));
            Assert.NotNull(Named<Button>(pager, "FirstPageButton"));
            Assert.NotNull(Named<Button>(pager, "PreviousPageButton"));
            Assert.NotNull(Named<Button>(pager, "NextPageButton"));
            Assert.NotNull(Named<Button>(pager, "LastPageButton"));
            Assert.NotNull(Named<StackPanel>(pager, "BoxPanels"));
            Assert.IsType<ComboBox>(Named<ComboBox>(pager, "ComboBoxDisplay"));
            Assert.IsType<NumberBox>(Named<NumberBox>(pager, "NumberBoxDisplay"));
            Assert.IsType<StackPanel>(Named<StackPanel>(pager, "NumberPanelItemsRepeater"));
            Assert.IsType<Rectangle>(Named<Rectangle>(pager, "NumberPanelCurrentPageIndicator"));
            Assert.Equal("Page", pager.PrefixText);
            Assert.Equal("of", pager.SuffixText);
        });
    }

    [Fact]
    public void Selection_events_keep_upstreams_previous_and_new_zero_based_indices()
    {
        _fixture.Run(() =>
        {
            var pager = new FluentPagerControl { NumberOfPages = 5 };
            var changes = new List<(int Previous, int New)>();
            pager.SelectedIndexChanged += (_, args) => changes.Add((args.PreviousPageIndex, args.NewPageIndex));
            PixelHarness.Build(pager, 520, 64);

            Assert.Equal(new[] { (-1, 0) }, changes);
            pager.NumberOfPages = 10;
            Assert.Single(changes);
            pager.SelectedPageIndex = 9;
            pager.SelectedPageIndex = 4;
            Assert.Equal(new[] { (-1, 0), (0, 9), (9, 4) }, changes);
        });
    }

    [Fact]
    public void Invalid_selection_writes_clamp_and_raise_once_with_accurate_indices()
    {
        _fixture.Run(() =>
        {
            var pager = Pager(5);
            var changes = new List<(int Previous, int New)>();
            pager.SelectedIndexChanged += (_, args) => changes.Add((args.PreviousPageIndex, args.NewPageIndex));

            pager.SelectedPageIndex = 99;
            Assert.Equal(4, pager.SelectedPageIndex);
            Assert.Equal(new[] { (0, 4) }, changes);

            pager.SelectedPageIndex = 99;
            Assert.Equal(new[] { (0, 4), (4, 4) }, changes);

            pager.SelectedPageIndex = -8;
            Assert.Equal(0, pager.SelectedPageIndex);
            Assert.Equal(new[] { (0, 4), (4, 4), (4, 0) }, changes);
        });
    }

    [Fact]
    public void Reducing_the_page_count_clamps_selection_and_zero_pages_disables_navigation()
    {
        _fixture.Run(() =>
        {
            var pager = Pager(5);
            pager.SelectedPageIndex = 4;
            pager.NumberOfPages = 3;
            Assert.Equal(2, pager.SelectedPageIndex);
            Assert.False(Named<Button>(pager, "NextPageButton")!.IsEnabled);

            pager.NumberOfPages = 0;
            Assert.Equal(0, pager.SelectedPageIndex);
            Assert.Equal(-1, Named<ComboBox>(pager, "ComboBoxDisplay")!.SelectedIndex);
            Assert.False(Named<ComboBox>(pager, "ComboBoxDisplay")!.IsEnabled);
            Assert.False(Named<NumberBox>(pager, "NumberBoxDisplay")!.IsEnabled);
            Assert.False(Named<Button>(pager, "PreviousPageButton")!.IsEnabled);
            Assert.False(Named<Button>(pager, "NextPageButton")!.IsEnabled);
            Assert.False(Named<Button>(pager, "LastPageButton")!.IsEnabled);
        });
    }

    [Fact]
    public void Auto_mode_switches_at_ten_finite_pages_and_infinity_uses_numberbox()
    {
        _fixture.Run(() =>
        {
            var pager = Pager(9);
            var comboBox = Named<ComboBox>(pager, "ComboBoxDisplay");
            var numberBox = Named<NumberBox>(pager, "NumberBoxDisplay");
            Assert.Equal(Visibility.Visible, comboBox.Visibility);
            Assert.Equal(Visibility.Collapsed, numberBox.Visibility);

            pager.NumberOfPages = 10;
            PixelHarness.Settle(4);
            Assert.Equal(Visibility.Collapsed, comboBox.Visibility);
            Assert.Equal(Visibility.Visible, numberBox.Visibility);

            pager.NumberOfPages = -1;
            PixelHarness.Settle(4);
            Assert.Equal(Visibility.Visible, numberBox.Visibility);
            Assert.Equal((double)int.MaxValue - 1, numberBox.Maximum);
            Assert.Equal(Visibility.Collapsed, Named<TextBlock>(pager, "SuffixTextLabel")!.Visibility);
            Assert.Equal(Visibility.Collapsed, Named<TextBlock>(pager, "TotalNumberOfPagesLabel")!.Visibility);
            Assert.Equal(Visibility.Collapsed, Named<Button>(pager, "LastPageButton")!.Visibility);
        });
    }

    [Fact]
    public void Explicit_display_modes_select_their_native_part()
    {
        _fixture.Run(() =>
        {
            var pager = Pager(20, FluentPagerControlDisplayMode.ComboBox);
            Assert.Equal(Visibility.Visible, Named<ComboBox>(pager, "ComboBoxDisplay")!.Visibility);
            Assert.Equal(Visibility.Collapsed, Named<StackPanel>(pager, "NumberPanelItemsRepeater")!.Visibility);

            pager.DisplayMode = FluentPagerControlDisplayMode.NumberBox;
            PixelHarness.Settle(4);
            Assert.Equal(Visibility.Collapsed, Named<ComboBox>(pager, "ComboBoxDisplay")!.Visibility);
            Assert.Equal(Visibility.Visible, Named<NumberBox>(pager, "NumberBoxDisplay")!.Visibility);

            pager.DisplayMode = FluentPagerControlDisplayMode.ButtonPanel;
            PixelHarness.Settle(4);
            Assert.Equal(Visibility.Collapsed, Named<StackPanel>(pager, "BoxPanels")!.Visibility);
            Assert.Equal(Visibility.Visible, Named<StackPanel>(pager, "NumberPanelItemsRepeater")!.Visibility);
        });
    }

    [Fact]
    public void Template_settings_pages_are_one_based_and_infinity_preserves_a_larger_collection()
    {
        _fixture.Run(() =>
        {
            var pager = Pager(5, FluentPagerControlDisplayMode.ComboBox);
            Assert.Equal(Enumerable.Range(1, 5), pager.TemplateSettings.Pages.Cast<int>());

            pager.NumberOfPages = -1;
            Assert.Equal(Enumerable.Range(1, 100), pager.TemplateSettings.Pages.Cast<int>());
            pager.NumberOfPages = 200;
            Assert.Equal(200, pager.TemplateSettings.Pages.Count);
            pager.NumberOfPages = -1;
            Assert.Equal(Enumerable.Range(1, 200), pager.TemplateSettings.Pages.Cast<int>());
        });
    }

    [Fact]
    public void Numberbox_uses_one_based_values_and_clamps_both_ends()
    {
        _fixture.Run(() =>
        {
            var pager = Pager(5, FluentPagerControlDisplayMode.NumberBox);
            var numberBox = Named<NumberBox>(pager, "NumberBoxDisplay");
            Assert.Equal(1d, numberBox.Minimum);
            Assert.Equal(5d, numberBox.Maximum);
            Assert.Equal(1d, numberBox.Value);

            numberBox.Value = 3;
            Assert.Equal(2, pager.SelectedPageIndex);
            numberBox.Value = 100;
            Assert.Equal(4, pager.SelectedPageIndex);
            Assert.Equal(5d, numberBox.Value);
            numberBox.Value = -100;
            Assert.Equal(0, pager.SelectedPageIndex);
            Assert.Equal(1d, numberBox.Value);

            pager.NumberOfPages = -1;
            numberBox.Value = 10000;
            Assert.Equal(9999, pager.SelectedPageIndex);
        });
    }

    [Fact]
    public void Combobox_selection_maps_directly_to_the_zero_based_page_index()
    {
        _fixture.Run(() =>
        {
            var pager = Pager(5, FluentPagerControlDisplayMode.ComboBox);
            var comboBox = Named<ComboBox>(pager, "ComboBoxDisplay");
            Assert.Same(pager.TemplateSettings.Pages, comboBox.ItemsSource);
            comboBox.SelectedIndex = 2;
            Assert.Equal(2, pager.SelectedPageIndex);
            Assert.Equal(3, Assert.IsType<int>(comboBox.SelectedItem));
            pager.SelectedPageIndex = 4;
            Assert.Equal(4, comboBox.SelectedIndex);
        });
    }

    [Fact]
    public void Numeric_buttons_select_pages_and_carry_upstream_uia_metadata()
    {
        _fixture.Run(() =>
        {
            var pager = Pager(5, FluentPagerControlDisplayMode.ButtonPanel);
            var button = pager.NumberButtonFromPage(2)!;
            Assert.Equal(3, button.GetValue(AutomationProperties.PositionInSetProperty));
            Assert.Equal(5, button.GetValue(AutomationProperties.SizeOfSetProperty));
            Assert.Equal("Page 3", AutomationProperties.GetName(button));
            Assert.Equal(32d, button.MinWidth);
            Assert.Equal(20d, button.MinHeight);

            Invoke(button);
            Assert.Equal(2, pager.SelectedPageIndex);
            Assert.Equal(5, Assert.IsType<StackPanel>(PixelHarness.Named(pager, "NumberPanelItemsRepeater")).Children.Count);
        });
    }

    [Fact]
    public void Finite_button_panel_patterns_follow_the_upstream_interaction_sequences()
    {
        _fixture.Run(() =>
        {
            var pager = Pager(100, FluentPagerControlDisplayMode.ButtonPanel);
            Assert.Equal("12345…100", PanelText(pager));
            pager.SelectedPageIndex = 4;
            Assert.Equal("1…456…100", PanelText(pager));
            pager.SelectedPageIndex = 5;
            Assert.Equal("1…567…100", PanelText(pager));
            pager.SelectedPageIndex = 95;
            Assert.Equal("1…959697…100", PanelText(pager));
            pager.SelectedPageIndex = 99;
            Assert.Equal("1…96979899100", PanelText(pager));

            pager.ButtonPanelAlwaysShowFirstLastPageIndex = false;
            pager.SelectedPageIndex = 4;
            Assert.Equal("456", PanelText(pager));
            pager.SelectedPageIndex = 99;
            Assert.Equal("96979899100", PanelText(pager));
        });
    }

    [Fact]
    public void Infinite_button_panel_grows_from_five_pages_to_the_current_three_page_window()
    {
        _fixture.Run(() =>
        {
            var pager = Pager(-1, FluentPagerControlDisplayMode.ButtonPanel);
            Assert.Equal("12345", PanelText(pager));
            pager.SelectedPageIndex = 2;
            Assert.Equal("12345", PanelText(pager));
            pager.SelectedPageIndex = 3;
            Assert.Equal("1…345", PanelText(pager));
            pager.SelectedPageIndex = 10;
            Assert.Equal("1…101112", PanelText(pager));
        });
    }

    [Fact]
    public void Navigation_moves_one_page_disables_ends_and_executes_commands()
    {
        _fixture.Run(() =>
        {
            var command = new RecordingCommand();
            var pager = new FluentPagerControl
            {
                NumberOfPages = 3,
                NextButtonCommand = command,
                Width = 520,
                Height = 64,
            };
            PixelHarness.Build(pager, 520, 64);
            var previous = Named<Button>(pager, "PreviousPageButton")!;
            var next = Named<Button>(pager, "NextPageButton")!;
            var last = Named<Button>(pager, "LastPageButton")!;

            Assert.False(previous.IsEnabled);
            Assert.True(next.IsEnabled);
            Invoke(next);
            Assert.Equal(1, pager.SelectedPageIndex);
            Assert.Equal(1, command.ExecutionCount);
            Assert.Null(command.LastParameter);
            Invoke(previous);
            Assert.Equal(0, pager.SelectedPageIndex);
            Invoke(last);
            Assert.Equal(2, pager.SelectedPageIndex);
            Assert.True(previous.IsEnabled);
            Assert.False(next.IsEnabled);
            Assert.False(last.IsEnabled);
        });
    }

    [Fact]
    public void Visibility_modes_collapse_or_hold_the_edge_slot()
    {
        _fixture.Run(() =>
        {
            var pager = Pager(3);
            var first = Named<Button>(pager, "FirstPageButton")!;
            pager.FirstButtonVisibility = FluentPagerControlButtonVisibility.Hidden;
            Assert.Equal(Visibility.Collapsed, first.Visibility);

            pager.FirstButtonVisibility = FluentPagerControlButtonVisibility.HiddenOnEdge;
            Assert.Equal(Visibility.Visible, first.Visibility);
            Assert.Equal(0d, first.Opacity);
            Assert.False(first.IsEnabled);

            pager.SelectedPageIndex = 1;
            Assert.Equal(1d, first.Opacity);
            Assert.True(first.IsEnabled);
        });
    }

    [Fact]
    public void The_current_page_indicator_tracks_the_realized_selected_button()
    {
        _fixture.Run(() =>
        {
            var pager = Pager(100, FluentPagerControlDisplayMode.ButtonPanel);
            pager.SelectedPageIndex = 50;
            PixelHarness.Settle(8);
            var selected = pager.NumberButtonFromPage(50)!;
            var host = Named<StackPanel>(pager, "NumberPanelItemsRepeater");
            var indicator = Named<Rectangle>(pager, "NumberPanelCurrentPageIndicator");
            Assert.True(selected.ActualWidth > 0);
            Assert.Equal(Visibility.Visible, host.Visibility);
            Assert.NotNull(selected.TransformToVisual(host));
            Assert.Equal(Visibility.Visible, indicator.Visibility);
            Assert.Equal(selected.ActualWidth, indicator.Width, 1);
            Assert.True(indicator.Margin.Left > 0);
            Assert.Equal(2d, indicator.Height);
            Assert.Same(Resource("AccentFillColorDefaultBrush"), indicator.Fill);
        });
    }

    [Fact]
    public void The_automation_peer_exposes_the_upstream_single_selection_contract()
    {
        _fixture.Run(() =>
        {
            var pager = Pager(5);
            var peer = Assert.IsType<FluentPagerControlAutomationPeer>(pager.GetAutomationPeer());
            var selection = Assert.IsAssignableFrom<ISelectionProvider>(peer);
            Assert.False(selection.CanSelectMultiple);
            Assert.True(selection.IsSelectionRequired);
            Assert.Empty(selection.GetSelection());
            Assert.Same(peer, peer.GetPattern(PatternInterface.Selection));
        });
    }

    [Fact]
    public void An_application_supplied_automation_name_survives_template_application()
    {
        _fixture.Run(() =>
        {
            var pager = new FluentPagerControl { NumberOfPages = 5, Width = 520, Height = 64 };
            AutomationProperties.SetName(pager, "Results pager");
            PixelHarness.Build(pager, 520, 64);
            Assert.Equal("Results pager", AutomationProperties.GetName(pager));
        });
    }

    [Fact]
    public void Arrow_keys_are_handled_outside_native_text_input()
    {
        _fixture.Run(() =>
        {
            var pager = Pager(5, FluentPagerControlDisplayMode.ButtonPanel);
            var first = pager.NumberButtonFromPage(0)!;
            first.Focus();
            Assert.True(first.IsKeyboardFocused);
            var args = RaiseKey(first, Key.Right);
            Assert.True(args.Handled);

            pager.DisplayMode = FluentPagerControlDisplayMode.NumberBox;
            PixelHarness.Settle(4);
            var numberBox = Named<NumberBox>(pager, "NumberBoxDisplay");
            numberBox.Focus();
            Assert.True(numberBox.IsKeyboardFocused);
            RaiseKey(numberBox, Key.Left);
            RaiseKey(numberBox, Key.Right);
            Assert.Equal(0, pager.SelectedPageIndex);
        });
    }

    [Fact]
    public void An_explicit_style_is_never_replaced_by_the_named_default()
    {
        _fixture.Run(() =>
        {
            var style = new Style(typeof(FluentPagerControl));
            var pager = new FluentPagerControl { Style = style };
            PixelHarness.Build(pager, 520, 64);
            Assert.Same(style, pager.Style);
        });
    }

    private static FluentPagerControl Pager(
        int pages,
        FluentPagerControlDisplayMode mode = FluentPagerControlDisplayMode.Auto,
        bool build = true)
    {
        var pager = new FluentPagerControl
        {
            NumberOfPages = pages,
            DisplayMode = mode,
            Width = 520,
            Height = 64,
        };
        if (build) PixelHarness.Build(pager, 520, 64);
        return pager;
    }

    private static T Named<T>(FluentPagerControl pager, string name) where T : FrameworkElement =>
        (T)PixelHarness.Named(pager, name)!;

    private static string PanelText(FluentPagerControl pager)
    {
        var host = Named<StackPanel>(pager, "NumberPanelItemsRepeater");
        var text = new System.Text.StringBuilder();
        for (var index = 0; index < host.Children.Count; index++)
        {
            var child = host.Children[index];
            text.Append(child switch
            {
                Button button => button.Content?.ToString(),
                TextBlock textBlock => textBlock.Text,
                _ => string.Empty,
            });
        }

        return text.ToString();
    }

    private static void Invoke(Button button) => ((IInvokeProvider)new ButtonAutomationPeer(button)).Invoke();

    private static object? Resource(string key) => Application.Current?.TryFindResource(key);

    private static KeyEventArgs RaiseKey(UIElement element, Key key)
    {
        var args = new KeyEventArgs(Keyboard.PrimaryDevice, new TestPresentationSource(), 0, key)
        {
            RoutedEvent = Keyboard.KeyDownEvent,
            Source = element,
        };
        element.RaiseEvent(args);
        return args;
    }

    private sealed class RecordingCommand : ICommand
    {
        public int ExecutionCount { get; private set; }
        public object? LastParameter { get; private set; }
        public event EventHandler? CanExecuteChanged;
        public bool CanExecute(object? parameter) => true;
        public void Execute(object? parameter)
        {
            ExecutionCount++;
            LastParameter = parameter;
            CanExecuteChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private sealed class TestPresentationSource : PresentationSource
    {
        public override Visual? RootVisual { get; set; }
        public override bool IsDisposed => false;
        protected override Jalium.UI.Media.CompositionTarget? GetCompositionTargetCore() => null;
    }
}
