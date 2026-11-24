using FluentJalium.Tests.Pixel;
using FluentJalium.Themes;
using Jalium.UI;
using Jalium.UI.Controls;
using Jalium.UI.Controls.Primitives;
using Jalium.UI.Input;
using Jalium.UI.Media;

namespace FluentJalium.Tests;

[Collection(AstraThemeRuntimeCollection.Name)]
public sealed class AstraGridSplitterTests
{
    private static readonly Color White = Color.FromRgb(0xFF, 0xFF, 0xFF);
    private static readonly string[] AliasKeys =
    [
        "GridsplitterBackground",
        "GridsplitterBackgroundPointerOver",
        "GridsplitterBackgroundPressed",
        "GridsplitterBackgroundDisabled",
        "GridsplitterForeground",
    ];

    private readonly AstraThemeRuntimeFixture _fixture;

    public AstraGridSplitterTests(AstraThemeRuntimeFixture fixture)
    {
        _fixture = fixture;
        _fixture.Run(() =>
        {
            FluentThemeManager.ApplyTheme(FluentThemeVariant.Light);
            FluentThemeManager.ApplyAccent(null);
        });
    }

    [Theory]
    [InlineData(FluentThemeVariant.Light)]
    [InlineData(FluentThemeVariant.Dark)]
    public void Both_themes_publish_the_five_transcribed_aliases(FluentThemeVariant variant)
    {
        _fixture.Run(() =>
        {
            FluentThemeManager.ApplyTheme(variant);

            foreach (var key in AliasKeys)
            {
                Assert.IsType<SolidColorBrush>(Resource(key));
            }
        });
    }

    [Fact]
    public void The_implicit_style_realizes_the_native_template_parts()
    {
        _fixture.Run(() =>
        {
            var splitter = MountHorizontal(out _);

            Assert.IsType<Border>(PixelHarness.Named(splitter, "RootGrid"));
            Assert.NotNull(PixelHarness.Named(splitter, "PART_Thumb"));
            var thumb = PixelHarness.Named(splitter, "PART_Thumb")!;
            Assert.Equal(8d, splitter.ActualWidth, 1);
            Assert.Equal(160d, splitter.ActualHeight, 1);
            Assert.Equal(4d, thumb.Width);
            Assert.Equal(24d, thumb.Height);
            Assert.Equal(8d, splitter.MinWidth, 1);
            Assert.Equal(8d, splitter.MinHeight, 1);
            Assert.Equal(new Thickness(4), splitter.Padding);
        });
    }

    [Fact]
    public void Row_resize_swaps_the_thumb_geometry()
    {
        _fixture.Run(() =>
        {
            var splitter = MountVertical(out var grid);
            var thumb = PixelHarness.Named(splitter, "PART_Thumb")!;

            Assert.Equal(Cursors.SizeNS, splitter.Cursor);
            Assert.Equal(24d, thumb.Width);
            Assert.Equal(4d, thumb.Height);

            splitter.ResizeDirection = GridResizeDirection.Columns;
            PixelHarness.Build(grid, 320, 160);

            Assert.Equal(Cursors.SizeWE, splitter.Cursor);
            Assert.Equal(4d, thumb.Width);
            Assert.Equal(24d, thumb.Height);
        });
    }

    [Fact]
    public void Drag_and_disabled_states_repaint_only_the_template_root()
    {
        _fixture.Run(() =>
        {
            var splitter = MountHorizontal(out _);
            var root = Assert.IsType<Border>(PixelHarness.Named(splitter, "RootGrid"));
            var thumb = PixelHarness.Named(splitter, "PART_Thumb")!;
            var resting = root.Background;

            RaiseMouse(splitter, UIElement.MouseDownEvent);

            Assert.True(splitter.IsDragging);
            Assert.Equal(ColorOf("GridsplitterBackgroundPressed"), ColorOfBrush(root.Background));

            RaiseMouse(splitter, UIElement.MouseUpEvent);
            splitter.ReleaseMouseCapture();

            Assert.False(splitter.IsDragging);
            Assert.Same(resting, root.Background);

            splitter.IsEnabled = false;

            Assert.Equal(ColorOf("GridsplitterBackgroundDisabled"), ColorOfBrush(root.Background));
            Assert.Equal(0.45, thumb.Opacity, 2);
        });
    }

    [Fact]
    public void Synthetic_drag_changes_the_adjacent_columns_without_replacing_the_callers_brush()
    {
        _fixture.Run(() =>
        {
            var splitter = MountHorizontal(out var grid);
            var before = grid.ColumnDefinitions[0].ActualWidth;
            var callerBrush = new SolidColorBrush(Color.FromRgb(0xFF, 0x00, 0xFF));
            splitter.Background = callerBrush;

            Drag(splitter, 20, 0);
            grid.UpdateLayout();

            Assert.True(grid.ColumnDefinitions[0].ActualWidth > before + 19,
                $"left stayed at {grid.ColumnDefinitions[0].ActualWidth} from {before}");
            Assert.True(grid.ColumnDefinitions[2].ActualWidth < before - 19,
                $"right stayed at {grid.ColumnDefinitions[2].ActualWidth} from {before}");
            Assert.Same(callerBrush, splitter.Background);
            Assert.Same(callerBrush, splitter.ReadLocalValue(Control.BackgroundProperty));
        });
    }

    [Fact]
    public void A_default_background_does_not_become_a_local_value_after_drag()
    {
        _fixture.Run(() =>
        {
            var splitter = MountHorizontal(out _);

            Drag(splitter, -20, 0);

            Assert.False(splitter.ReadLocalValue(Control.BackgroundProperty) is SolidColorBrush);
        });
    }

    [Fact]
    public void The_right_arrow_uses_the_native_keyboard_increment()
    {
        _fixture.Run(() =>
        {
            var splitter = MountHorizontal(out var grid);
            var before = grid.ColumnDefinitions[0].ActualWidth;
            splitter.KeyboardIncrement = 10;

            splitter.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, new TestPresentationSource(), 0, Key.Right)
            {
                RoutedEvent = Keyboard.KeyDownEvent,
                Source = splitter,
            });
            grid.UpdateLayout();

            Assert.True(grid.ColumnDefinitions[0].ActualWidth > before + 9,
                $"left stayed at {grid.ColumnDefinitions[0].ActualWidth} from {before}");
            Assert.True(grid.ColumnDefinitions[2].ActualWidth < before - 9,
                $"right stayed at {grid.ColumnDefinitions[2].ActualWidth} from {before}");
        });
    }

    [Fact]
    public void The_thumb_lands_on_the_opaque_page()
    {
        _fixture.Run(() =>
        {
            var grid = HorizontalGrid();
            grid.Background = new SolidColorBrush(White);
            PixelHarness.Build(grid, 320, 160);

            var sample = PixelHarness.Render(grid, 320, 160);
            var brush = ColorOf("GridsplitterForeground");
            var ink = Color.FromRgb(
                (byte)((White.R * (255 - brush.A) + brush.R * brush.A) / 255),
                (byte)((White.G * (255 - brush.A) + brush.G * brush.A) / 255),
                (byte)((White.B * (255 - brush.A) + brush.B * brush.A) / 255));

            var inked = sample.Width * sample.Height - sample.Count(White);
            Assert.True(inked >= 60 && sample.Count(ink) >= 40,
                $"The 4 x 24 thumb should print; {brush:X8} composites to {ink:X6}, which landed {sample.Count(ink)} of {inked} ink pixels. top={sample.Top(5)}");
        });
    }

    [Fact]
    public void The_file_withholds_unparsable_double_rows_and_carries_all_four_state_branches()
    {
        var path = Path.Combine(RepositoryRoot(), "src", "FluentJalium", "Styles", "GridSplitter.jalxaml");
        var markup = File.ReadAllText(path);

        Assert.Contains("Property=\"IsMouseOver\"", markup, StringComparison.Ordinal);
        Assert.Contains("Property=\"IsDragging\"", markup, StringComparison.Ordinal);
        Assert.Contains("Property=\"IsEnabled\" Value=\"False\"", markup, StringComparison.Ordinal);
        Assert.Contains("Property=\"Cursor\" Value=\"SizeNS\"", markup, StringComparison.Ordinal);
        var resources = File.ReadAllText(Path.Combine(RepositoryRoot(), "src", "FluentJalium", "ThemeResources", "GridSplitter.jalxaml"));
        Assert.DoesNotContain("<x:Double", resources, StringComparison.Ordinal);
        Assert.DoesNotContain("<sys:Double", resources, StringComparison.Ordinal);
        Assert.DoesNotContain("GridsplitterMinHeight", resources, StringComparison.Ordinal);
        Assert.DoesNotContain("GridsplitterMinWidth", resources, StringComparison.Ordinal);
    }

    private static GridSplitter MountHorizontal(out Grid grid)
    {
        grid = HorizontalGrid();
        var splitter = (GridSplitter)grid.Children[0];
        PixelHarness.Build(grid, 320, 160);
        return splitter;
    }

    private static GridSplitter MountVertical(out Grid grid)
    {
        grid = new Grid
        {
            Width = 320,
            Height = 160,
            Background = new SolidColorBrush(White),
        };
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(6) });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        var splitter = new GridSplitter
        {
            ResizeDirection = GridResizeDirection.Rows,
        };
        Grid.SetRow(splitter, 1);
        grid.Children.Add(splitter);
        PixelHarness.Build(grid, 320, 160);
        return splitter;
    }

    private static Grid HorizontalGrid()
    {
        var grid = new Grid
        {
            Width = 320,
            Height = 160,
            Background = new SolidColorBrush(White),
        };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(6) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var splitter = new GridSplitter();
        Grid.SetColumn(splitter, 1);
        grid.Children.Add(splitter);
        return grid;
    }

    private static void RaiseMouse(GridSplitter splitter, RoutedEvent routedEvent)
    {
        splitter.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
        {
            RoutedEvent = routedEvent,
            Source = splitter,
        });
    }

    private static void Drag(GridSplitter splitter, double horizontal, double vertical)
    {
        splitter.RaiseEvent(new DragStartedEventArgs(0, 0)
        {
            RoutedEvent = Thumb.DragStartedEvent,
            Source = splitter,
        });
        splitter.RaiseEvent(new DragDeltaEventArgs(horizontal, vertical)
        {
            RoutedEvent = Thumb.DragDeltaEvent,
            Source = splitter,
        });
        splitter.RaiseEvent(new DragCompletedEventArgs(horizontal, vertical, false)
        {
            RoutedEvent = Thumb.DragCompletedEvent,
            Source = splitter,
        });
    }

    private sealed class TestPresentationSource : PresentationSource
    {
        public override Visual? RootVisual { get; set; }
        public override bool IsDisposed => false;
        protected override Jalium.UI.Media.CompositionTarget? GetCompositionTargetCore() => null;
    }

    private static object? Resource(string key) => Application.Current?.TryFindResource(key);

    private static Color ColorOf(string key) => ((SolidColorBrush)Resource(key)!).Color;

    private static Color ColorOfBrush(Brush? brush) => Assert.IsType<SolidColorBrush>(brush).Color;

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
