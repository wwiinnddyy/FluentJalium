using System.Reflection;
using FluentJalium.Gallery;
using FluentJalium.Localization;
using FluentJalium.Themes;
using FluentJalium.Tests.Pixel;
using Jalium.UI;
using Jalium.UI.Controls;
using Jalium.UI.Controls.Primitives;
using Jalium.UI.Documents;
using Jalium.UI.Input;
using Jalium.UI.Markup;
using Jalium.UI.Navigation;
using Jalium.UI.Media;

namespace FluentJalium.Tests;

[Collection(AstraThemeRuntimeCollection.Name)]
public sealed class AstraBaseControlTests
{
    private static readonly Color SurfaceSentinel = Color.FromRgb(0x12, 0x34, 0x56);
    private static readonly Color BorderSentinel = Color.FromRgb(0xFE, 0x12, 0x98);
    private static readonly Color SelectedSentinel = Color.FromRgb(0x20, 0x70, 0xB0);
    private static readonly Color IndicatorSentinel = Color.FromRgb(0xF0, 0x40, 0x90);

    private readonly AstraThemeRuntimeFixture _fixture;

    public AstraBaseControlTests(AstraThemeRuntimeFixture fixture)
    {
        _fixture = fixture;
        _fixture.Run(() =>
        {
            FluentThemeManager.ApplyTheme(FluentThemeVariant.Light);
            FluentThemeManager.ApplyAccent(null);
        });
    }

    [Fact]
    public void Content_and_items_bases_remain_opt_in_while_leaf_families_are_implicit()
    {
        _fixture.Run(() =>
        {
            var content = new ContentControl { Content = "content" };
            var items = new ItemsControl();
            PixelHarness.Build(content, 160, 40);
            PixelHarness.Build(items, 160, 40);

            Assert.Multiple(
                () => Assert.Null(content.Style),
                () => Assert.Null(content.Template),
                () => Assert.Null(items.Style),
                () => Assert.Null(items.Template),
                () => Assert.NotNull(FluentThemeManager.GetStyle("AstraContentControlStyle")),
                () => Assert.NotNull(FluentThemeManager.GetStyle("AstraGroupItemStyle")),
                () => Assert.NotNull(FluentThemeManager.GetStyle("AstraItemsControlStyle")),
                () => Assert.NotNull(FluentThemeManager.GetStyle("AstraLabelStyle")),
                () => Assert.NotNull(FluentThemeManager.GetStyle("AstraFrameStyle")),
                () => Assert.NotNull(FluentThemeManager.GetStyle("AstraPageStyle")),
                () => Assert.NotNull(FluentThemeManager.GetStyle("AstraToolBarStyle")),
                () => Assert.NotNull(FluentThemeManager.GetStyle("AstraStatusBarStyle")),
                () => Assert.NotNull(FluentThemeManager.GetStyle("AstraStatusBarItemStyle")),
                () => Assert.NotNull(FluentThemeManager.GetStyle("AstraTabControlStyle")),
                () => Assert.NotNull(FluentThemeManager.GetStyle("AstraTabItemStyle")));
        });
    }

    [Fact]
    public void The_keyed_content_style_keeps_direct_content_and_template_selection()
    {
        _fixture.Run(() =>
        {
            var selector = new ChoosingTemplate { Template = Template("<TextBlock Text=\"{Binding}\" FontSize=\"19\" />") };
            var content = new ContentControl
            {
                Style = FluentThemeManager.GetStyle("AstraContentControlStyle"),
                Content = "selected",
                ContentTemplateSelector = selector,
            };
            PixelHarness.Build(content, 180, 40);

            var text = PixelHarness.Descendant<TextBlock>(content);
            Assert.True(selector.Calls > 0);
            Assert.NotNull(text);
            Assert.Equal("selected", text.Text);
            Assert.Equal(19d, text.FontSize);
            Assert.Equal(14d, content.FontSize);
            Assert.Same(Resource("TextFillColorPrimaryBrush"), content.Foreground);
        });
    }

    [Fact]
    public void The_keyed_items_template_builds_a_presenter_and_generated_containers()
    {
        _fixture.Run(() =>
        {
            var items = new ItemsControl
            {
                Style = FluentThemeManager.GetStyle("AstraItemsControlStyle"),
                ItemsSource = new[] { "first", "second" },
            };
            PixelHarness.Build(items, 180, 80);

            var presenter = PixelHarness.Descendant<ItemsPresenter>(items);
            var containers = Containers(items);
            Assert.NotNull(presenter);
            Assert.Equal(2, containers.Count);
            Assert.Equal(new[] { "first", "second" }, containers.Select(static container => container.Content));
            Assert.Equal(new object[] { "first", "second" }, containers.Select(static container => container.DataContext));
        });
    }

    [Fact]
    public void Items_panel_container_style_and_item_template_selector_remain_authoritative()
    {
        _fixture.Run(() =>
        {
            var selector = new ChoosingTemplate { Template = Template("<TextBlock Text=\"{Binding}\" FontSize=\"18\" />") };
            var containerStyle = new Style(typeof(ContentPresenter));
            containerStyle.Setters.Add(new Setter(FrameworkElement.MarginProperty, new Thickness(3)));
            var items = new ItemsControl
            {
                Style = FluentThemeManager.GetStyle("AstraItemsControlStyle"),
                ItemsSource = new[] { "one", "two" },
                ItemsPanel = PanelTemplate("<WrapPanel />"),
                ItemContainerStyle = containerStyle,
                ItemTemplateSelector = selector,
            };
            PixelHarness.Build(items, 180, 80);

            var panel = PixelHarness.Descendant<WrapPanel>(items);
            var containers = Containers(items);
            Assert.NotNull(panel);
            Assert.True(selector.Calls > 0);
            Assert.Equal(2, containers.Count);
            Assert.All(containers, container =>
            {
                Assert.Same(containerStyle, container.Style);
                Assert.Equal(new Thickness(3), container.Margin);
                Assert.Equal(18d, Assert.IsType<TextBlock>(PixelHarness.Descendant<TextBlock>(container)).FontSize);
            });
        });
    }

    [Fact]
    public void GroupItem_implicit_style_builds_a_themed_header_without_a_control_template()
    {
        _fixture.Run(() =>
        {
            var group = new GroupItem { Content = "Section" };
            PixelHarness.Build(group, 240, 40);

            var header = Assert.IsType<TextBlock>(PixelHarness.Named(group, "GroupHeaderText"));
            Assert.Multiple(
                () => Assert.Null(group.Template),
                () => Assert.NotNull(group.ContentTemplate),
                () => Assert.False(group.IsTabStop),
                () => Assert.Equal("Section", header.Text),
                () => Assert.Same(Resource("TextFillColorPrimaryBrush"), header.Foreground),
                () => Assert.Equal(14d, header.FontSize),
                () => Assert.Equal(TextWrapping.NoWrap, header.TextWrapping));
        });
    }

    [Fact]
    public void GroupItem_default_header_follows_the_theme_flip()
    {
        _fixture.Run(() =>
        {
            var group = new GroupItem { Content = "Section" };
            PixelHarness.Build(group, 240, 40);
            var header = Assert.IsType<TextBlock>(PixelHarness.Named(group, "GroupHeaderText"));
            var light = ColorOf(header.Foreground);

            FluentThemeManager.ApplyTheme(FluentThemeVariant.Dark);
            try
            {
                PixelHarness.Build(group, 240, 40);
                var dark = ColorOf(header.Foreground);
                Assert.Multiple(
                    () => Assert.NotEqual(light, dark),
                    () => Assert.Equal(ColorOf(Resource("TextFillColorPrimaryBrush")), dark));
            }
            finally
            {
                FluentThemeManager.ApplyTheme(FluentThemeVariant.Light);
            }
        });
    }

    [Fact]
    public void GroupItem_local_content_template_replaces_the_default_header()
    {
        _fixture.Run(() =>
        {
            var group = new GroupItem
            {
                Content = "Section",
                ContentTemplate = Template("<TextBlock Name='CustomGroupText' Text='{Binding}' FontSize='23' Foreground='#FF123456' />"),
            };
            PixelHarness.Build(group, 240, 40);

            var header = Assert.IsType<TextBlock>(PixelHarness.Named(group, "CustomGroupText"));
            Assert.Multiple(
                () => Assert.Null(PixelHarness.Named(group, "GroupHeaderText")),
                () => Assert.Equal("Section", header.Text),
                () => Assert.Equal(23d, header.FontSize),
                () => Assert.Equal(SurfaceSentinel, ColorOf(header.Foreground)));
        });
    }

    [Fact]
    public void GroupItem_visual_content_bypasses_the_default_string_template()
    {
        _fixture.Run(() =>
        {
            var content = new Border { Name = "VisualGroupContent", Width = 80, Height = 20 };
            var group = new GroupItem { Content = content };
            PixelHarness.Build(group, 240, 40);

            Assert.Multiple(
                () => Assert.Same(content, VisualTreeHelper.GetChild(group, 0)),
                () => Assert.Null(PixelHarness.Named(group, "GroupHeaderText")));
        });
    }

    [Fact]
    public void Label_keeps_its_native_border_part_and_transparent_default_surface()
    {
        _fixture.Run(() =>
        {
            var label = new Label { Content = "_Name", Target = new TextBox() };
            PixelHarness.Build(label, 160, 32);

            var border = PixelHarness.Named(label, "LabelBorder");
            var text = PixelHarness.Descendant<TextBlock>(label);
            var access = PixelHarness.Descendant<AccessText>(label);
            Assert.IsType<Border>(border);
            Assert.NotNull(text);
            Assert.NotNull(access);
            Assert.Multiple(
                () => Assert.Equal(ColorOf(Resource("ControlFillColorTransparentBrush")), ColorOf(label.Background)),
                () => Assert.Equal(new Thickness(0), label.BorderThickness),
                () => Assert.Equal(14d, label.FontSize),
                () => Assert.Same(Resource("TextFillColorPrimaryBrush"), label.Foreground),
                () => Assert.Equal("Name", text.Text),
                () => Assert.Equal('N', access.AccessKey));
        });
    }

    [Fact]
    public void Label_pointer_activation_moves_focus_to_its_target()
    {
        _fixture.Run(() =>
        {
            var target = new TextBox();
            var label = new Label { Content = new Border { Width = 80, Height = 20 }, Target = target };
            var root = new Grid();
            root.Children.Add(label);
            root.Children.Add(target);
            PixelHarness.Build(root, 240, 80);

            label.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
            {
                RoutedEvent = UIElement.MouseDownEvent,
                Source = label,
            });
            Assert.True(target.IsFocused);
        });
    }

    [Fact]
    public void Frame_stays_property_only_and_presents_navigation_content_directly()
    {
        _fixture.Run(() =>
        {
            var content = new Border { Width = 80, Height = 20 };
            var frame = new Frame { Content = content, NavigationUIVisibility = NavigationUIVisibility.Hidden };
            PixelHarness.Build(frame, 180, 80);

            Assert.Multiple(
                () => Assert.Null(frame.Template),
                () => Assert.Same(content, frame.Content),
                () => Assert.NotNull(PixelHarness.Descendant<Border>(frame)),
                () => Assert.Equal(14d, frame.FontSize),
                () => Assert.Equal(new Thickness(0), frame.Padding));
        });
    }

    [Fact]
    public void Page_paints_its_native_background_without_a_second_template_surface()
    {
        _fixture.Run(() =>
        {
            var content = new Button { Content = "page content" };
            var page = new Page { Background = Brush(SurfaceSentinel), Content = content };
            PixelHarness.Build(page, 240, 120);
            var sample = PixelHarness.Render(page, 240, 120);

            Assert.True(sample.Stable, $"Page capture never settled: {sample.Top(6)}");
            Assert.Null(page.Template);
            Assert.Same(content, page.Content);
            Assert.NotNull(PixelHarness.Descendant<Button>(page));
            Assert.True(sample.Count(SurfaceSentinel) > 10_000,
                $"the native Page background did not land: {sample.Top(6)}");
        });
    }

    [Fact]
    public void ToolBar_keeps_its_native_panel_and_overflow_property_without_a_template()
    {
        _fixture.Run(() =>
        {
            var toolbar = new ToolBar();
            toolbar.Items.Add(new Button { Content = "one" });
            toolbar.Items.Add(new Button { Content = "two" });
            PixelHarness.Build(toolbar, 260, 48);

            Assert.Null(toolbar.Template);
            Assert.NotNull(PixelHarness.Descendant<ToolBarPanel>(toolbar));
            Assert.Equal(2, toolbar.Items.Count);
            toolbar.IsOverflowOpen = true;
            PixelHarness.Settle(10);
            Assert.True(toolbar.IsOverflowOpen);
            toolbar.IsOverflowOpen = false;
        });
    }

    [Fact]
    public void ToolBar_background_token_reaches_the_native_surface()
    {
        _fixture.Run(() =>
        {
            var toolbar = new ToolBar();
            var brush = Assert.IsType<SolidColorBrush>(Resource("ControlFillColorDefaultBrush"));
            var original = brush.Color;
            brush.Color = SurfaceSentinel;
            try
            {
                PixelHarness.AssertSurfaceLands(toolbar, static subject => subject, PixelHarness.LightPage,
                    260, 48, 5_000, "the ToolBar background");
            }
            finally
            {
                brush.Color = original;
            }
        });
    }

    [Fact]
    public void StatusBar_keeps_horizontal_native_items_and_paints_its_top_rule()
    {
        _fixture.Run(() =>
        {
            var first = new StatusBarItem { Content = "Ready" };
            var second = new StatusBarItem { Content = "Saved" };
            var status = new StatusBar { Background = Brush(SurfaceSentinel), BorderBrush = Brush(BorderSentinel) };
            status.Items.Add(first);
            status.Items.Add(second);
            PixelHarness.Build(status, 240, 40);
            var sample = PixelHarness.Render(status, 240, 40);

            Assert.True(sample.Stable, $"StatusBar capture never settled: {sample.Top(6)}");
            Assert.Null(status.Template);
            Assert.Equal(new Thickness(0, 1, 0, 0), status.BorderThickness);
            Assert.Multiple(
                () => Assert.Equal(new Thickness(8, 0), first.Padding),
                () => Assert.Null(first.Template));
            Assert.True(first.TranslatePoint(new Point(), status).X < second.TranslatePoint(new Point(), status).X);
            Assert.Equal(PixelHarness.PixelKey(BorderSentinel), PixelHarness.PixelAt(status, 120, 0));
            Assert.True(sample.Count(SurfaceSentinel) > 5_000,
                $"the StatusBar background did not land: {sample.Top(6)}");
        });
    }

    [Fact]
    public void TabControl_and_TabItem_keep_native_selection_content_and_indicator_painting()
    {
        _fixture.Run(() =>
        {
            var first = new TabItem { Header = "first", Content = "first body" };
            var second = new TabItem
            {
                Header = "second",
                Content = "second body",
                SelectedBackground = Brush(SelectedSentinel),
                IndicatorBrush = Brush(IndicatorSentinel),
            };
            var tabs = new TabControl();
            tabs.Items.Add(first);
            tabs.Items.Add(second);
            tabs.SelectedIndex = 1;
            PixelHarness.Build(tabs, 300, 120);
            var sample = PixelHarness.Render(tabs, 300, 120);

            Assert.True(sample.Stable, $"TabControl capture never settled: {sample.Top(6)}");
            Assert.Multiple(
                () => Assert.Null(tabs.Template),
                () => Assert.Null(first.Template),
                () => Assert.Equal(0, VisualTreeHelper.GetChildrenCount(first)),
                () => Assert.True(first.IsSelected == false),
                () => Assert.True(second.IsSelected),
                () => Assert.Same(second.Content, tabs.SelectedContent),
                () => Assert.Equal(36d, tabs.TabStripHeight),
                () => Assert.True(sample.Count(SelectedSentinel) > 500,
                    $"the selected tab surface did not land: {sample.Top(6)}"),
                () => Assert.True(sample.Count(IndicatorSentinel) > 20,
                    $"the selected tab indicator did not land: {sample.Top(6)}"));
        });
    }

    [Fact]
    public void TabItem_style_supplies_rest_hover_selected_and_indicator_brushes()
    {
        _fixture.Run(() =>
        {
            var item = new TabItem { Header = "tab" };
            var tabs = new TabControl();
            tabs.Items.Add(item);
            PixelHarness.Build(tabs, 180, 80);

            Assert.Multiple(
                () => Assert.Equal(ColorOf(Resource("ControlFillColorTransparentBrush")), ColorOf(item.Background)),
                () => Assert.Same(Resource("ControlFillColorSecondaryBrush"), item.HoverBackground),
                () => Assert.Same(Resource("ControlFillColorDefaultBrush"), item.SelectedBackground),
                () => Assert.Same(Resource("AccentFillColorDefaultBrush"), item.IndicatorBrush),
                () => Assert.Equal(2d, item.IndicatorHeight),
                () => Assert.Equal(32d, item.MinHeight));
        });
    }

    [Fact]
    public void HeaderedContentControl_Hyperlink_and_WrapPanel_are_not_implicitly_retemplated()
    {
        _fixture.Run(() =>
        {
            var headered = new HeaderedContentControl { Header = "header", Content = "content" };
            var hyperlink = new Hyperlink(new Run("link"));
            var wrap = new WrapPanel();
            PixelHarness.Build(headered, 160, 40);
            PixelHarness.Build(wrap, 160, 40);

            Assert.Multiple(
                () => Assert.Null(headered.Style),
                () => Assert.Null(headered.Template),
                () => Assert.Null(wrap.Style),
                () => Assert.Equal("link", hyperlink.Inlines.OfType<Run>().Single().Text));
        });
    }

    [Fact]
    public void WrapPanel_keeps_orientation_fixed_item_sizes_spacing_and_reflow()
    {
        _fixture.Run(() =>
        {
            var first = Fixed(80, 20);
            var second = Fixed(80, 20);
            var third = Fixed(80, 20);
            var wrap = new WrapPanel
            {
                Width = 250,
                Orientation = Orientation.Horizontal,
                ItemWidth = 80,
                ItemHeight = 20,
                HorizontalSpacing = 10,
                VerticalSpacing = 6,
            };
            wrap.Children.Add(first);
            wrap.Children.Add(second);
            wrap.Children.Add(third);
            PixelHarness.Build(wrap, 250, 100);

            Assert.Equal(new Size(80, 20), new Size(first.ActualWidth, first.ActualHeight));
            Assert.Equal(90d, second.TranslatePoint(new Point(), wrap).X, 1);
            wrap.Width = 100;
            wrap.UpdateLayout();
            Assert.True(third.TranslatePoint(new Point(), wrap).Y > first.TranslatePoint(new Point(), wrap).Y);

            wrap.Orientation = Orientation.Vertical;
            wrap.Width = 250;
            wrap.Height = 50;
            wrap.UpdateLayout();
            Assert.True(second.TranslatePoint(new Point(), wrap).Y > first.TranslatePoint(new Point(), wrap).Y);
        });
    }

    [Fact]
    public void CommandBarFlyout_still_opens_and_closes_through_the_native_popup()
    {
        _fixture.Run(() =>
        {
            var anchor = new Button { Content = "commands" };
            var flyout = new CommandBarFlyout();
            PixelHarness.Build(anchor, 160, 40);
            flyout.ShowAt(anchor);
            try
            {
                Assert.True(flyout.IsOpen);
            }
            finally
            {
                flyout.Hide();
            }
            PixelHarness.Settle(10);
            Assert.False(flyout.IsOpen);
        });
    }

    [Fact]
    public void Gallery_constructs_and_localizes_the_native_base_control_samples()
    {
        _fixture.Run(() =>
        {
            GalleryText.Register();
            UiText.SetLanguage(UiLanguage.English);
            var window = new MainWindow();
            try
            {
                var label = GalleryControl<Label>(window, "SampleBaseLabel");
                var frame = GalleryControl<Frame>(window, "SampleFrame");
                var page = GalleryControl<Page>(window, "SamplePage");
                var group = GalleryControl<GroupItem>(window, "SampleGroupItem");
                var visualGroup = GalleryControl<GroupItem>(window, "SampleVisualGroupItem");
                var toolbar = GalleryControl<ToolBar>(window, "SampleToolBar");
                var status = GalleryControl<StatusBar>(window, "SampleStatusBar");
                var tabs = GalleryControl<TabControl>(window, "SampleTabControl");
                PixelHarness.Build(group, 240, 40);
                PixelHarness.Build(visualGroup, 240, 60);
                var groupHeader = Assert.IsType<TextBlock>(PixelHarness.Named(group, "GroupHeaderText"));
                var visualContent = Assert.IsType<Border>(visualGroup.Content);

                Assert.Multiple(
                    () => Assert.Equal("Display name", label.Content),
                    () => Assert.NotNull(label.Template),
                    () => Assert.Equal("Frame content", Assert.IsType<TextBlock>(frame.Content).Text),
                    () => Assert.Null(frame.Template),
                    () => Assert.Equal("Page content", Assert.IsType<TextBlock>(page.Content).Text),
                    () => Assert.Null(page.Template),
                    () => Assert.Equal("Section header", groupHeader.Text),
                    () => Assert.NotNull(group.ContentTemplate),
                    () => Assert.Null(group.Template),
                    () => Assert.Same(visualContent, VisualTreeHelper.GetChild(visualGroup, 0)),
                    () => Assert.Single(toolbar.Items),
                    () => Assert.Null(toolbar.Template),
                    () => Assert.Equal(2, status.Items.Count),
                    () => Assert.Equal(new Thickness(0, 1, 0, 0), status.BorderThickness),
                    () => Assert.Equal("Details", Assert.IsType<TextBlock>(tabs.SelectedContent).Text),
                    () => Assert.Null(tabs.Template));

                UiText.SetLanguage(UiLanguage.ZhHans);
                Assert.Multiple(
                    () => Assert.Equal("显示名称", label.Content),
                    () => Assert.Equal("帧内容", Assert.IsType<TextBlock>(frame.Content).Text),
                    () => Assert.Equal("页面内容", Assert.IsType<TextBlock>(page.Content).Text),
                    () => Assert.Equal("章节标题", Assert.IsType<TextBlock>(PixelHarness.Named(group, "GroupHeaderText")).Text),
                    () => Assert.Equal("详细信息", Assert.IsType<TextBlock>(tabs.SelectedContent).Text));
            }
            finally
            {
                UiText.SetLanguage(UiLanguage.English);
                window.Close();
            }
        });
    }

    private static T GalleryControl<T>(MainWindow window, string name) where T : FrameworkElement
    {
        var field = typeof(MainWindow).GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException($"The Gallery field {name} was not generated.");
        return Assert.IsAssignableFrom<T>(field.GetValue(window));
    }

    private static object Resource(string key) => Application.Current!.TryFindResource(key)
        ?? throw new InvalidOperationException($"Missing resource {key}.");

    private static SolidColorBrush Brush(Color color) => new(color);

    private static Color ColorOf(object? brush) => brush is SolidColorBrush solid
        ? solid.Color
        : throw new InvalidOperationException($"Expected a brush, got {brush?.GetType().Name}: '{brush}'.");

    private static DataTemplate Template(string markup) => (DataTemplate)XamlReader.Parse($"""
        <DataTemplate xmlns="http://schemas.jalium.ui/2024">{markup}</DataTemplate>
        """)!;

    private static ItemsPanelTemplate PanelTemplate(string markup) => (ItemsPanelTemplate)XamlReader.Parse($"""
        <ItemsPanelTemplate xmlns="http://schemas.jalium.ui/2024">{markup}</ItemsPanelTemplate>
        """)!;

    private static Border Fixed(double width, double height) => new() { Width = width, Height = height };

    private static List<ContentPresenter> Containers(DependencyObject root)
    {
        var result = new List<ContentPresenter>();
        Collect(root);
        return result;

        void Collect(DependencyObject current)
        {
            var count = VisualTreeHelper.GetChildrenCount(current);
            for (var index = 0; index < count; index++)
            {
                var child = VisualTreeHelper.GetChild(current, index);
                if (child is ContentPresenter presenter) result.Add(presenter);
                if (child is not null) Collect(child);
            }
        }
    }

    private sealed class ChoosingTemplate : DataTemplateSelector
    {
        public DataTemplate? Template { get; init; }
        public int Calls { get; private set; }

        public override DataTemplate? SelectTemplate(object? item, DependencyObject container)
        {
            Calls++;
            return Template;
        }
    }
}
