using System.Reflection;
using FluentJalium.Tests.Pixel;
using FluentJalium.Themes;
using Jalium.UI;
using Jalium.UI.Controls;
using Jalium.UI.Controls.Ribbon;
using Jalium.UI.Markup;
using Jalium.UI.Media;

namespace FluentJalium.Tests;

/// <summary>
/// The native Ribbon family. There is no upstream parity to hold this layer to: the pinned WinUI commit declares no
/// <c>runtimeclass Ribbon</c> and ModernWpf ships no Ribbon style, so what these tests pin is the boundary the R0
/// probe measured (spike/RibbonProbe, docs/astra/adaptation/s6u-ribbon-raw.txt) - which surfaces a style actually
/// reaches, which members are plain CLR, and which advertised capabilities the runtime does not have.
/// </summary>
/// <remarks>
/// The negative legs are the point. A colour setter on the bare shell moves no pixels, a ControlTemplate on a
/// self-painted menu item is stored and never built, and RibbonComboBox receives Menu's template rather than
/// ComboBox's. Asserting those keeps a later batch from publishing rows that look shipped and do nothing.
/// </remarks>
[Collection(AstraThemeRuntimeCollection.Name)]
public sealed class AstraRibbonTests
{
    private readonly AstraThemeRuntimeFixture _fixture;

    public AstraRibbonTests(AstraThemeRuntimeFixture fixture)
    {
        _fixture = fixture;
        _fixture.Run(() =>
        {
            FluentThemeManager.ApplyTheme(FluentThemeVariant.Light);
            FluentThemeManager.ApplyAccent(null);
        });
    }

    /// <summary>
    /// Probe G: the derived template bases build the very parts Astra's own row for their base publishes, name for
    /// name. That is the evidence the implicit lookup reaches a derived type, and the reason the keyed rows in
    /// Styles/Ribbon.jalxaml are BasedOn rather than a second template.
    /// </summary>
    [Theory]
    [InlineData("button", "Surface")]
    [InlineData("toggle", "Surface")]
    [InlineData("check", "CheckRoot")]
    [InlineData("text", "OuterBorder")]
    [InlineData("menu", "LayoutRoot")]
    public void The_template_bases_build_the_astra_part_they_inherit(string kind, string part)
    {
        _fixture.Run(() =>
        {
            var element = Create(kind);
            PixelHarness.Build(element, 220, 40);

            Assert.NotNull(PixelHarness.Named(element, part));
        });
    }

    /// <summary>
    /// Probe G's exception, and the reason this type is styled as a menu surface: its base is
    /// <c>RibbonMenuButton : Menu</c>, so it builds Menu's LayoutRoot and never ComboBox's PART_MainBorder.
    /// </summary>
    [Fact]
    public void The_ribbon_combo_box_builds_the_menu_surface_not_the_combo_box_one()
    {
        _fixture.Run(() =>
        {
            var combo = new RibbonComboBox { Width = 180 };
            combo.Items.Add("One");
            PixelHarness.Build(combo, 180, 32);

            Assert.NotNull(PixelHarness.Named(combo, "LayoutRoot"));
            Assert.Null(PixelHarness.Named(combo, "PART_MainBorder"));
            Assert.Null(PixelHarness.Named(combo, "PART_Popup"));
        });
    }

    /// <summary>
    /// Probe C: the native MenuItem stores a Template and never instantiates it. A content template on this branch
    /// is therefore not a ghost - it is dead - and the colour-only contract is the only one that reaches pixels.
    /// </summary>
    [Fact]
    public void A_content_template_on_a_ribbon_menu_item_is_stored_and_never_built()
    {
        _fixture.Run(() =>
        {
            var template = (ControlTemplate)XamlReader.Parse("""
                <ControlTemplate xmlns="http://schemas.jalium.ui/2024" TargetType="RibbonMenuItem">
                  <Border x:Name="ProbeDeadRoot" Background="#FF00FF00" />
                </ControlTemplate>
                """)!;
            var item = new RibbonMenuItem { Header = "Item", Template = template };
            PixelHarness.Build(item, 200, 32);

            Assert.Same(template, item.Template);
            Assert.Null(PixelHarness.Named(item, "ProbeDeadRoot"));
        });
    }

    [Fact]
    public void The_ribbon_file_publishes_no_template_and_no_shell_row()
    {
        var markup = File.ReadAllText(Path.Combine(RepositoryRoot(), "src", "FluentJalium", "Styles", "Ribbon.jalxaml"));

        Assert.DoesNotContain("<ControlTemplate", markup, StringComparison.Ordinal);
        foreach (var shell in new[]
                 {
                     "Ribbon", "RibbonTab", "RibbonGroup", "RibbonQuickAccessToolBar",
                     "RibbonGallery", "RibbonGalleryCategory", "RibbonGalleryItem", "RibbonContextualTabGroup",
                 })
        {
            Assert.DoesNotContain($"TargetType=\"{shell}\"", markup, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void The_shell_types_resolve_no_astra_style_row()
    {
        _fixture.Run(() =>
        {
            foreach (var type in new[]
                     {
                         typeof(Ribbon), typeof(RibbonTab), typeof(RibbonGroup), typeof(RibbonQuickAccessToolBar),
                         typeof(RibbonGallery), typeof(RibbonGalleryCategory), typeof(RibbonGalleryItem),
                         typeof(RibbonContextualTabGroup),
                     })
            {
                Assert.True(Application.Current!.TryFindResource(type) is null,
                    $"{type.Name} resolves a style row, which the probe measured moving no pixels");
            }
        });
    }

    [Fact]
    public void The_separator_stroke_is_the_palettes_own_divider_row()
    {
        _fixture.Run(() =>
        {
            var separator = new RibbonSeparator();
            PixelHarness.Build(separator, 200, 8);

            Assert.Same(Resource("DividerStrokeColorDefaultBrush"), separator.StrokeBrush);
            Assert.Equal(1d, separator.StrokeThickness, 1);
        });
    }

    [Theory]
    [InlineData("DefaultRibbonButtonStyle", typeof(RibbonButton))]
    [InlineData("DefaultRibbonToggleButtonStyle", typeof(RibbonToggleButton))]
    [InlineData("DefaultRibbonCheckBoxStyle", typeof(RibbonCheckBox))]
    [InlineData("DefaultRibbonTextBoxStyle", typeof(RibbonTextBox))]
    [InlineData("DefaultRibbonMenuButtonStyle", typeof(RibbonMenuButton))]
    [InlineData("DefaultRibbonSplitButtonStyle", typeof(RibbonSplitButton))]
    [InlineData("DefaultRibbonApplicationMenuStyle", typeof(RibbonApplicationMenu))]
    [InlineData("DefaultRibbonComboBoxStyle", typeof(RibbonComboBox))]
    [InlineData("DefaultRibbonMenuItemStyle", typeof(RibbonMenuItem))]
    [InlineData("DefaultRibbonSplitMenuItemStyle", typeof(RibbonSplitMenuItem))]
    [InlineData("DefaultRibbonApplicationMenuItemStyle", typeof(RibbonApplicationMenuItem))]
    [InlineData("DefaultRibbonApplicationSplitMenuItemStyle", typeof(RibbonApplicationSplitMenuItem))]
    [InlineData("DefaultRibbonSeparatorStyle", typeof(RibbonSeparator))]
    public void Every_published_keyed_row_resolves_to_its_own_type(string key, Type target)
    {
        _fixture.Run(() =>
        {
            var style = Assert.IsType<Style>(Resource(key));
            Assert.Equal(target, style.TargetType);
        });
    }

    /// <summary>
    /// Probe A2, with the trap the first reading fell into removed: a <c>new</c> CLR property hides a base dependency
    /// property of the same name, so the field is sought on the type that declares the property, not up the chain.
    /// </summary>
    [Theory]
    [InlineData(typeof(RibbonButton), "SmallImageSource")]
    [InlineData(typeof(RibbonButton), "LargeImageSource")]
    [InlineData(typeof(RibbonButton), "KeyTip")]
    [InlineData(typeof(RibbonToggleButton), "Label")]
    [InlineData(typeof(RibbonTextBox), "Label")]
    [InlineData(typeof(RibbonCheckBox), "Label")]
    [InlineData(typeof(RibbonQuickAccessToolBar), "IsOverflowOpen")]
    [InlineData(typeof(RibbonGallery), "MinColumnCount")]
    [InlineData(typeof(RibbonGallery), "CanUserFilter")]
    [InlineData(typeof(RibbonContextualTabGroup), "Background")]
    [InlineData(typeof(RibbonGalleryItem), "KeyTip")]
    public void A_plain_clr_member_is_not_a_dependency_property(Type type, string member)
    {
        var property = type.GetProperty(member, BindingFlags.Public | BindingFlags.Instance | BindingFlags.FlattenHierarchy);
        Assert.NotNull(property);
        var field = property!.DeclaringType!.GetField(member + "Property", BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly);

        Assert.True(field is null, $"{type.Name}.{member} is dependency-property backed, so a Setter could reach it");
    }

    /// <summary>
    /// The upstream quirk behind the previous leg's <c>Background</c> case: this type declares
    /// <c>new IsVisibleProperty</c> registered under the name "IsGroupVisible", and its CLR <c>new IsVisible</c>
    /// forwards there. The shadowed member is not visibility, so a setter named IsVisible would not mean what it says.
    /// </summary>
    [Fact]
    public void The_contextual_tab_group_shadows_visibility_with_a_non_visibility_member()
    {
        _fixture.Run(() =>
        {
            var group = new RibbonContextualTabGroup { IsVisible = false };

            Assert.False(group.IsGroupVisible);
            Assert.NotNull(DependencyProperty.FromName(typeof(RibbonContextualTabGroup), "IsGroupVisible"));
        });
    }

    [Fact]
    public void The_runtime_exports_no_ribbon_window_and_no_key_tip_service()
    {
        var assembly = typeof(Button).Assembly;
        foreach (var name in new[] { "RibbonWindow", "RibbonControlGroup", "RibbonTwoLineText", "RibbonControlService", "KeyTipService", "RibbonKeyTipService" })
            Assert.False(assembly.GetTypes().Any(candidate => candidate.Name == name), $"{name} exists, so the audit's absence claim is stale");

        Assert.DoesNotContain(assembly.GetTypes(), candidate => candidate.Name.Contains("KeyTip", StringComparison.Ordinal));
    }

    /// <summary>
    /// The DP exists and nothing reads it for layout: probe B found only the two accessors. Publishing a style that
    /// claims adaptive group reduction would be claiming a behaviour the runtime does not have.
    /// </summary>
    [Fact]
    public void Group_size_reduction_order_is_a_property_without_reduction_logic()
    {
        var type = typeof(RibbonTab);
        Assert.NotNull(type.GetField("GroupSizeReductionOrderProperty", BindingFlags.Public | BindingFlags.Static));

        var readers = type.GetMethods(BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance)
            .Where(method => method.Name.Contains("Reduc", StringComparison.OrdinalIgnoreCase))
            .Select(method => method.Name)
            .Distinct()
            .ToArray();

        Assert.Equal(new[] { "get_GroupSizeReductionOrder", "set_GroupSizeReductionOrder" }, readers.OrderBy(static name => name, StringComparer.Ordinal));
    }

    /// <summary>Selection stays the native Selector's: the layer publishes no second tab pipeline.</summary>
    [Fact]
    public void Tab_selection_synchronization_stays_native()
    {
        _fixture.Run(() =>
        {
            var ribbon = new Ribbon();
            var first = new RibbonTab { Header = "First" };
            var second = new RibbonTab { Header = "Second" };
            ribbon.Items.Add(first);
            ribbon.Items.Add(second);
            PixelHarness.Build(ribbon, 400, 120);

            ribbon.SelectedIndex = 1;
            Assert.False(first.IsSelected);
            Assert.True(second.IsSelected);
            Assert.Same(ribbon, second.Ribbon);

            first.IsSelected = true;
            Assert.Same(first, ribbon.SelectedItem);
            Assert.False(second.IsSelected);
        });
    }

    [Fact]
    public void The_manifest_loads_the_ribbon_dictionary_after_the_rows_it_inherits()
    {
        var lines = File.ReadAllLines(Path.Combine(RepositoryRoot(), "src", "FluentJalium", "Themes", "Manifest.txt"))
            .Where(static line => !line.StartsWith('#') && line.Trim().Length > 0)
            .Select(static line => line.Trim())
            .ToArray();

        var ribbon = Array.IndexOf(lines, "Styles/Ribbon.jalxaml");
        Assert.True(ribbon >= 0, "the Ribbon dictionary is not in the manifest");
        foreach (var dependency in new[] { "Styles/Common.jalxaml", "Styles/Selection.jalxaml", "Styles/TextInput.jalxaml", "Styles/Menus.jalxaml" })
            Assert.True(Array.IndexOf(lines, dependency) < ribbon, $"{dependency} must load before Styles/Ribbon.jalxaml");
    }

    /// <summary>
    /// The reading that corrected this audit's own attribution. A host template on RibbonTab lays the header text
    /// out correctly - right string, right size, dark foreground, visible - and the capture still holds zero dark
    /// pixels, identically for a ContentPresenter, a direct TextBlock and the attached-property form. That is #50
    /// (glyph ink reaches neither capture path in this base), not a template that lost the text. Pinning both halves
    /// keeps the next batch from reading the zero as a Ribbon defect, and from reading the layout as pixel proof.
    /// </summary>
    [Fact]
    public void A_host_template_lays_out_header_text_that_no_capture_path_can_ink()
    {
        _fixture.Run(() =>
        {
            var template = (ControlTemplate)XamlReader.Parse("""
                <ControlTemplate xmlns="http://schemas.jalium.ui/2024" TargetType="RibbonTab">
                  <Border Background="{TemplateBinding Background}" Padding="4">
                    <StackPanel>
                      <ContentPresenter ContentSource="Header" />
                      <ItemsPresenter />
                    </StackPanel>
                  </Border>
                </ControlTemplate>
                """)!;
            var tab = new RibbonTab
            {
                Header = "Home",
                Template = template,
                Foreground = new SolidColorBrush(Color.FromRgb(0xE4, 0x00, 0x00)),
                Background = new SolidColorBrush(Color.FromRgb(0xF3, 0xF3, 0xF3)),
            };
            tab.Items.Add(new RibbonGroup { Header = "Clipboard" });
            var sample = PixelHarness.Render(tab, 400, 120);

            var text = Descendants<TextBlock>(tab).FirstOrDefault();
            Assert.NotNull(text);
            Assert.Equal("Home", text!.Text);
            Assert.True(text.ActualWidth > 0 && text.ActualHeight > 0, "the header text was not laid out");
            Assert.Equal(Color.FromRgb(0xE4, 0x00, 0x00), ((SolidColorBrush)text.Foreground!).Color);

            // The surface is reachable and the glyph is not: same element, same capture.
            Assert.True(sample.Count(Color.FromRgb(0xF3, 0xF3, 0xF3)) > 10_000, $"the template surface did not paint: {sample.Top(4)}");
            Assert.Equal(0, sample.Histogram.Where(entry => entry.Key < 0x800000).Sum(entry => entry.Value));
        });
    }

    private static IEnumerable<T> Descendants<T>(DependencyObject root, int depth = 8) where T : DependencyObject
    {
        if (depth <= 0) yield break;
        if (root is T match) yield return match;
        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var index = 0; index < count; index++)
        {
            var child = VisualTreeHelper.GetChild(root, index);
            if (child is null) continue;
            foreach (var found in Descendants<T>(child, depth - 1)) yield return found;
        }
    }

    private static Control Create(string kind) => kind switch
    {
        "button" => new RibbonButton { Label = "B", Content = "B" },
        "toggle" => new RibbonToggleButton { Label = "T", Content = "T" },
        "check" => new RibbonCheckBox { Content = "C" },
        "text" => new RibbonTextBox { Text = "x" },
        "menu" => new RibbonMenuButton { Label = "M" },
        _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    };

    private static object? Resource(string key) => Application.Current?.TryFindResource(key);

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "FluentJalium.slnx")))
            directory = directory.Parent;
        return directory?.FullName ?? throw new InvalidOperationException("Cannot locate the repository root.");
    }
}