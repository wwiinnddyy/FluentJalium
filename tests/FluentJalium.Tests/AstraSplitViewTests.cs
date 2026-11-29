using System.Reflection;
using System.Xml.Linq;
using FluentJalium.Controls.Navigation;
using FluentJalium.Tests.Pixel;
using FluentJalium.Themes;
using Jalium.UI;
using Jalium.UI.Automation;
using Jalium.UI.Automation.Peers;
using Jalium.UI.Automation.Provider;
using Jalium.UI.Controls;
using Jalium.UI.Input;
using Jalium.UI.Markup;
using Jalium.UI.Media;
using Xunit;

namespace FluentJalium.Tests;

[Collection(AstraThemeRuntimeCollection.Name)]
public sealed class AstraSplitViewTests : IDisposable
{
    private readonly AstraThemeRuntimeFixture _fixture;
    private readonly List<FluentSplitView> _views = [];
    private readonly List<TouchDevice> _touchDevices = [];

    public AstraSplitViewTests(AstraThemeRuntimeFixture fixture)
    {
        _fixture = fixture;
        _fixture.Run(() =>
        {
            FluentThemeManager.ApplyTheme(FluentThemeVariant.Light);
            FluentThemeManager.ApplyAccent(null);
            EnsureSplitViewStyle();
        });
    }

    [Fact]
    public void Defaults_alias_and_validation_match_the_foundation_contract()
    {
        _fixture.Run(() =>
        {
            var view = new FluentSplitView();
            Assert.Null(view.Pane);
            Assert.Null(view.Content);
            Assert.False(view.IsPaneOpen);
            Assert.Equal(FluentSplitViewDisplayMode.CompactInline, view.DisplayMode);
            Assert.Equal(FluentSplitViewPanePlacement.Left, view.PanePlacement);
            Assert.Equal(320d, view.OpenPaneLength);
            Assert.Equal(48d, view.CompactPaneLength);

            view.PaneLength = 260;
            Assert.Equal(260d, view.OpenPaneLength);
            view.OpenPaneLength = 255;
            Assert.Equal(255d, view.PaneLength);
            view.OpenPaneLength = double.NaN;
            Assert.True(double.IsNaN(view.PaneLength));
            view.OpenPaneLength = 0;
            view.CompactPaneLength = 0;

            Assert.ThrowsAny<ArgumentException>(() => view.PaneLength = -1);
            Assert.ThrowsAny<ArgumentException>(() => view.OpenPaneLength = double.PositiveInfinity);
            Assert.ThrowsAny<ArgumentException>(() => view.CompactPaneLength = -1);
            Assert.ThrowsAny<ArgumentException>(() => view.CompactPaneLength = double.NaN);
            Assert.ThrowsAny<ArgumentException>(() => view.PanePlacement = (FluentSplitViewPanePlacement)99);
            Assert.ThrowsAny<ArgumentException>(() => view.DisplayMode = (FluentSplitViewDisplayMode)99);
        });
    }

    [Theory]
    [InlineData(FluentSplitViewDisplayMode.Overlay, FluentSplitViewPanePlacement.Left, false, 0, 0)]
    [InlineData(FluentSplitViewDisplayMode.Overlay, FluentSplitViewPanePlacement.Left, true, 0, 120)]
    [InlineData(FluentSplitViewDisplayMode.Inline, FluentSplitViewPanePlacement.Left, false, 0, 0)]
    [InlineData(FluentSplitViewDisplayMode.Inline, FluentSplitViewPanePlacement.Left, true, 120, 120)]
    [InlineData(FluentSplitViewDisplayMode.CompactOverlay, FluentSplitViewPanePlacement.Left, false, 40, 40)]
    [InlineData(FluentSplitViewDisplayMode.CompactOverlay, FluentSplitViewPanePlacement.Left, true, 40, 120)]
    [InlineData(FluentSplitViewDisplayMode.CompactInline, FluentSplitViewPanePlacement.Left, false, 40, 40)]
    [InlineData(FluentSplitViewDisplayMode.CompactInline, FluentSplitViewPanePlacement.Left, true, 120, 120)]
    [InlineData(FluentSplitViewDisplayMode.Overlay, FluentSplitViewPanePlacement.Right, false, 0, 0)]
    [InlineData(FluentSplitViewDisplayMode.Overlay, FluentSplitViewPanePlacement.Right, true, 0, 120)]
    [InlineData(FluentSplitViewDisplayMode.Inline, FluentSplitViewPanePlacement.Right, false, 0, 0)]
    [InlineData(FluentSplitViewDisplayMode.Inline, FluentSplitViewPanePlacement.Right, true, 120, 120)]
    [InlineData(FluentSplitViewDisplayMode.CompactOverlay, FluentSplitViewPanePlacement.Right, false, 40, 40)]
    [InlineData(FluentSplitViewDisplayMode.CompactOverlay, FluentSplitViewPanePlacement.Right, true, 40, 120)]
    [InlineData(FluentSplitViewDisplayMode.CompactInline, FluentSplitViewPanePlacement.Right, false, 40, 40)]
    [InlineData(FluentSplitViewDisplayMode.CompactInline, FluentSplitViewPanePlacement.Right, true, 120, 120)]
    public void Every_mode_reserves_the_upstream_width_and_mirrors_placement(
        FluentSplitViewDisplayMode mode,
        FluentSplitViewPanePlacement placement,
        bool open,
        double reservedWidth,
        double paneWidth)
    {
        _fixture.Run(() =>
        {
            var view = Host(mode, placement, open);
            Mount(view);
            var root = Part<Grid>(view, "PART_RootGrid");
            var content = Part<Grid>(view, "PART_ContentRoot");
            var pane = Part<Border>(view, "PART_PaneRoot");
            var close = Part<Button>(view, "PART_CloseButton");
            var separator = Part<Border>(view, "PART_PaneBorder");
            var dismiss = Part<Button>(view, "PART_LightDismissButton");
            var right = placement == FluentSplitViewPanePlacement.Right;

            Assert.Equal(right ? 400 - reservedWidth : reservedWidth, root.ColumnDefinitions[0].ActualWidth, 1);
            Assert.Equal(right ? reservedWidth : 400 - reservedWidth, root.ColumnDefinitions[1].ActualWidth, 1);
            Assert.Equal(400d - reservedWidth, content.ActualWidth, 1);
            Assert.Equal(reservedWidth > 0 ? (right ? 0 : 1) : 0, Grid.GetColumn(content));
            Assert.Equal(reservedWidth > 0 ? 1 : 2, Grid.GetColumnSpan(content));
            Assert.Equal(right ? 0 : reservedWidth, content.TranslatePoint(new Point(), view).X, 1);

            if (paneWidth > 0)
            {
                Assert.Equal(Visibility.Visible, pane.Visibility);
                Assert.Equal(paneWidth, pane.ActualWidth, 1);
                Assert.Equal(right ? 400 - paneWidth : 0, pane.TranslatePoint(new Point(), view).X, 1);
            }
            else
            {
                Assert.Equal(Visibility.Collapsed, pane.Visibility);
            }

            var lightDismissible = mode is FluentSplitViewDisplayMode.Overlay
                or FluentSplitViewDisplayMode.CompactOverlay;
            Assert.Equal(open ? Visibility.Visible : Visibility.Collapsed, close.Visibility);
            Assert.Equal(open && paneWidth > 0 ? Visibility.Visible : Visibility.Collapsed, separator.Visibility);
            Assert.Equal(open && lightDismissible ? Visibility.Visible : Visibility.Collapsed, dismiss.Visibility);
            Assert.Equal(right ? HorizontalAlignment.Left : HorizontalAlignment.Right, separator.HorizontalAlignment);
        });
    }

    [Fact]
    public void Pane_and_content_identity_survive_mount_and_replacement()
    {
        _fixture.Run(() =>
        {
            var pane = new Border { Width = 90, Height = 30 };
            var content = new Button { Content = "Content" };
            var view = Host(pane: pane, content: content);
            Assert.Same(view, LogicalTreeHelper.GetParent(pane));
            Assert.Contains(pane, LogicalTreeHelper.GetChildren(view).Cast<object>());
            Mount(view);

            Assert.Same(pane, Part<ContentPresenter>(view, "PART_PanePresenter").Content);
            Assert.Same(content, Part<ContentPresenter>(view, "PART_ContentPresenter").Content);

            var replacementPane = new Border { Width = 70, Height = 30 };
            var replacementContent = new Border();
            view.Pane = replacementPane;
            view.Content = replacementContent;
            PixelHarness.Settle(4);

            Assert.Same(replacementPane, Part<ContentPresenter>(view, "PART_PanePresenter").Content);
            Assert.Same(replacementContent, Part<ContentPresenter>(view, "PART_ContentPresenter").Content);
            Assert.Null(LogicalTreeHelper.GetParent(pane));
            Assert.Same(view, LogicalTreeHelper.GetParent(replacementPane));
        });
    }

    [Fact]
    public void A_foreign_or_self_pane_is_rejected_without_stealing_the_current_pane()
    {
        _fixture.Run(() =>
        {
            var original = new Border();
            var view = Host(pane: original);
            var foreignHost = new StackPanel();
            var foreign = new Border();
            foreignHost.Children.Add(foreign);

            view.Pane = foreign;
            Assert.Same(original, view.Pane);
            Assert.Same(foreignHost, LogicalTreeHelper.GetParent(foreign));

            foreignHost.Children.Remove(foreign);
            view.Pane = foreign;
            Assert.Same(foreign, view.Pane);

            view.Pane = view;
            Assert.Same(foreign, view.Pane);
            view.Pane = null;
            Assert.Null(view.Pane);
            Assert.Null(LogicalTreeHelper.GetParent(foreign));
        });
    }

    [Fact]
    public void Pane_background_override_reaches_the_native_pane_surface()
    {
        _fixture.Run(() =>
        {
            var view = Host();
            var brush = new SolidColorBrush(Color.FromRgb(0x12, 0x34, 0x56));
            Mount(view);
            Assert.Same(Resource("SolidBackgroundFillColorBaseBrush"), Part<Border>(view, "PART_PaneRoot").Background);

            view.PaneBackground = brush;
            PixelHarness.Settle(4);
            Assert.Same(brush, Part<Border>(view, "PART_PaneRoot").Background);
        });
    }

    [Fact]
    public void NaN_open_length_measures_the_current_pane_and_handles_a_null_pane()
    {
        _fixture.Run(() =>
        {
            var view = Host(FluentSplitViewDisplayMode.Inline, pane: new Border { Width = 137, Height = 20 });
            view.OpenPaneLength = double.NaN;
            view.IsPaneOpen = true;
            Mount(view);

            Assert.Equal(137d, Part<Border>(view, "PART_PaneRoot").ActualWidth, 1);
            Assert.Equal(137d, Part<Grid>(view, "PART_RootGrid").ColumnDefinitions[0].ActualWidth, 1);
            Assert.Equal(263d, Part<Grid>(view, "PART_ContentRoot").ActualWidth, 1);

            view.Pane = new Border { Width = 91, Height = 20 };
            PixelHarness.Settle(4);
            Assert.Equal(91d, Part<Border>(view, "PART_PaneRoot").ActualWidth, 1);

            view.Pane = null;
            PixelHarness.Settle(4);
            Assert.Equal(0d, Part<Grid>(view, "PART_RootGrid").ColumnDefinitions[0].ActualWidth, 1);
            Assert.Equal(400d, Part<Grid>(view, "PART_ContentRoot").ActualWidth, 1);
        });
    }

    [Fact]
    public void Opening_and_closing_events_are_immediate_and_do_not_repeat()
    {
        _fixture.Run(() =>
        {
            var view = new FluentSplitView();
            var openings = 0;
            var closings = 0;
            view.PaneOpening += (_, _) => openings++;
            view.PaneClosed += (_, _) => closings++;

            view.IsPaneOpen = true;
            Assert.Equal(1, openings);
            Assert.Equal(0, closings);
            view.IsPaneOpen = true;
            Assert.Equal(1, openings);

            view.IsPaneOpen = false;
            Assert.Equal(1, closings);
            view.IsPaneOpen = false;
            Assert.Equal(1, closings);
        });
    }

    [Fact]
    public void The_native_close_button_supports_automation_and_enter_space_keyboard_paths()
    {
        _fixture.Run(() =>
        {
            var view = Host(FluentSplitViewDisplayMode.Inline, open: true);
            var closed = 0;
            view.PaneClosed += (_, _) => closed++;
            Mount(view);
            var close = Part<Button>(view, "PART_CloseButton");

            Assert.Equal("Close pane", AutomationProperties.GetName(close));
            Invoke(close);
            Assert.False(view.IsPaneOpen);
            Assert.Equal(1, closed);

            view.IsPaneOpen = true;
            PixelHarness.Settle(4);
            Assert.True(close.Focus());
            var enter = RaiseKey(close, Key.Enter, Keyboard.KeyDownEvent);
            Assert.True(enter.Handled);
            Assert.False(view.IsPaneOpen);
            Assert.Equal(2, closed);

            view.IsPaneOpen = true;
            PixelHarness.Settle(4);
            Assert.True(close.Focus());
            RaiseKey(close, Key.Space, Keyboard.KeyDownEvent);
            Assert.True(view.IsPaneOpen);
            RaiseKey(close, Key.Space, Keyboard.KeyUpEvent);
            Assert.False(view.IsPaneOpen);
            Assert.Equal(3, closed);
        });
    }

    [Theory]
    [InlineData(FluentSplitViewDisplayMode.Overlay, true)]
    [InlineData(FluentSplitViewDisplayMode.CompactOverlay, true)]
    [InlineData(FluentSplitViewDisplayMode.Inline, false)]
    [InlineData(FluentSplitViewDisplayMode.CompactInline, false)]
    public void Only_open_overlay_modes_expose_an_invocable_light_dismiss_button(
        FluentSplitViewDisplayMode mode, bool dismissible)
    {
        _fixture.Run(() =>
        {
            var view = Host(mode, open: true);
            Mount(view);
            var dismiss = Part<Button>(view, "PART_LightDismissButton");
            Assert.Equal("Light dismiss", AutomationProperties.GetName(dismiss));
            Assert.Same(Resource("SmokeFillColorDefaultBrush"), dismiss.Background);

            Invoke(dismiss);
            Assert.Equal(!dismissible, view.IsPaneOpen);

            if (dismissible)
            {
                Assert.Equal(Visibility.Collapsed, dismiss.Visibility);
                Invoke(dismiss);
                Assert.False(view.IsPaneOpen);
            }
        });
    }

    [Theory]
    [InlineData(FluentSplitViewDisplayMode.Overlay, true)]
    [InlineData(FluentSplitViewDisplayMode.CompactOverlay, true)]
    [InlineData(FluentSplitViewDisplayMode.Inline, false)]
    [InlineData(FluentSplitViewDisplayMode.CompactInline, false)]
    public void Escape_closes_only_an_open_light_dismissible_pane(
        FluentSplitViewDisplayMode mode, bool dismissible)
    {
        _fixture.Run(() =>
        {
            var view = Host(mode, open: true);
            Mount(view);

            var args = RaiseKey(view, Key.Escape, Keyboard.PreviewKeyDownEvent);
            Assert.Equal(dismissible, args.Handled);
            Assert.Equal(!dismissible, view.IsPaneOpen);
        });
    }

    [Theory]
    [InlineData(FluentSplitViewDisplayMode.Overlay, true)]
    [InlineData(FluentSplitViewDisplayMode.CompactOverlay, true)]
    [InlineData(FluentSplitViewDisplayMode.Inline, false)]
    [InlineData(FluentSplitViewDisplayMode.CompactInline, false)]
    public void Initial_layout_keeps_an_open_pane_but_a_later_resize_light_dismisses(
        FluentSplitViewDisplayMode mode, bool dismissible)
    {
        _fixture.Run(() =>
        {
            var view = Host(mode, open: true);
            Mount(view, 400, 160);
            Assert.True(view.IsPaneOpen);

            Mount(view, 401, 160);
            Assert.Equal(!dismissible, view.IsPaneOpen);
        });
    }

    [Fact]
    public void Native_mouse_and_touch_releases_activate_close_and_light_dismiss()
    {
        _fixture.Run(() =>
        {
            var view = Host(FluentSplitViewDisplayMode.Overlay, open: true);
            Mount(view);
            var close = Part<Button>(view, "PART_CloseButton");

            RaiseMouse(close, UIElement.MouseDownEvent);
            Assert.True(close.IsPressed);
            RaiseMouse(close, UIElement.MouseUpEvent);
            Assert.False(view.IsPaneOpen);

            view.IsPaneOpen = true;
            PixelHarness.Settle(4);
            var closeTouch = NewTouchDevice(17, close);
            closeTouch.UpdatePosition(ToRoot(close, new Point(20, 20)));
            RaiseTouch(close, UIElement.TouchDownEvent, closeTouch);
            RaiseTouch(close, UIElement.TouchUpEvent, closeTouch);
            Assert.False(view.IsPaneOpen);

            view.IsPaneOpen = true;
            PixelHarness.Settle(4);
            var dismiss = Part<Button>(view, "PART_LightDismissButton");
            var dismissTouch = NewTouchDevice(18, dismiss);
            dismissTouch.UpdatePosition(ToRoot(dismiss, new Point(200, 80)));
            RaiseTouch(dismiss, UIElement.TouchDownEvent, dismissTouch);
            RaiseTouch(dismiss, UIElement.TouchUpEvent, dismissTouch);
            Assert.False(view.IsPaneOpen);
        });
    }

    [Fact]
    public void Template_replacement_detaches_old_button_handlers()
    {
        _fixture.Run(() =>
        {
            var view = Host(FluentSplitViewDisplayMode.Overlay, open: true);
            Mount(view);
            var oldClose = Part<Button>(view, "PART_CloseButton");
            var oldDismiss = Part<Button>(view, "PART_LightDismissButton");

            view.Template = ProbeTemplate();
            PixelHarness.Settle(4);
            var newClose = Part<Button>(view, "PART_CloseButton");
            var newDismiss = Part<Button>(view, "PART_LightDismissButton");
            Assert.NotSame(oldClose, newClose);
            Assert.NotSame(oldDismiss, newDismiss);

            oldClose.PerformClick();
            oldDismiss.PerformClick();
            Assert.True(view.IsPaneOpen);

            Invoke(newClose);
            Assert.False(view.IsPaneOpen);
            view.IsPaneOpen = true;
            PixelHarness.Settle(4);
            Invoke(newDismiss);
            Assert.False(view.IsPaneOpen);
        });
    }

    [Fact]
    public void Caller_styles_including_explicit_null_are_not_replaced()
    {
        _fixture.Run(() =>
        {
            var unstyled = new FluentSplitView { Style = null };
            Mount(unstyled);
            Assert.Null(unstyled.Style);
            Assert.NotSame(Resource("DefaultSplitViewStyle"), unstyled.Style);

            var style = (Style)XamlReader.Parse("""
                <Style xmlns="http://schemas.jalium.ui/2024"
                       xmlns:controls="clr-namespace:FluentJalium.Controls.Navigation;assembly=FluentJalium"
                       TargetType="controls:FluentSplitView">
                  <Setter Property="Template">
                    <ControlTemplate TargetType="controls:FluentSplitView">
                      <Border Name="CallerRoot" />
                    </ControlTemplate>
                  </Setter>
                </Style>
                """)!;
            var styled = new FluentSplitView { Style = style };
            Mount(styled);
            Assert.Same(style, styled.Style);
            Assert.NotNull(PixelHarness.Named(styled, "CallerRoot"));
            Assert.Null(PixelHarness.Named(styled, "PART_RootGrid"));
        });
    }

    [Fact]
    public void The_style_resolves_existing_theme_resources_without_state_manager_markup()
    {
        _fixture.Run(() =>
        {
            var path = Path.Combine(RepositoryRoot(), "src", "FluentJalium", "Styles", "SplitView.jalxaml");
            var document = XDocument.Load(path);
            Assert.DoesNotContain("VisualStateManager", File.ReadAllText(path), StringComparison.Ordinal);
            Assert.DoesNotContain("{x:Bind", File.ReadAllText(path), StringComparison.Ordinal);

            var keys = document.Descendants().Attributes()
                .Where(static attribute => attribute.Value.StartsWith("{ThemeResource ", StringComparison.Ordinal))
                .Select(static attribute => attribute.Value["{ThemeResource ".Length..^1])
                .Distinct(StringComparer.Ordinal)
                .ToArray();
            Assert.NotEmpty(keys);
            foreach (var key in keys)
            {
                Assert.NotNull(_fixture.Application.TryFindResource(key));
            }
        });
    }

    public void Dispose()
    {
        _fixture.Run(() =>
        {
            foreach (var view in _views)
            {
                if (view.IsMouseCaptured) view.ReleaseMouseCapture();
            }

            foreach (var touch in _touchDevices)
            {
                if (!touch.IsActive) continue;
                var deactivate = typeof(TouchDevice).GetMethod(
                    "DeactivateForManager", BindingFlags.Instance | BindingFlags.NonPublic)
                    ?? throw new InvalidOperationException("The runtime touch device no longer exposes manager deactivation.");
                deactivate.Invoke(touch, null);
            }

            Keyboard.ClearFocus();
            RaiseMouse(new Button(), UIElement.PreviewMouseDownEvent);
        });
    }

    private void EnsureSplitViewStyle()
    {
        if (_fixture.Application.TryFindResource("DefaultSplitViewStyle") is not null) return;
        using var stream = typeof(FluentSplitView).Assembly.GetManifestResourceStream("FluentJalium.Styles.SplitView.jalxaml")
            ?? throw new InvalidOperationException("Missing embedded Styles/SplitView.jalxaml.");
        var dictionary = (ResourceDictionary)XamlReader.Load(stream)!;
        _fixture.Application.Resources.MergedDictionaries.Add(dictionary);
    }

    private static FluentSplitView Host(
        FluentSplitViewDisplayMode mode = FluentSplitViewDisplayMode.CompactInline,
        FluentSplitViewPanePlacement placement = FluentSplitViewPanePlacement.Left,
        bool open = false,
        UIElement? pane = null,
        object? content = null) => new()
        {
            Pane = pane ?? new Border { Width = 80, Height = 20 },
            Content = content ?? new Border(),
            DisplayMode = mode,
            PanePlacement = placement,
            IsPaneOpen = open,
            OpenPaneLength = 120,
            CompactPaneLength = 40,
        };

    private void Mount(FluentSplitView view, int width = 400, int height = 160)
    {
        _views.Add(view);
        PixelHarness.Build(view, width, height);
        PixelHarness.Settle(4);
    }

    private static T Part<T>(FluentSplitView view, string name) where T : FrameworkElement =>
        Assert.IsType<T>(PixelHarness.Named(view, name));

    private static object Resource(string key) => Application.Current!.TryFindResource(key)!;

    private static void Invoke(Button button) => ((IInvokeProvider)new ButtonAutomationPeer(button)).Invoke();

    private static void RaiseMouse(UIElement target, RoutedEvent routedEvent) =>
        target.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
        {
            RoutedEvent = routedEvent,
            Source = target,
        });

    private TouchDevice NewTouchDevice(int id, UIElement target)
    {
        var type = typeof(TouchDevice).Assembly.GetType("Jalium.UI.Input.PointerTouchDevice", throwOnError: true)!;
        var touch = (TouchDevice)Activator.CreateInstance(
            type, BindingFlags.Instance | BindingFlags.NonPublic, null, [id, target], null)!;
        _touchDevices.Add(touch);
        return touch;
    }

    private static void RaiseTouch(UIElement target, RoutedEvent routedEvent, TouchDevice touch) =>
        target.RaiseEvent(new TouchEventArgs(touch, 0)
        {
            RoutedEvent = routedEvent,
            Source = target,
        });

    private static KeyEventArgs RaiseKey(UIElement target, Key key, RoutedEvent routedEvent)
    {
        var args = new KeyEventArgs(Keyboard.PrimaryDevice, new TestPresentationSource(), 0, key)
        {
            RoutedEvent = routedEvent,
            Source = target,
        };
        target.RaiseEvent(args);
        return args;
    }

    private static Point ToRoot(UIElement element, Point point)
    {
        Visual? current = element;
        while (current?.VisualParent is Visual parent)
        {
            if (current is FrameworkElement framework)
            {
                point = new Point(point.X + framework.VisualBounds.X, point.Y + framework.VisualBounds.Y);
            }
            current = parent;
        }
        return point;
    }

    private static ControlTemplate ProbeTemplate()
    {
        var dictionary = (ResourceDictionary)XamlReader.Parse("""
            <ResourceDictionary xmlns="http://schemas.jalium.ui/2024"
                                xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                                xmlns:controls="clr-namespace:FluentJalium.Controls.Navigation;assembly=FluentJalium">
              <ControlTemplate x:Key="ProbeTemplate" TargetType="controls:FluentSplitView">
                <Grid Name="PART_RootGrid">
                  <Grid.ColumnDefinitions>
                    <ColumnDefinition Width="0" />
                    <ColumnDefinition Width="*" />
                  </Grid.ColumnDefinitions>
                  <Grid Name="PART_ContentRoot" Grid.ColumnSpan="2">
                    <ContentPresenter Name="PART_ContentPresenter" ContentSource="Content" />
                    <Button Name="PART_LightDismissButton" />
                  </Grid>
                  <Border Name="PART_PaneRoot" Grid.ColumnSpan="2" Focusable="True">
                    <Grid>
                      <ContentPresenter Name="PART_PanePresenter" />
                      <Button Name="PART_CloseButton" />
                      <Border Name="PART_PaneBorder" Width="1" />
                    </Grid>
                  </Border>
                </Grid>
              </ControlTemplate>
            </ResourceDictionary>
            """)!;
        return (ControlTemplate)dictionary["ProbeTemplate"]!;
    }

    private sealed class TestPresentationSource : PresentationSource
    {
        public override Visual? RootVisual { get; set; }
        public override bool IsDisposed => false;
        protected override Jalium.UI.Media.CompositionTarget? GetCompositionTargetCore() => null;
    }

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "FluentJalium.slnx")))
        {
            directory = directory.Parent;
        }
        return directory?.FullName ?? throw new InvalidOperationException("Cannot locate the repository root.");
    }
}
