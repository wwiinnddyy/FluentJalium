using FluentJalium.Themes;
using FluentJalium.Tests.Pixel;
using Jalium.UI;
using Jalium.UI.Controls;
using Jalium.UI.Input;
using Jalium.UI.Markup;
using Jalium.UI.Media;

namespace FluentJalium.Tests;

[Collection(AstraThemeRuntimeCollection.Name)]
public sealed class AstraGroupBoxTests
{
    private static readonly Color SurfaceSentinel = Color.FromRgb(0xFF, 0x00, 0xFF);
    private static readonly Color HeaderSentinel = Color.FromRgb(0x00, 0x80, 0xFF);
    private readonly AstraThemeRuntimeFixture _fixture;

    public AstraGroupBoxTests(AstraThemeRuntimeFixture fixture)
    {
        _fixture = fixture;
        _fixture.Run(() =>
        {
            FluentThemeManager.ApplyTheme(FluentThemeVariant.Light);
            FluentThemeManager.ApplyAccent(null);
        });
    }

    [Theory]
    [InlineData("GroupBoxBackground", "ControlFillColorTransparentBrush")]
    [InlineData("GroupBoxBorderBrush", "ControlFillColorTransparentBrush")]
    [InlineData("GroupBoxHeaderForeground", "TextFillColorPrimaryBrush")]
    public void A_group_box_alias_resolves_to_the_object_upstream_names(string alias, string target)
    {
        _fixture.Run(() =>
        {
            var expected = Res(target);
            Assert.NotNull(expected);
            Assert.Same(expected, Res(alias));
        });
    }

    [Fact]
    public void The_unpublishable_header_font_row_is_not_a_resource()
    {
        _fixture.Run(() => Assert.Null(TryRes("GroupBoxHeaderFontSize")));
    }

    [Fact]
    public void The_group_box_takes_our_style_and_keeps_the_native_part_contract()
    {
        _fixture.Run(() =>
        {
            var group = Mount(new GroupBox { Header = "header", Content = "body" }, 320, 140);
            var ours = FluentThemeManager.GetStyle("GroupBoxStyle");

            Assert.Null(group.Style);
            Assert.Same(Template(ours), group.Template);
            Assert.IsType<Grid>(Part(group, "PART_HeaderBorder"));
            Assert.IsType<Border>(Part(group, "PART_ContentBorder"));
            Assert.Equal(new Thickness(0, 0, 0, 16), group.Padding);
            Assert.Equal(new Thickness(0, 4, 0, 12), ((ContentControl)Part(group, "PART_Header")).Margin);
            Assert.Equal(new Thickness(0), ((Border)Part(group, "PART_ContentBorder")).BorderThickness);
        });
    }

    [Fact]
    public void A_null_header_collapses_the_header_row_and_a_value_restores_it()
    {
        _fixture.Run(() =>
        {
            var group = Mount(new GroupBox { Content = "body" }, 320, 140);
            var header = Part(group, "PART_HeaderBorder");
            Assert.Equal(Visibility.Collapsed, header.Visibility);

            group.Header = "header";
            PixelHarness.Settle(20);
            Assert.Equal(Visibility.Visible, header.Visibility);

            group.Header = null;
            PixelHarness.Settle(20);
            Assert.Equal(Visibility.Collapsed, header.Visibility);
        });
    }

    [Fact]
    public void The_header_background_falls_back_to_the_control_and_honours_an_override()
    {
        _fixture.Run(() =>
        {
            var background = new SolidColorBrush(SurfaceSentinel);
            var overrideBrush = new SolidColorBrush(HeaderSentinel);
            var group = Mount(new GroupBox { Header = "header", Content = "body", Background = background }, 320, 140);
            var header = (Panel)Part(group, "PART_HeaderBorder");

            Assert.Same(background, header.Background);
            group.HeaderBackground = overrideBrush;
            Assert.Same(overrideBrush, header.Background);
            group.HeaderBackground = null;
            Assert.Same(background, header.Background);
        });
    }

    [Fact]
    public void The_default_header_is_twenty_dip_and_the_content_stays_at_body_size()
    {
        _fixture.Run(() =>
        {
            var group = Mount(new GroupBox { Header = "_Group", Content = "body" }, 320, 140);
            var access = PixelHarness.Descendant<AccessText>(Part(group, "PART_Header"));
            var content = PixelHarness.Descendant<TextBlock>(Part(group, "PART_ContentPresenter"));

            Assert.NotNull(access);
            Assert.Equal(20d, access.FontSize);
            Assert.Equal('G', access.AccessKey);
            Assert.NotNull(content);
            Assert.Equal(14d, content.FontSize);
        });
    }

    [Fact]
    public void An_explicit_header_template_replaces_the_default_typography()
    {
        _fixture.Run(() =>
        {
            var headerTemplate = ParseDataTemplate("<TextBlock Text=\"{Binding}\" FontSize=\"17\" Foreground=\"#FF112233\" />");
            var group = Mount(new GroupBox { Header = "header", Content = "body", HeaderTemplate = headerTemplate }, 320, 140);
            var text = PixelHarness.Descendant<TextBlock>(Part(group, "PART_Header"));

            Assert.NotNull(text);
            Assert.Equal("header", text.Text);
            Assert.Equal(17d, text.FontSize);
            Assert.Equal(Color.FromRgb(0x11, 0x22, 0x33), Assert.IsType<SolidColorBrush>(text.Foreground).Color);
        });
    }

    [Fact]
    public void A_header_template_selector_is_not_preempted_by_the_default_header()
    {
        _fixture.Run(() =>
        {
            var selector = new SelectingHeaderTemplate
            {
                Template = ParseDataTemplate("<TextBlock Text=\"{Binding}\" FontSize=\"18\" />"),
            };
            var group = Mount(new GroupBox
            {
                Header = "selected",
                Content = "body",
                HeaderTemplateSelector = selector,
            }, 320, 140);
            var text = PixelHarness.Descendant<TextBlock>(Part(group, "PART_Header"));

            Assert.True(selector.Calls > 0);
            Assert.NotNull(text);
            Assert.Equal("selected", text.Text);
            Assert.Equal(18d, text.FontSize);
        });
    }

    [Fact]
    public void A_selector_that_returns_null_keeps_the_default_access_text_and_format()
    {
        _fixture.Run(() =>
        {
            var selector = new SelectingHeaderTemplate();
            var group = Mount(new GroupBox
            {
                Header = "_Group",
                HeaderStringFormat = "Options {0}",
                HeaderTemplateSelector = selector,
                Content = "body",
            }, 320, 140);
            var text = PixelHarness.Descendant<AccessText>(Part(group, "PART_Header"));

            Assert.True(selector.Calls > 0);
            Assert.NotNull(text);
            Assert.Equal("Options _Group", text.Text);
            Assert.Equal('G', text.AccessKey);
            Assert.Equal(20d, text.FontSize);
        });
    }

    [Fact]
    public void Header_and_content_string_formats_reach_their_own_presenters()
    {
        _fixture.Run(() =>
        {
            var group = Mount(new GroupBox
            {
                Header = "_Group",
                HeaderStringFormat = "Options {0}",
                Content = 42,
                ContentStringFormat = "Value {0}",
            }, 320, 140);
            var header = PixelHarness.Descendant<AccessText>(Part(group, "PART_Header"));
            var content = PixelHarness.Descendant<TextBlock>(Part(group, "PART_ContentPresenter"));

            Assert.NotNull(header);
            Assert.Equal("Options _Group", header.Text);
            Assert.NotNull(content);
            Assert.Equal("Value 42", content.Text);
        });
    }

    [Fact]
    public void Header_and_content_keep_distinct_objects_and_templates()
    {
        _fixture.Run(() =>
        {
            var header = new Border { Width = 80, Height = 20, Background = new SolidColorBrush(HeaderSentinel) };
            var content = new Button { Content = "body" };
            var group = Mount(new GroupBox { Header = header, Content = content }, 320, 140);

            Assert.Same(header, ((ContentControl)Part(group, "PART_Header")).Content);
            Assert.Same(content, ((ContentPresenter)Part(group, "PART_ContentPresenter")).Content);
        });
    }

    [Fact]
    public void Wrongly_typed_parts_mount_but_disable_the_native_header_updates()
    {
        _fixture.Run(() =>
        {
            var template = ParseTemplate("""
                <Grid xmlns="http://schemas.jalium.ui/2024">
                  <Border Name="PART_HeaderBorder" Background="#FFFF00FF" />
                  <Grid Name="PART_ContentBorder" />
                </Grid>
                """);
            var group = new GroupBox
            {
                Background = new SolidColorBrush(SurfaceSentinel),
                Template = template,
            };
            Mount(group, 320, 140);

            var header = Part(group, "PART_HeaderBorder");
            Assert.Equal(Visibility.Visible, header.Visibility);
            Assert.IsNotAssignableFrom<Panel>(header);
            Assert.NotSame(group.Background, ((Border)header).Background);
        });
    }

    [Fact]
    public void The_header_mnemonic_reaches_the_native_focus_move_through_a_synthetic_dispatch()
    {
        _fixture.Run(() =>
        {
            var button = new Button { Content = "first" };
            var group = Mount(new GroupBox { Header = "_Group", Content = button }, 320, 140);
            var access = PixelHarness.Descendant<AccessText>(Part(group, "PART_Header"));
            Assert.NotNull(access);
            Assert.Equal('G', access.AccessKey);

            AccessKeyManager.Register("G", group);
            try
            {
                Assert.True(AccessKeyManager.ProcessKey("G", isMultiple: false));
                Assert.True(button.IsFocused);
            }
            finally
            {
                AccessKeyManager.Unregister("G", group);
            }
        });
    }

    [Fact]
    public void The_light_group_box_keeps_the_borderless_fluent_surface()
    {
        _fixture.Run(() => PixelHarness.AssertNoSurfaceLands(
            new GroupBox { Header = "header", Content = "body" },
            PixelHarness.LightPage, 320, 140, "the light GroupBox surface"));
    }

    [Fact]
    public void The_group_box_background_token_reaches_pixels()
    {
        _fixture.Run(() =>
        {
            var brush = Assert.IsType<SolidColorBrush>(Res("ControlFillColorTransparentBrush"));
            var original = brush.Color;
            brush.Color = SurfaceSentinel;
            try
            {
                var group = new GroupBox { Header = "header", Content = "body" };
                PixelHarness.Build(group, 320, 140);
                PixelHarness.Settle(60);
                var capture = PixelHarness.Render(group, 320, 140);

                Assert.True(capture.Stable, $"capture never settled: {capture.Top(6)}");
                Assert.True(capture.Count(SurfaceSentinel) > 20_000,
                    $"the GroupBox background token did not reach pixels: {capture.Top(6)}");
            }
            finally
            {
                brush.Color = original;
            }
        });
    }

    private static T Mount<T>(T element, int width, int height) where T : FrameworkElement
    {
        PixelHarness.Build(element, width, height);
        PixelHarness.Settle(20);
        return element;
    }

    private static FrameworkElement Part(DependencyObject root, string name) =>
        PixelHarness.Named(root, name) ?? throw new InvalidOperationException($"No part named {name}.");

    private static object? TryRes(string key) => Application.Current!.TryFindResource(key);

    private static Brush Res(string key) => (Brush)Application.Current!.TryFindResource(key)!;

    private static ControlTemplate Template(Style style) =>
        (ControlTemplate)style.Setters.Cast<object>().OfType<Setter>()
            .First(static setter => (setter.Property?.Name ?? setter.PropertyName) == "Template").Value!;

    private static ControlTemplate ParseTemplate(string markup)
    {
        var dictionary = (ResourceDictionary)XamlReader.Parse($"""
            <ResourceDictionary xmlns="http://schemas.jalium.ui/2024"
                                xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
              <ControlTemplate x:Key="ProbeTemplate" TargetType="GroupBox">{markup}</ControlTemplate>
            </ResourceDictionary>
            """)!;
        return (ControlTemplate)dictionary["ProbeTemplate"]!;
    }

    private static DataTemplate ParseDataTemplate(string markup) =>
        (DataTemplate)XamlReader.Parse($"""
            <DataTemplate xmlns="http://schemas.jalium.ui/2024">{markup}</DataTemplate>
            """)!;

    private sealed class SelectingHeaderTemplate : DataTemplateSelector
    {
        public DataTemplate? Template { get; set; }
        public int Calls { get; private set; }

        public override DataTemplate? SelectTemplate(object? item, DependencyObject container)
        {
            Calls++;
            return Template;
        }
    }
}
