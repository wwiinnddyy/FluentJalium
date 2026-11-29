using System.Collections.ObjectModel;
using FluentJalium.Controls.Navigation;
using FluentJalium.Tests.Pixel;
using FluentJalium.Themes;
using Jalium.UI;
using Jalium.UI.Controls;
using Jalium.UI.Controls.Primitives;
using Jalium.UI.Input;
using Jalium.UI.Markup;
using Jalium.UI.Media;
using Jalium.UI.Shapes;
using ShapePath = Jalium.UI.Shapes.Path;

namespace FluentJalium.Tests;

/// <summary>
/// Exercises the non-virtualizing annotation foundation through the embedded style and theme fixture.
/// </summary>
[Collection(AstraThemeRuntimeCollection.Name)]
public sealed class AstraAnnotatedScrollBarTests : IDisposable
{
    private readonly AstraThemeRuntimeFixture _fixture;
    private readonly List<FluentAnnotatedScrollBar> _mountedBars = [];

    public AstraAnnotatedScrollBarTests(AstraThemeRuntimeFixture fixture)
    {
        _fixture = fixture;
        _fixture.Run(() =>
        {
            FluentThemeManager.ApplyTheme(FluentThemeVariant.Light);
            FluentThemeManager.ApplyAccent(null);
        });
    }

    [Fact]
    public void Defaults_match_upstream_and_labels_are_observable()
    {
        _fixture.Run(() =>
        {
            var bar = new FluentAnnotatedScrollBar();
            Assert.Equal(0d, bar.Minimum);
            Assert.Equal(0d, bar.Maximum);
            Assert.Equal(0d, bar.Value);
            Assert.Equal(0d, bar.SmallChange);
            Assert.Equal(0d, bar.ViewportSize);
            Assert.False(bar.IsScrollable);
            Assert.False(bar.IsTabStop);
            Assert.IsType<ObservableCollection<FluentAnnotatedScrollBarLabel>>(bar.Labels);
            Assert.Empty(bar.Labels);
        });
    }

    [Fact]
    public void SetValues_validates_clamps_and_preserves_current_value_storage()
    {
        _fixture.Run(() =>
        {
            var bar = new FluentAnnotatedScrollBar();
            bar.SetValues(10, 110, 500, 100);
            Assert.Equal(10d, bar.Minimum);
            Assert.Equal(110d, bar.Maximum);
            Assert.Equal(110d, bar.Value);
            Assert.Equal(100d, bar.ViewportSize);
            Assert.Same(DependencyProperty.UnsetValue, bar.ReadLocalValue(RangeBase.ValueProperty));

            bar.SetValues(20, 80, -50, 0);
            Assert.Equal(20d, bar.Value);
            Assert.Throws<ArgumentException>(() => bar.SetValues(10, 0, 0, 0));
            Assert.Throws<ArgumentException>(() => bar.SetValues(0, 10, 0, -1));
            Assert.Throws<ArgumentException>(() => bar.SetValues(0, 10, double.NaN, 0));
            Assert.Throws<ArgumentException>(() => bar.ViewportSize = -1);

            bar.Value = 1000;
            Assert.Equal(80d, bar.Value);
        });
    }

    [Fact]
    public void The_embedded_style_realizes_all_upstream_parts_and_non_virtualized_presenters()
    {
        _fixture.Run(() =>
        {
            var labels = new[]
            {
                new FluentAnnotatedScrollBarLabel("First", 0),
                new FluentAnnotatedScrollBarLabel("Second", 50),
                new FluentAnnotatedScrollBarLabel("Third", 100),
            };
            var bar = Mount(labels);
            var grid = Part<Grid>(bar, "PART_LabelsGrid");

            Assert.IsType<Grid>(Part<Grid>(bar, "PART_RootGrid"));
            Assert.IsType<Grid>(Part<Grid>(bar, "PART_VerticalGrid"));
            Assert.IsType<Border>(Part<Border>(bar, "PART_VerticalThumb"));
            Assert.IsType<Border>(Part<Border>(bar, "PART_VerticalThumbGhost"));
            Assert.IsType<Border>(Part<Border>(bar, "PART_ToolTipRail"));
            Assert.IsType<RepeatButton>(Part<RepeatButton>(bar, "PART_VerticalIncrementRepeatButton"));
            Assert.IsType<RepeatButton>(Part<RepeatButton>(bar, "PART_VerticalDecrementRepeatButton"));
            Assert.NotNull(PixelHarness.Descendant<ShapePath>(Part<RepeatButton>(bar, "PART_VerticalIncrementRepeatButton")));
            Assert.NotNull(PixelHarness.Descendant<ShapePath>(Part<RepeatButton>(bar, "PART_VerticalDecrementRepeatButton")));

            var toolTip = Assert.IsType<ToolTip>(ToolTipService.GetToolTip(Part<Border>(bar, "PART_ToolTipRail")));
            var presenter = Assert.IsType<ContentPresenter>(toolTip.Content);
            Assert.Equal("PART_TooltipContentPresenter", presenter.Name);
            Assert.NotNull(presenter.ContentTemplate);

            Assert.Equal(labels.Length, grid.Children.Count);
            for (var index = 0; index < labels.Length; index++)
            {
                var container = Assert.IsType<ContentPresenter>(grid.Children[index]);
                Assert.Same(labels[index], container.Content);
                Assert.Same(bar.LabelTemplate, container.ContentTemplate);
                Assert.Equal(HorizontalAlignment.Right, container.HorizontalAlignment);
            }
        });
    }

    [Fact]
    public void Observable_changes_rebuild_all_labels_and_plain_lists_require_reassignment()
    {
        _fixture.Run(() =>
        {
            var bar = Mount();
            var grid = Part<Grid>(bar, "PART_LabelsGrid");
            var observable = Assert.IsType<ObservableCollection<FluentAnnotatedScrollBarLabel>>(bar.Labels);
            observable.Add(new FluentAnnotatedScrollBarLabel("One", 0));
            observable.Add(new FluentAnnotatedScrollBarLabel("Two", 50));
            Assert.Equal(2, grid.Children.Count);
            observable.Clear();
            Assert.Empty(grid.Children);

            var plain = new List<FluentAnnotatedScrollBarLabel> { new("Three", 0) };
            bar.Labels = plain;
            Assert.Single(grid.Children);
            plain.Add(new FluentAnnotatedScrollBarLabel("Four", 50));
            Assert.Single(grid.Children);
            bar.Labels = plain.ToList();
            Assert.Equal(2, grid.Children.Count);
        });
    }

    [Fact]
    public void A_custom_label_template_reaches_every_generated_presenter()
    {
        _fixture.Run(() =>
        {
            var template = new DataTemplate();
            template.SetVisualTree(() => new Border { Width = 44, Height = 10 });
            var bar = Mount(
                [new FluentAnnotatedScrollBarLabel("One", 0), new FluentAnnotatedScrollBarLabel("Two", 100)],
                labelTemplate: template);
            var grid = Part<Grid>(bar, "PART_LabelsGrid");
            Assert.All(grid.Children.Cast<UIElement>(), child => Assert.Same(template, Assert.IsType<ContentPresenter>(child).ContentTemplate));
            Assert.All(grid.Children.Cast<UIElement>(), child => Assert.NotNull(PixelHarness.Descendant<Border>(child)));
        });
    }

    [Fact]
    public void Marker_offsets_use_the_upstream_factor_and_raw_value()
    {
        _fixture.Run(() =>
        {
            var bar = Mount(value: 50, viewport: 100);
            var grid = Part<Grid>(bar, "PART_LabelsGrid");
            var thumb = Part<Border>(bar, "PART_VerticalThumb");
            Assert.Equal(168d, grid.ActualHeight, 1);
            Assert.Equal(3d, thumb.ActualHeight, 1);
            Assert.Equal(41.25d, thumb.Margin.Top, 3);

            // Upstream multiplies Value directly; it does not subtract Minimum.
            bar.SetValues(10, 110, 60, 100);
            Assert.Equal(49.5d, thumb.Margin.Top, 3);
        });
    }

    [Fact]
    public void Collision_policy_keeps_the_bottom_label_and_preserves_the_first_except_against_last()
    {
        _fixture.Run(() =>
        {
            var template = FixedHeightLabelTemplate(10);
            var pair = Mount(
                [new FluentAnnotatedScrollBarLabel("First", 0), new FluentAnnotatedScrollBarLabel("Last", 0)],
                labelTemplate: template);
            var pairGrid = Part<Grid>(pair, "PART_LabelsGrid");
            Assert.Equal(Visibility.Collapsed, ((FrameworkElement)pairGrid.Children[0]).Visibility);
            Assert.Equal(Visibility.Visible, ((FrameworkElement)pairGrid.Children[1]).Visibility);

            var trio = Mount(
                [
                    new FluentAnnotatedScrollBarLabel("First", 0),
                    new FluentAnnotatedScrollBarLabel("Middle", 0),
                    new FluentAnnotatedScrollBarLabel("Last", 100),
                ],
                labelTemplate: template);
            var trioGrid = Part<Grid>(trio, "PART_LabelsGrid");
            Assert.Equal(Visibility.Visible, ((FrameworkElement)trioGrid.Children[0]).Visibility);
            Assert.Equal(Visibility.Collapsed, ((FrameworkElement)trioGrid.Children[1]).Visibility);
            Assert.Equal(Visibility.Visible, ((FrameworkElement)trioGrid.Children[2]).Visibility);

            var bounds = Mount(
                [
                    new FluentAnnotatedScrollBarLabel("Before", -10),
                    new FluentAnnotatedScrollBarLabel("Inside", 50),
                    new FluentAnnotatedScrollBarLabel("After", 200),
                ],
                labelTemplate: template);
            var boundsGrid = Part<Grid>(bounds, "PART_LabelsGrid");
            Assert.Equal(Visibility.Collapsed, ((FrameworkElement)boundsGrid.Children[0]).Visibility);
            Assert.Equal(Visibility.Visible, ((FrameworkElement)boundsGrid.Children[1]).Visibility);
            Assert.Equal(Visibility.Collapsed, ((FrameworkElement)boundsGrid.Children[2]).Visibility);
        });
    }

    [Fact]
    public void Repeat_buttons_use_upstreams_inverted_names_and_effective_small_change()
    {
        _fixture.Run(() =>
        {
            var bar = Mount(value: 50, viewport: 80, scrollable: true);
            var upper = Part<RepeatButton>(bar, "PART_VerticalIncrementRepeatButton");
            var lower = Part<RepeatButton>(bar, "PART_VerticalDecrementRepeatButton");
            var requests = new List<FluentAnnotatedScrollBarScrollingEventKind>();
            bar.Scrolling += (_, args) => requests.Add(args.ScrollingEventKind);

            upper.PerformClick();
            Assert.Equal(40d, bar.Value);
            Assert.Equal(10d, bar.SmallChange);
            lower.PerformClick();
            Assert.Equal(50d, bar.Value);
            Assert.Equal(
                [FluentAnnotatedScrollBarScrollingEventKind.IncrementButton, FluentAnnotatedScrollBarScrollingEventKind.DecrementButton],
                requests);
        });
    }

    [Fact]
    public void Scrolling_cancel_and_non_scrollable_state_suppress_only_the_local_fallback()
    {
        _fixture.Run(() =>
        {
            var bar = Mount(value: 50, viewport: 100);
            var upper = Part<RepeatButton>(bar, "PART_VerticalIncrementRepeatButton");
            var requests = new List<double>();
            bar.Scrolling += (_, args) =>
            {
                requests.Add(args.ScrollOffset);
                args.Cancel = true;
            };

            bar.SetIsScrollable(true);
            upper.PerformClick();
            Assert.Equal(50d, bar.Value);
            Assert.Equal(37.5d, requests.Single());

            bar.Scrolling += (_, args) => args.Cancel = false;
            bar.SetIsScrollable(false);
            upper.PerformClick();
            Assert.Equal(50d, bar.Value);
            Assert.Equal(37.5d, requests[^1]);

            bar.SetIsScrollable(true);
            upper.PerformClick();
            Assert.Equal(37.5d, bar.Value);
        });
    }

    [Fact]
    public void Keyboard_adaptation_handles_arrows_pages_and_edges()
    {
        _fixture.Run(() =>
        {
            var bar = Mount(value: 50, viewport: 100, scrollable: true);
            bar.LargeChange = 20;
            Assert.True(RaiseKey(bar, Key.Up).Handled);
            Assert.Equal(37.5d, bar.Value);
            Assert.True(RaiseKey(bar, Key.Down).Handled);
            Assert.Equal(50d, bar.Value);
            Assert.True(RaiseKey(bar, Key.PageUp).Handled);
            Assert.Equal(30d, bar.Value);
            Assert.True(RaiseKey(bar, Key.PageDown).Handled);
            Assert.Equal(50d, bar.Value);
            Assert.True(RaiseKey(bar, Key.Home).Handled);
            Assert.Equal(0d, bar.Value);
            Assert.True(RaiseKey(bar, Key.End).Handled);
            Assert.Equal(100d, bar.Value);
        });
    }

    [Fact]
    public void Mouse_click_and_drag_capture_the_pointer_and_raise_upstream_event_kinds()
    {
        _fixture.Run(() =>
        {
            var bar = Mount(viewport: 100, scrollable: true);
            var grid = Part<Grid>(bar, "PART_VerticalGrid");
            var requests = new List<FluentAnnotatedScrollBarScrollingEventKind>();
            bar.Scrolling += (_, args) => requests.Add(args.ScrollingEventKind);

            var down = MouseButtonEvent(UIElement.PreviewMouseLeftButtonDownEvent, grid, new Point(10, 41.25), true);
            bar.RaiseEvent(down);
            Assert.True(down.Handled);
            Assert.True(bar.IsMouseCaptured);
            Assert.Equal(50d, bar.Value, 3);

            var move = MouseMoveEvent(UIElement.PreviewMouseMoveEvent, grid, new Point(10, 82.5), true);
            bar.RaiseEvent(move);
            Assert.True(move.Handled);
            Assert.Equal(100d, bar.Value, 3);

            var up = MouseButtonEvent(UIElement.PreviewMouseLeftButtonUpEvent, grid, new Point(10, 82.5), false);
            bar.RaiseEvent(up);
            Assert.True(up.Handled);
            Assert.False(bar.IsMouseCaptured);
            Assert.Equal(Visibility.Collapsed, Part<Border>(bar, "PART_VerticalThumbGhost").Visibility);
            Assert.Equal(
                [FluentAnnotatedScrollBarScrollingEventKind.Click, FluentAnnotatedScrollBarScrollingEventKind.Drag],
                requests);
        });
    }

    [Fact]
    public void Touch_drag_uses_native_touch_capture_and_the_22_dip_tooltip_offset()
    {
        _fixture.Run(() =>
        {
            const int pointerId = 73;
            var bar = Mount(viewport: 100, scrollable: true, detailTemplate: FixedSizeDetailTemplate(40));
            var grid = Part<Grid>(bar, "PART_VerticalGrid");
            var requests = new List<FluentAnnotatedScrollBarScrollingEventKind>();
            bar.Scrolling += (_, args) => requests.Add(args.ScrollingEventKind);
            bar.DetailLabelRequested += (_, args) => args.Content = "Detail";
            var touch = Touch.RegisterTouchPoint(pointerId, grid.TranslatePoint(new Point(10, 0), null), grid);
            try
            {
                grid.RaiseEvent(new TouchEventArgs(touch, 0) { RoutedEvent = UIElement.PreviewTouchDownEvent });
                Touch.UpdateTouchPoint(pointerId, grid.TranslatePoint(new Point(10, 63.25), null));
                grid.RaiseEvent(new TouchEventArgs(touch, 0) { RoutedEvent = UIElement.PreviewTouchMoveEvent });
                Assert.Equal(63.25 / 0.825, bar.Value, 3);
                var toolTip = ToolTip(bar);
                Assert.True(toolTip.IsOpen);
                Assert.Equal(41.25d, toolTip.PlacementRectangle.Y, 3);
                Assert.Equal(63.25d, Part<Border>(bar, "PART_VerticalThumbGhost").Margin.Top, 3);

                Touch.UpdateTouchPoint(pointerId, grid.TranslatePoint(new Point(10, 82.5), null));
                grid.RaiseEvent(new TouchEventArgs(touch, 0) { RoutedEvent = UIElement.PreviewTouchMoveEvent });
                Assert.Equal(100d, bar.Value, 3);
                grid.RaiseEvent(new TouchEventArgs(touch, 0) { RoutedEvent = UIElement.PreviewTouchUpEvent });
                Assert.False(toolTip.IsOpen);
                Assert.Equal(
                    [
                        FluentAnnotatedScrollBarScrollingEventKind.Click,
                        FluentAnnotatedScrollBarScrollingEventKind.Drag,
                        FluentAnnotatedScrollBarScrollingEventKind.Drag,
                    ],
                    requests);
            }
            finally
            {
                bar.SetIsScrollable(false);
                Touch.UnregisterTouchPoint(pointerId);
            }
        });
    }

    [Fact]
    public void Detail_label_maps_offsets_positions_content_and_closes_for_null()
    {
        _fixture.Run(() =>
        {
            var bar = Mount(viewport: 100, detailTemplate: FixedSizeDetailTemplate(40));
            var grid = Part<Grid>(bar, "PART_VerticalGrid");
            object? content = "Detail";
            double requestedOffset = double.NaN;
            bar.DetailLabelRequested += (_, args) =>
            {
                requestedOffset = args.ScrollOffset;
                args.Content = content;
            };

            RaiseMouseMove(bar, grid, new Point(10, 41.25));
            Assert.Equal(50d, requestedOffset, 3);
            var toolTip = ToolTip(bar);
            Assert.True(toolTip.IsOpen);
            Assert.Equal("Detail", Assert.IsType<ContentPresenter>(toolTip.Content).Content);
            Assert.Equal(-18d, toolTip.PlacementRectangle.X, 3);
            Assert.Equal(41.25d, toolTip.PlacementRectangle.Y, 3);

            content = null;
            RaiseMouseMove(bar, grid, new Point(10, 82.5));
            Assert.Equal(100d, requestedOffset, 3);
            Assert.False(toolTip.IsOpen);
        });
    }

    private FluentAnnotatedScrollBar Mount(
        IList<FluentAnnotatedScrollBarLabel>? labels = null,
        double value = 0,
        double viewport = 100,
        bool scrollable = false,
        DataTemplate? labelTemplate = null,
        DataTemplate? detailTemplate = null)
    {
        var bar = new FluentAnnotatedScrollBar
        {
            Style = LoadStyle(),
            LabelTemplate = labelTemplate,
            DetailLabelTemplate = detailTemplate,
        };
        if (labels is not null) bar.Labels = labels;
        bar.SetValues(0, 100, value, viewport);
        bar.SetIsScrollable(scrollable);
        _mountedBars.Add(bar);
        PixelHarness.Build(bar, 44, 200);
        PixelHarness.Settle(6);
        return bar;
    }

    private static Style LoadStyle()
    {
        using var stream = typeof(FluentAnnotatedScrollBar).Assembly
            .GetManifestResourceStream("Styles/AnnotatedScrollBar.jalxaml")
            ?? throw new InvalidOperationException("Missing embedded Styles/AnnotatedScrollBar.jalxaml.");
        var dictionary = (ResourceDictionary)XamlReader.Load(stream)!;
        return (Style)dictionary["DefaultAnnotatedScrollBarStyle"]!;
    }

    private static DataTemplate FixedHeightLabelTemplate(double height)
    {
        var template = new DataTemplate();
        template.SetVisualTree(() => new Border { Width = 44, Height = height });
        return template;
    }

    private static DataTemplate FixedSizeDetailTemplate(double width)
    {
        var template = new DataTemplate();
        template.SetVisualTree(() => new Border { Width = width, Height = 10 });
        return template;
    }

    private static T Part<T>(FluentAnnotatedScrollBar bar, string name) where T : FrameworkElement =>
        Assert.IsType<T>(PixelHarness.Named(bar, name));

    private static ToolTip ToolTip(FluentAnnotatedScrollBar bar) =>
        Assert.IsType<ToolTip>(ToolTipService.GetToolTip(Part<Border>(bar, "PART_ToolTipRail")));

    private static KeyEventArgs RaiseKey(FluentAnnotatedScrollBar bar, Key key)
    {
        var args = new KeyEventArgs(Keyboard.PrimaryDevice, new TestPresentationSource(), 0, key)
        {
            RoutedEvent = Keyboard.PreviewKeyDownEvent,
            Source = bar,
        };
        bar.RaiseEvent(args);
        return args;
    }

    private static MouseButtonEventArgs MouseButtonEvent(
        RoutedEvent routedEvent, FrameworkElement relativeTo, Point local, bool pressed)
    {
        var state = pressed ? MouseButtonState.Pressed : MouseButtonState.Released;
        return new MouseButtonEventArgs(
            routedEvent,
            relativeTo.TranslatePoint(local, null),
            MouseButton.Left,
            state,
            1,
            state,
            MouseButtonState.Released,
            MouseButtonState.Released,
            MouseButtonState.Released,
            MouseButtonState.Released,
            ModifierKeys.None,
            0)
        {
            Source = relativeTo,
        };
    }

    private static MouseEventArgs MouseMoveEvent(
        RoutedEvent routedEvent, FrameworkElement relativeTo, Point local, bool pressed)
    {
        var state = pressed ? MouseButtonState.Pressed : MouseButtonState.Released;
        return new MouseEventArgs(
            routedEvent,
            relativeTo.TranslatePoint(local, null),
            state,
            MouseButtonState.Released,
            MouseButtonState.Released,
            MouseButtonState.Released,
            MouseButtonState.Released,
            ModifierKeys.None,
            0)
        {
            Source = relativeTo,
        };
    }

    private static void RaiseMouseMove(FluentAnnotatedScrollBar bar, FrameworkElement relativeTo, Point local) =>
        bar.RaiseEvent(MouseMoveEvent(UIElement.PreviewMouseMoveEvent, relativeTo, local, false));

    public void Dispose()
    {
        _fixture.Run(() =>
        {
            foreach (var bar in _mountedBars)
            {
                bar.SetIsScrollable(false);
                if (bar.IsMouseCaptured) bar.ReleaseMouseCapture();
            }

            Keyboard.ClearFocus();
        });
    }

    private sealed class TestPresentationSource : PresentationSource
    {
        public override Visual? RootVisual { get; set; }
        public override bool IsDisposed => false;
        protected override Jalium.UI.Media.CompositionTarget? GetCompositionTargetCore() => null;
    }
}
