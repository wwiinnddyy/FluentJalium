using FluentJalium.Controls;
using FluentJalium.Motion;
using FluentJalium.Tests.Pixel;
using FluentJalium.Themes;
using Jalium.UI;
using Jalium.UI.Automation.Peers;
using Jalium.UI.Automation.Provider;
using Jalium.UI.Controls;
using Jalium.UI.Input;
using Jalium.UI.Markup;
using Jalium.UI.Media;

namespace FluentJalium.Tests;

/// <summary>
/// The pane's layout contract. Compact mode is what exposes it: the pane is 48 DIP, an item spends 8 of
/// that on its own margin and 40 on the icon column, so any width the menu host keeps for itself makes
/// the selection pill narrower than the icon that is supposed to sit inside it. Measured on screen first
/// (docs/astra/adaptation/12), pinned here so the reading cannot rot.
/// </summary>
[Collection(AstraThemeRuntimeCollection.Name)]
public sealed class AstraNavigationTests
{
    private readonly AstraThemeRuntimeFixture _fixture;

    public AstraNavigationTests(AstraThemeRuntimeFixture fixture)
    {
        _fixture = fixture;
        _fixture.Run(() =>
        {
            FluentThemeManager.ApplyTheme(FluentThemeVariant.Light);
            FluentThemeManager.ApplyAccent(null);
        });
    }

    /// <summary>
    /// <c>Auto</c> takes 12 DIP out of the viewport for the bar even while the bar is not shown; that is
    /// what made a 48-DIP compact pane hand its items 36. <c>Hidden</c> reserves nothing, which is why the
    /// pane menu host uses it.
    /// </summary>
    [Theory]
    [InlineData(ScrollBarVisibility.Auto, 36d)]
    [InlineData(ScrollBarVisibility.Hidden, 48d)]
    [InlineData(ScrollBarVisibility.Disabled, 48d)]
    public void The_bar_mode_decides_whether_the_pane_loses_layout_width(ScrollBarVisibility mode, double expected)
    {
        _fixture.Run(() =>
        {
            var panel = new StackPanel();
            for (var index = 0; index < 5; index++)
                panel.Children.Add(new Border { Height = 40 });
            var scroll = new ScrollViewer
            {
                Width = 48,
                Height = 120,
                VerticalScrollBarVisibility = mode,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Content = panel,
            };
            PixelHarness.Build(scroll, 48, 120);
            Assert.Equal(expected, panel.ActualWidth);
        });
    }

    /// <summary>Hiding the bar must not cost the ability to scroll - only the thumb.</summary>
    [Fact]
    public void A_hidden_bar_still_lets_the_pane_scroll()
    {
        _fixture.Run(() =>
        {
            var panel = new StackPanel();
            for (var index = 0; index < 20; index++)
                panel.Children.Add(new Border { Height = 40 });
            var scroll = new ScrollViewer
            {
                Width = 48,
                Height = 120,
                VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
                Content = panel,
            };
            PixelHarness.Build(scroll, 48, 120);
            scroll.ScrollToVerticalOffset(40);
            Assert.Equal(40d, scroll.VerticalOffset);
        });
    }

    [Fact]
    public void A_compact_pane_gives_an_item_its_full_40_dip_icon_column()
    {
        _fixture.Run(() =>
        {
            var view = new FluentNavigationView { Width = 400, Height = 420, IsPaneOpen = false };
            var first = new FluentNavigationItem { Content = "Overview" };
            view.MenuItems.Add(first);
            view.MenuItems.Add(new FluentNavigationItem { Content = "Buttons" });
            PixelHarness.Build(view, 400, 420);
            PixelHarness.Settle();

            var pane = (Border)PixelHarness.Named(view, "PART_PaneRoot")!;
            var menu = PixelHarness.Named(view, "PART_MenuItems")!;
            // The invariant that broke: the menu host gets the whole pane, and the item is that minus its
            // own 4+4 margin. With the bar in Auto the pane lost 12 to a gutter and the pill came out
            // narrower than the icon column it is supposed to sit behind.
            Assert.Equal(pane.ActualWidth, menu.ActualWidth, 0.01);
            Assert.Equal(pane.ActualWidth - 8, first.ActualWidth, 0.01);
            // 48 is the CompactPaneLength the view sets once the width transition has landed.
            Assert.Equal(48d, pane.Width, 0.01);
        });
    }

    /// <summary>A parent can measure with a temporary narrow constraint without arranging it; pane state follows the actual width.</summary>
    [Fact]
    public void Only_an_arranged_width_change_crosses_the_compact_threshold()
    {
        _fixture.Run(() =>
        {
            var view = new FluentNavigationView();
            PixelHarness.Build(view, 1100, 820);
            Assert.True(view.IsPaneOpen);

            view.Width = double.NaN;
            view.Measure(new Size(788, 820));
            Assert.True(view.IsPaneOpen);

            PixelHarness.Build(view, 400, 420);
            Assert.False(view.IsPaneOpen);
        });
    }

    /// <summary>Changing the threshold at a fixed arranged width still crosses that threshold.</summary>
    [Fact]
    public void Changing_the_compact_threshold_uses_the_arranged_width()
    {
        _fixture.Run(() =>
        {
            var view = new FluentNavigationView();
            PixelHarness.Build(view, 400, 420);
            Assert.False(view.IsPaneOpen);

            view.CompactModeThresholdWidth = 300;
            PixelHarness.Settle();
            Assert.True(view.IsPaneOpen);

            view.CompactModeThresholdWidth = 500;
            PixelHarness.Settle();
            Assert.False(view.IsPaneOpen);
        });
    }

    /// <summary>
    /// A pane label is one line, full stop. Upstream gets that from a TextBlock default it never has to name
    /// (and restates on the header style, NavigationView_themeresources.xaml:891 / :1062 / :1085); here the
    /// attribute on a ContentPresenter is accepted by the reader and goes nowhere, so the only place the
    /// promise can live is the text element the presenter builds. A long label is what makes the difference
    /// observable: a wrapped line would grow the row past the 36 DIP the pill is sized against.
    /// </summary>
    [Fact]
    public void A_long_pane_label_stays_on_one_line()
    {
        _fixture.Run(() =>
        {
            var view = new FluentNavigationView { Width = 400, Height = 420, IsPaneOpen = true };
            var item = new FluentNavigationItem { Content = "Teaching tip, dialogs and everything else in this pane" };
            view.MenuItems.Add(item);
            PixelHarness.Build(view, 400, 420);
            PixelHarness.Settle();

            var label = PixelHarness.Named(view, "PART_Label")!;
            var text = PixelHarness.Descendant<TextBlock>(label)!;
            Assert.Multiple(
                () => Assert.Equal(TextWrapping.NoWrap, text.TextWrapping),
                () => Assert.Equal(36d, item.ActualHeight, 0.01),
                () => Assert.True(text.ActualHeight < 30d, $"the label took {text.ActualHeight:0.#} DIP, more than one line"));
        });
    }

    // ---------- the token layer: docs/astra/audits/navigation.md §1-§3 ----------

    /// <summary>
    /// Before this batch the pane drew the right colours by reading the palette directly, so there was no
    /// NavigationViewItem* name an application could override. These are upstream's names, and every one of
    /// them has a reader in Styles/Navigation.jalxaml - which is also what the consumption gate in
    /// Resources/AstraResourceKeyTests.cs holds the dictionary to.
    /// </summary>
    [Theory]
    [InlineData("NavigationViewItemBackground")]
    [InlineData("NavigationViewItemBackgroundPointerOver")]
    [InlineData("NavigationViewItemBackgroundPressed")]
    [InlineData("NavigationViewItemBackgroundDisabled")]
    [InlineData("NavigationViewItemBackgroundSelected")]
    [InlineData("NavigationViewItemBackgroundSelectedPointerOver")]
    [InlineData("NavigationViewItemBackgroundSelectedPressed")]
    [InlineData("NavigationViewItemBackgroundSelectedDisabled")]
    [InlineData("NavigationViewItemForeground")]
    [InlineData("NavigationViewItemForegroundPointerOver")]
    [InlineData("NavigationViewItemForegroundPressed")]
    [InlineData("NavigationViewItemForegroundDisabled")]
    [InlineData("NavigationViewItemForegroundSelected")]
    [InlineData("NavigationViewItemForegroundSelectedPointerOver")]
    [InlineData("NavigationViewItemForegroundSelectedPressed")]
    [InlineData("NavigationViewItemForegroundSelectedDisabled")]
    [InlineData("NavigationViewContentBackground")]
    [InlineData("NavigationViewContentGridBorderBrush")]
    [InlineData("NavigationViewSelectionIndicatorForeground")]
    [InlineData("NavigationViewItemButtonMargin")]
    public void Every_navigation_row_the_pane_reads_is_published(string key)
    {
        _fixture.Run(() => Assert.NotNull(Application.Current!.TryFindResource(key)));
    }

    /// <summary>
    /// An alias, not a copy: the row must resolve to the very brush instance the palette retints, or a theme
    /// switch or an <c>ApplyAccent</c> would move the token and leave the navigation row behind. This is the
    /// same identity the FrameworkRetints layer is held to for the same reason.
    /// </summary>
    [Fact]
    public void The_navigation_rows_alias_one_brush_rather_than_copying_it()
    {
        _fixture.Run(() => Assert.Multiple(
            () => Assert.Same(Brush("SubtleFillColorTransparentBrush"), Brush("NavigationViewItemBackground")),
            () => Assert.Same(Brush("SubtleFillColorSecondaryBrush"), Brush("NavigationViewItemBackgroundSelected")),
            () => Assert.Same(Brush("SubtleFillColorTertiaryBrush"), Brush("NavigationViewItemBackgroundPressed")),
            () => Assert.Same(Brush("TextFillColorSecondaryBrush"), Brush("NavigationViewItemForegroundPressed")),
            () => Assert.Same(Brush("TextFillColorDisabledBrush"), Brush("NavigationViewItemForegroundDisabled")),
            () => Assert.Same(Brush("AccentFillColorDefaultBrush"), Brush("NavigationViewSelectionIndicatorForeground")),
            () => Assert.Same(Brush("CardStrokeColorDefaultBrush"), Brush("NavigationViewContentGridBorderBrush")),
            () => Assert.Same(Brush("LayerFillColorDefaultBrush"), Brush("NavigationViewContentBackground"))));
    }

    /// <summary>
    /// The row this batch exists to settle. <c>NavigationViewItemCornerRadius</c> was in the public key list with
    /// a value of 4, and microsoft-ui-xaml carries no such row: the left-pane presenter sets
    /// CornerRadius to OverlayCornerRadius (NavigationView_themeresources.xaml:447), which is 8. So the name was
    /// ControlCornerRadius's value wearing a navigation name, and the pill it rounds was 4 DIP round where WinUI
    /// draws 8. Both halves are asserted: the row the pane now reads, and the fake name staying unpublished.
    /// </summary>
    [Fact]
    public void The_pane_item_is_rounded_at_the_radius_upstream_uses()
    {
        _fixture.Run(() =>
        {
            _ = Pane(out var item);
            var root = (Border)PixelHarness.Named(item, "Root")!;
            Assert.Multiple(
                () => Assert.Equal(CornerRadius("OverlayCornerRadius"), item.CornerRadius),
                () => Assert.Equal(CornerRadius("OverlayCornerRadius"), root.CornerRadius),
                () => Assert.True(item.CornerRadius != CornerRadius("ControlCornerRadius"),
                    "the pane item is back on the 4 DIP control radius"),
                () => Assert.Null(Application.Current!.TryFindResource("NavigationViewItemCornerRadius")));
        });
    }

    /// <summary>
    /// The one metric row this layer can carry at all (upstream's other metric rows are x:Double, which the
    /// reader cannot parse) - asserted where it lands, not just where it is declared: 4,2 is what leaves the
    /// item 8 DIP narrower than the pane, which the compact-mode test above depends on.
    /// </summary>
    [Fact]
    public void The_item_margin_row_reaches_the_item()
    {
        _fixture.Run(() =>
        {
            _ = Pane(out var item);
            Assert.Multiple(
                () => Assert.Equal(new Thickness(4, 2), (Thickness)Resource("NavigationViewItemButtonMargin")),
                () => Assert.Equal((Thickness)Resource("NavigationViewItemButtonMargin"), item.Margin));
        });
    }

    /// <summary>
    /// The selected pill is a translucent subtle brush over the pane, so the claim needs a composited route. It used
    /// to take that route through <c>Host()</c>, and that is what made it wobble: the first capture through the shown
    /// window is not comparable with a later one (the same pair read 30 054 and 16 624 changed pixels across two runs
    /// of this file, because the window's own backdrop settles in between). Wrapping the view in an opaque page and
    /// rendering it costs the window nothing here - the pill lands on the page as <c>Over(page, subtle)</c> - and both
    /// captures become independent, so the claim can stop being a delta and name the colour instead.
    /// </summary>
    [Fact]
    public void Selecting_a_pane_item_moves_pixels_without_a_brand_green()
    {
        _fixture.Run(() =>
        {
            FluentThemeManager.ApplyTheme(FluentThemeVariant.Light);
            var plate = PixelHarness.LightPage;
            var subtle = Assert.IsType<SolidColorBrush>(Brush("SubtleFillColorSecondaryBrush")!).Color;
            var pill = PixelHarness.Over(plate, subtle);

            var selected = PaneOnPage(select: true, plate);
            var resting = PaneOnPage(select: false, plate);

            Assert.True(selected.Stable && resting.Stable,
                $"a pane never settled: selected {selected.Rounds} rounds / resting {resting.Rounds} rounds");
            Assert.True(selected.Count(pill) > 6_000,
                $"the selected pill painted {selected.Count(pill)} pixels of {pill} over {plate}; top={selected.Top(4)}");
            Assert.Equal(0, resting.Count(pill));
            Assert.Equal(0, selected.Count(BrandEmerald));
        });
    }

    /// <summary>A fresh two-item pane, optionally with the first item selected, captured on an opaque page.</summary>
    private static PixelHarness.Sample PaneOnPage(bool select, Color plate)
    {
        var view = new FluentNavigationView { Width = 400, Height = 420, IsPaneOpen = true };
        var item = new FluentNavigationItem { Content = "Overview" };
        view.MenuItems.Add(item);
        view.MenuItems.Add(new FluentNavigationItem { Content = "Buttons" });
        if (select)
        {
            view.SelectedItem = item;
        }

        var host = PixelHarness.Backdrop(view, plate);
        PixelHarness.Build(host, 400, 420);
        PixelHarness.Settle(60);
        return PixelHarness.Render(host, 400, 420);
    }

    /// <summary>
    /// The pill's geometry is three x:Double rows upstream (:220-222), so the values ride as literals in the
    /// template - and a literal that a second copy of the same number depends on has to be pinned to it, because
    /// the animator's <c>RestingHeight</c> is what centres the bar against a 36 DIP row. Height 16 is also what
    /// upstream draws, so the three literals are one fact rather than three guesses.
    /// </summary>
    [Fact]
    public void The_indicator_measures_what_the_animator_centres_on()
    {
        _fixture.Run(() =>
        {
            var view = Pane(out var item);
            view.SelectedItem = item;
            PixelHarness.Settle(60);
            var indicator = (Border)PixelHarness.Named(view, "PART_SelectionIndicator")!;
            var accent = ((SolidColorBrush)Brush("NavigationViewSelectionIndicatorForeground")).Color;
            Assert.Multiple(
                () => Assert.Equal(3d, indicator.Width, 0.01),
                () => Assert.Equal(16d, indicator.Height, 0.01),
                () => Assert.Equal(NavigationIndicatorAnimator.RestingHeight, indicator.Height, 0.01),
                () => Assert.Equal(new CornerRadius(2), indicator.CornerRadius),
                () => Assert.Same(Brush("AccentFillColorDefaultBrush"), indicator.Background),
                () => Assert.Equal(PixelHarness.PixelKey(accent), PixelHarness.PixelAt(indicator, 1, 8)));
        });
    }

    /// <summary>
    /// What the alias buys: the row itself never changes between themes, its target does. Read through one
    /// instance, so a copied brush would show the same colour twice and pass silently.
    /// </summary>
    [Fact]
    public void A_navigation_row_follows_the_theme_because_it_aliases_a_theme_token()
    {
        _fixture.Run(() =>
        {
            FluentThemeManager.ApplyTheme(FluentThemeVariant.Light);
            var light = ((SolidColorBrush)Brush("NavigationViewItemForegroundPressed")).Color;
            FluentThemeManager.ApplyTheme(FluentThemeVariant.Dark);
            var dark = ((SolidColorBrush)Brush("NavigationViewItemForegroundPressed")).Color;
            FluentThemeManager.ApplyTheme(FluentThemeVariant.Light);
            Assert.True(light != dark, $"NavigationViewItemForegroundPressed held {light} across the theme switch");
        });
    }

    [Theory]
    [InlineData("NavigationViewButtonBackgroundPointerOver", "SubtleFillColorSecondaryBrush")]
    [InlineData("NavigationViewButtonBackgroundPressed", "SubtleFillColorTertiaryBrush")]
    [InlineData("NavigationViewButtonForegroundPointerOver", "TextFillColorPrimaryBrush")]
    [InlineData("NavigationViewButtonForegroundPressed", "TextFillColorSecondaryBrush")]
    [InlineData("NavigationViewButtonForegroundDisabled", "TextFillColorDisabledBrush")]
    [InlineData("NavigationViewBackButtonBackground", "SubtleFillColorTransparentBrush")]
    public void The_public_back_button_rows_alias_their_upstream_tokens(string key, string target)
    {
        _fixture.Run(() => Assert.Same(Brush(target), Resource(key)));
    }

    [Fact]
    public void The_named_back_button_styles_keep_the_upstream_geometry_and_disabled_ink()
    {
        _fixture.Run(() =>
        {
            var normal = Assert.IsType<Style>(Resource("NavigationBackButtonNormalStyle"));
            var small = Assert.IsType<Style>(Resource("NavigationBackButtonSmallStyle"));
            Assert.Equal(typeof(Button), normal.TargetType);
            Assert.Equal(typeof(Button), small.TargetType);
            Assert.Same(normal, small.BasedOn);
            object Value(string property) => normal.Setters.Cast<object>().OfType<Setter>()
                .Single(setter => setter.Property?.Name == property).Value!;
            Assert.Equal(40d, Convert.ToDouble(Value("Width")), 0.01);
            Assert.Equal(36d, Convert.ToDouble(Value("Height")), 0.01);

            var button = new Button { Style = normal };
            PixelHarness.Build(button, 40, 36);
            PixelHarness.Settle(4);
            Assert.Equal(40d, button.Width, 0.01);
            Assert.Equal(36d, button.Height, 0.01);
            // This runtime's Button answers MinWidth 60, which beat the Width setter and arranged the button at
            // 60 DIP inside the pane. The style has to zero it; the arranged 40 is measured where the button is
            // actually composed, in Showing_the_back_button_composes_the_published_normal_style.
            Assert.Equal(0d, button.MinWidth, 0.01);
            Assert.Equal(new Thickness(4, 2, 4, 2), button.Margin);
            Assert.Equal("\uE72B", button.Content);
            Assert.Same(Brush("NavigationViewBackButtonBackground"), button.Background);
            Assert.Same(Brush("NavigationViewItemForeground"), button.Foreground);

            var root = Assert.IsType<Border>(PixelHarness.Named(button, "RootGrid"));
            var glyph = Assert.IsType<FontIcon>(PixelHarness.Named(button, "BackGlyph"));
            Assert.Equal("\uE72B", glyph.Glyph);
            Assert.Equal(16d, glyph.ActualWidth, 0.01);
            Assert.Equal(16d, glyph.ActualHeight, 0.01);
            Assert.Same(button.Foreground, glyph.Foreground);

            button.IsEnabled = false;
            PixelHarness.Settle(4);
            Assert.Same(Brush("NavigationViewButtonForegroundDisabled"), glyph.Foreground);
            Assert.Same(Brush("NavigationViewBackButtonBackground"), root.Background);
        });
    }

    /// <summary>
    /// Upstream rows this library deliberately does not publish, each for a reason that is about a surface the
    /// control does not build rather than about a number it cannot read. audits/navigation.md §2 carries the
    /// per-name table; the gate's job is to keep an omission from quietly becoming an invented default.
    /// </summary>
    [Theory]
    // Our item exposes IsSelected, never IsChecked: upstream's four checked pairs belong to a state this type lacks.
    [InlineData("NavigationViewItemBackgroundChecked")]
    [InlineData("NavigationViewItemBackgroundCheckedPointerOver")]
    [InlineData("NavigationViewItemBackgroundCheckedPressed")]
    [InlineData("NavigationViewItemBackgroundCheckedDisabled")]
    [InlineData("NavigationViewItemForegroundChecked")]
    [InlineData("NavigationViewItemForegroundCheckedPointerOver")]
    [InlineData("NavigationViewItemForegroundCheckedPressed")]
    [InlineData("NavigationViewItemForegroundCheckedDisabled")]
    // Upstream's left-pane root is a Grid that draws no border; the eight rows go to a border nobody renders.
    [InlineData("NavigationViewItemBorderBrush")]
    [InlineData("NavigationViewItemBorderBrushPointerOver")]
    [InlineData("NavigationViewItemBorderBrushPressed")]
    [InlineData("NavigationViewItemBorderBrushDisabled")]
    [InlineData("NavigationViewItemBorderBrushSelected")]
    [InlineData("NavigationViewItemBorderBrushSelectedPointerOver")]
    [InlineData("NavigationViewItemBorderBrushSelectedPressed")]
    [InlineData("NavigationViewItemBorderBrushSelectedDisabled")]
    // The top pane, which this control does not build at all - all thirteen rows.
    [InlineData("TopNavigationViewItemForeground")]
    [InlineData("TopNavigationViewItemForegroundPointerOver")]
    [InlineData("TopNavigationViewItemForegroundPressed")]
    [InlineData("TopNavigationViewItemForegroundDisabled")]
    [InlineData("TopNavigationViewItemForegroundSelected")]
    [InlineData("TopNavigationViewItemForegroundSelectedPointerOver")]
    [InlineData("TopNavigationViewItemForegroundSelectedPressed")]
    [InlineData("TopNavigationViewItemBackgroundPointerOver")]
    [InlineData("TopNavigationViewItemBackgroundPressed")]
    [InlineData("TopNavigationViewItemBackgroundSelected")]
    [InlineData("TopNavigationViewItemBackgroundSelectedPointerOver")]
    [InlineData("TopNavigationViewItemBackgroundSelectedPressed")]
    [InlineData("TopNavigationViewItemSeparatorForeground")]
    // The back-button template never reads its disabled background; publishing it would be a dead key.
    [InlineData("NavigationViewButtonBackgroundDisabled")]
    // Upstream gives the icon box a background of its own; ours is a bare presenter with nothing to fill.
    [InlineData("NavigationViewItemIconBackground")]
    // Surfaces this template does not have: a material pane backdrop. The header and separator rows left this
    // list when the pane learned to host them - they are published and consumed now.
    [InlineData("NavigationViewDefaultPaneBackground")]
    [InlineData("NavigationViewExpandedPaneBackground")]
    [InlineData("NavigationViewTopPaneBackground")]
    // x:Double rows, which this reader cannot parse at all; their values ride as literals.
    [InlineData("NavigationViewSelectionIndicatorWidth")]
    [InlineData("NavigationViewSelectionIndicatorHeight")]
    [InlineData("NavigationViewSelectionIndicatorRadius")]
    [InlineData("NavigationViewItemOnLeftMinHeight")]
    [InlineData("NavigationViewIconBoxWidth")]
    public void A_row_this_control_does_not_build_is_not_published(string key)
    {
        _fixture.Run(() => Assert.Null(Application.Current!.TryFindResource(key)));
    }

    [Fact]
    public void A_live_theme_switch_moves_a_pane_icon_onto_the_ink_its_item_moved_to()
    {
        // The reported defect: flipping the running app between Light and Dark re-tinted the pane labels and left the
        // icons painted with the previous theme's ink. A fresh mount per variant cannot see that, because Jalium's
        // IconElement resolves a missing foreground by walking to an ancestor Control at draw time and nothing
        // invalidates it when the answer changes - so this flips the theme on one live tree. What the fix hands over
        // is the item's own ink (Controls/Navigation/FluentNavigationItem.cs), and the reading below is that value,
        // not the glyph: whether the icon prints is the screen measurement in spike/NavIconRecolor.
        _fixture.Run(() =>
        {
            FluentThemeManager.ApplyTheme(FluentThemeVariant.Light);
            var icon = new SymbolIcon { Symbol = Symbol.Home };
            var view = PaneWithIcon(out var item, icon);
            AssertIcon(icon, item, "light");

            FluentThemeManager.ApplyTheme(FluentThemeVariant.Dark);
            PixelHarness.Settle(60);
            AssertIcon(icon, item, "dark");

            FluentThemeManager.ApplyTheme(FluentThemeVariant.Light);
            PixelHarness.Settle(60);
            AssertIcon(icon, item, "back to light");

            Assert.NotNull(view);
        });
    }

    [Fact]
    public void A_pane_icon_that_arrives_with_its_own_ink_keeps_it()
    {
        // Upstream lets an icon override the item, and the hand-off must not fight that: the ink set on the icon
        // itself is a local value, and the fix leaves a local value alone.
        _fixture.Run(() =>
        {
            var ink = new SolidColorBrush(Color.FromRgb(0x33, 0x66, 0x99));
            var icon = new SymbolIcon { Symbol = Symbol.Home, Foreground = ink };
            PaneWithIcon(out var item, icon);
            Assert.Same(ink, icon.Foreground);

            item.IsSelected = true;
            PixelHarness.Settle(30);
            Assert.Same(ink, icon.Foreground);
        });
    }

    [Fact]
    public void The_pane_toggle_glyph_carries_the_button_ink_through_a_live_switch()
    {
        // The second frozen glyph on the same page, found by the census rather than by the report: the hamburger is
        // template content of ours, so it is handed the button's ink in markup (Styles/Navigation.jalxaml) instead
        // of in code. Same reason, same reading - an IconElement with no foreground resolves one at draw time and
        // is never invalidated when the answer changes, so this asserts the value the binding leaves behind and
        // that it moves when the theme does. The pixels are spike/NavIconRecolor/census.sh.
        _fixture.Run(() =>
        {
            FluentThemeManager.ApplyTheme(FluentThemeVariant.Light);
            var view = Pane(out _);
            var toggle = (Button)PixelHarness.Named(view, "PART_PaneToggle")!;
            var glyph = PixelHarness.Descendant<SymbolIcon>(toggle)!;
            AssertGlyph(glyph, toggle, "light");

            FluentThemeManager.ApplyTheme(FluentThemeVariant.Dark);
            PixelHarness.Settle(60);
            AssertGlyph(glyph, toggle, "dark");

            FluentThemeManager.ApplyTheme(FluentThemeVariant.Light);
            PixelHarness.Settle(6);
        });
    }

    /// <summary>The glyph must carry the button's brush by instance: null (no hand-off) or a stale brush both fail.</summary>
    private static void AssertGlyph(IconElement glyph, Control carrier, string when)
    {
        Assert.True(
            ReferenceEquals(carrier.Foreground, glyph.Foreground),
            $"{when}: the pane toggle glyph carries {Hex(glyph.Foreground)} while its button is at {Hex(carrier.Foreground)} - " +
            "the glyph is not handed the button's ink, so it keeps whatever it last drew.");
    }

    /// <summary>Mounts an open pane whose first item carries <paramref name="icon"/>; the item comes back.</summary>
    private static FluentNavigationView PaneWithIcon(out FluentNavigationItem item, IconElement icon)
    {
        var view = new FluentNavigationView { Width = 400, Height = 420, IsPaneOpen = true };
        item = new FluentNavigationItem { Content = "Overview", Icon = icon };
        view.MenuItems.Add(item);
        view.MenuItems.Add(new FluentNavigationItem { Content = "Buttons" });
        PixelHarness.Build(view, 400, 420);
        PixelHarness.Settle(60);
        return view;
    }

    /// <summary>The icon has to carry the item's ink by instance, so a stale or missing hand-off cannot pass.</summary>
    private static void AssertIcon(IconElement icon, FluentNavigationItem item, string when)
    {
        Assert.True(
            ReferenceEquals(item.Foreground, icon.Foreground),
            $"{when}: the pane icon carries {Hex(icon.Foreground)} while its item moved to {Hex(item.Foreground)} - " +
            "the icon is not being handed the item's ink, so it keeps whatever it last drew.");
    }

    private static string Hex(Brush? brush) =>
        brush is SolidColorBrush solid ? PixelHarness.Hex(solid.Color) : brush?.GetType().Name ?? "<null>";

    private static readonly Color BrandEmerald = Color.FromRgb(0x20, 0x72, 0x45);

    /// <summary>An open pane with two items, laid out and settled; the first one is handed back unselected.</summary>
    private static FluentNavigationView Pane(out FluentNavigationItem item)
    {
        var view = new FluentNavigationView { Width = 400, Height = 420, IsPaneOpen = true };
        item = new FluentNavigationItem { Content = "Overview" };
        view.MenuItems.Add(item);
        view.MenuItems.Add(new FluentNavigationItem { Content = "Buttons" });
        PixelHarness.Build(view, 400, 420);
        PixelHarness.Settle(60);
        return view;
    }

    private static object Resource(string key) => Application.Current!.TryFindResource(key)!;

    private static Brush Brush(string key) => (Brush)Resource(key);

    private static CornerRadius CornerRadius(string key) => (CornerRadius)Resource(key);

    // ---------- pane content that is not a destination ----------

    /// <summary>
    /// WinUI's MenuItems is a list of objects, so a group header and a separator keep their place in the same
    /// order as the destinations. The panel must show all four in that order, not filter down to the items.
    /// </summary>
    [Fact]
    public void A_header_and_a_separator_keep_their_place_in_the_pane_order()
    {
        _fixture.Run(() =>
        {
            var view = new FluentNavigationView { Width = 400, Height = 420, IsPaneOpen = true };
            var header = new FluentNavigationHeader { Content = "Section" };
            var first = new FluentNavigationItem { Content = "Overview" };
            var separator = new NavigationViewItemSeparator();
            var second = new FluentNavigationItem { Content = "Buttons" };
            view.MenuItems.Add(header);
            view.MenuItems.Add(first);
            view.MenuItems.Add(separator);
            view.MenuItems.Add(second);
            PixelHarness.Build(view, 400, 420);
            PixelHarness.Settle();

            var menu = (StackPanel)PixelHarness.Named(view, "PART_MenuItems")!;
            Assert.Equal(4, menu.Children.Count);
            Assert.Same(header, menu.Children[0]);
            Assert.Same(first, menu.Children[1]);
            Assert.Same(separator, menu.Children[2]);
            Assert.Same(second, menu.Children[3]);
            Assert.NotNull(PixelHarness.Named(header, "HeaderText"));
            Assert.NotNull(PixelHarness.Named(separator, "SeparatorLine"));
        });
    }

    /// <summary>
    /// The negative half: neither kind is a destination. Selection stays null, and arrow-key traversal steps over
    /// them rather than landing on a row that cannot be selected.
    /// </summary>
    [Fact]
    public void Pane_content_that_is_not_a_destination_is_not_selectable_and_not_a_key_stop()
    {
        _fixture.Run(() =>
        {
            var view = new FluentNavigationView { Width = 400, Height = 420, IsPaneOpen = true };
            var first = new FluentNavigationItem { Content = "Overview" };
            var second = new FluentNavigationItem { Content = "Buttons" };
            view.MenuItems.Add(new FluentNavigationHeader { Content = "Section" });
            view.MenuItems.Add(first);
            view.MenuItems.Add(new NavigationViewItemSeparator());
            view.MenuItems.Add(second);
            PixelHarness.Build(view, 400, 420);
            PixelHarness.Settle();

            Assert.Null(view.SelectedItem);
            Assert.False(first.IsSelected);

            first.Focus();
            try
            {
                var args = RaiseKey(first, Key.Down);
                Assert.True(args.Handled);
                Assert.True(second.IsKeyboardFocusWithin || ReferenceEquals(Keyboard.FocusedElement, second),
                    "Down from the first item must skip the separator and land on the next destination");
                Assert.Null(view.SelectedItem);
            }
            finally
            {
                ClearFocusCues();
            }
        });
    }

    /// <summary>
    /// Upstream collapses the header text in the compact pane through a PaneStates visual state. This runtime has
    /// no visual-state manager, so the control collapses the whole header; the separator stays because it still
    /// divides the icon column.
    /// </summary>
    [Fact]
    public void The_compact_pane_collapses_the_header_and_keeps_the_separator()
    {
        _fixture.Run(() =>
        {
            var view = new FluentNavigationView { Width = 400, Height = 420, IsPaneOpen = true };
            var header = new FluentNavigationHeader { Content = "Section" };
            var separator = new NavigationViewItemSeparator();
            view.MenuItems.Add(header);
            view.MenuItems.Add(new FluentNavigationItem { Content = "Overview" });
            view.MenuItems.Add(separator);
            PixelHarness.Build(view, 400, 420);
            PixelHarness.Settle();
            Assert.Equal(Visibility.Visible, header.Visibility);

            view.IsPaneOpen = false;
            PixelHarness.Settle(60);
            Assert.Equal(Visibility.Collapsed, header.Visibility);
            Assert.Equal(Visibility.Visible, separator.Visibility);

            view.IsPaneOpen = true;
            PixelHarness.Settle(60);
            Assert.Equal(Visibility.Visible, header.Visibility);
        });
    }

    /// <summary>
    /// Upstream marks the header IsEnabled=False and still writes its own Foreground. This runtime answers a
    /// disabled control's foreground from the TextDisabled name, so the reading that matters is that the header
    /// resolves the secondary-text row and not the disabled grey - the template binds Foreground explicitly.
    /// </summary>
    [Fact]
    public void The_header_keeps_the_secondary_text_row_although_it_is_disabled()
    {
        _fixture.Run(() =>
        {
            var header = new FluentNavigationHeader { Content = "Section" };
            PixelHarness.Build(header, 240, 40);

            Assert.False(header.IsEnabled);
            Assert.False(header.IsTabStop);
            Assert.Same(Brush("NavigationViewItemHeaderForeground"), header.Foreground);
            Assert.Same(Brush("TextFillColorSecondaryBrush"), header.Foreground);
            var text = (TextBlock)PixelHarness.Named(header, "HeaderText")!;
            Assert.Equal("Section", text.Text);
            Assert.Same(header.Foreground, text.Foreground);
            Assert.NotEqual(Brush("TextFillColorDisabledBrush"), text.Foreground);
        });
    }

    /// <summary>
    /// The gap that justifies FluentNavigationHeader, pinned so it cannot be quietly removed. The native
    /// NavigationViewItemHeader leaves ContentControl in direct content management: even with a template handed
    /// to it directly it builds zero visual children, which is why its Astra row is property-only. The subclass
    /// that opts into template content management builds that template into a live HeaderText. The separator is
    /// Control-derived and needs no subclass.
    /// </summary>
    [Fact]
    public void The_native_header_stores_a_template_it_never_builds_and_the_separator_does_not()
    {
        _fixture.Run(() =>
        {
            // The same template instance goes to both types. Without it the native reading is vacuous: a null
            // Template builds nothing for any control, so only an explicit template separates "stores it" from
            // "builds it", which is the whole justification for the subclass.
            var template = (ControlTemplate)XamlReader.Parse("""
                <ControlTemplate xmlns="http://schemas.jalium.ui/2024" TargetType="NavigationViewItemHeader">
                  <Grid Name="NavigationViewItemHeaderRootGrid">
                    <TextBlock Name="HeaderText" Text="{TemplateBinding Content}" />
                  </Grid>
                </ControlTemplate>
                """);

            var native = new NavigationViewItemHeader { Content = "Section", Template = template };
            PixelHarness.Build(native, 240, 40);
            Assert.Same(template, native.Template);
            Assert.Equal(0, VisualTreeHelper.GetChildrenCount(native));
            Assert.Null(PixelHarness.Named(native, "HeaderText"));

            var owned = new FluentNavigationHeader { Content = "Section", Template = template };
            PixelHarness.Build(owned, 240, 40);
            Assert.True(VisualTreeHelper.GetChildrenCount(owned) > 0);
            Assert.NotNull(PixelHarness.Named(owned, "HeaderText"));

            // The published native row is property-only, so a bare native header carries no template at all.
            var styled = new NavigationViewItemHeader { Content = "Section" };
            PixelHarness.Build(styled, 240, 40);
            Assert.Null(styled.Template);
            Assert.Same(Brush("NavigationViewItemHeaderForeground"), styled.Foreground);

            var separator = new NavigationViewItemSeparator();
            PixelHarness.Build(separator, 240, 12);
            Assert.NotNull(separator.Template);
            Assert.NotNull(PixelHarness.Named(separator, "SeparatorLine"));
        });
    }

    /// <summary>The separator's line is the divider stroke, one DIP tall, in upstream's 0,3,0,4 margin.</summary>
    [Fact]
    public void The_separator_line_is_a_one_dip_border_in_the_divider_stroke()
    {
        _fixture.Run(() =>
        {
            var separator = new NavigationViewItemSeparator();
            PixelHarness.Build(separator, 240, 12);

            var line = (Border)PixelHarness.Named(separator, "SeparatorLine")!;
            Assert.Equal(1d, line.Height, 0.01);
            Assert.Equal(new Thickness(0, 3, 0, 4), line.Margin);
            Assert.Same(Brush("NavigationViewItemSeparatorForeground"), line.Background);
            Assert.Same(Brush("DividerStrokeColorDefaultBrush"), line.Background);
            // A 1 DIP Rectangle prints nothing in this runtime, which is why the line is a Border at all.
            Assert.Equal(240, line.ActualWidth, 0.01);
        });
    }

    /// <summary>Removing non-destination content leaves the panel and does not disturb a selection.</summary>
    [Fact]
    public void Removing_pane_content_leaves_the_panel_and_the_selection_alone()
    {
        _fixture.Run(() =>
        {
            var view = new FluentNavigationView { Width = 400, Height = 420, IsPaneOpen = true };
            var header = new FluentNavigationHeader { Content = "Section" };
            var item = new FluentNavigationItem { Content = "Overview" };
            var separator = new NavigationViewItemSeparator();
            view.MenuItems.Add(header);
            view.MenuItems.Add(item);
            view.MenuItems.Add(separator);
            PixelHarness.Build(view, 400, 420);
            view.SelectedItem = item;
            PixelHarness.Settle();

            view.MenuItems.Remove(header);
            view.MenuItems.Remove(separator);
            PixelHarness.Settle();

            var menu = (StackPanel)PixelHarness.Named(view, "PART_MenuItems")!;
            Assert.Single(menu.Children);
            Assert.Same(item, menu.Children[0]);
            Assert.Same(item, view.SelectedItem);
            Assert.Null(header.VisualParent);
            Assert.Null(separator.VisualParent);
        });
    }

    /// <summary>The two rows this batch publishes are consumed; the top-mode separator row still is not built.</summary>
    [Fact]
    public void The_header_and_separator_rows_are_published_and_the_top_mode_one_is_not()
    {
        _fixture.Run(() =>
        {
            Assert.IsType<SolidColorBrush>(Resource("NavigationViewItemHeaderForeground"));
            Assert.IsType<SolidColorBrush>(Resource("NavigationViewItemSeparatorForeground"));
            Assert.Null(Application.Current!.TryFindResource("TopNavigationViewItemSeparatorForeground"));
            Assert.IsType<Style>(Application.Current!.TryFindResource(typeof(NavigationViewItemHeader)));
            Assert.IsType<Style>(Application.Current!.TryFindResource(typeof(FluentNavigationHeader)));
            Assert.IsType<Style>(Application.Current!.TryFindResource(typeof(NavigationViewItemSeparator)));
        });
    }

    // ---------- the built-in settings destination ----------

    /// <summary>
    /// WinUI creates the settings item in code and appends it after the footer source, so it trails the footer
    /// without being a member of either public collection. The panel order is the reading that matters: a view
    /// that filtered it out, or put it before the footer items, would still report the right collection counts.
    /// </summary>
    [Fact]
    public void The_settings_destination_trails_the_footer_and_belongs_to_no_collection()
    {
        _fixture.Run(() =>
        {
            var view = new FluentNavigationView { Width = 400, Height = 420, IsPaneOpen = true };
            var menu = new FluentNavigationItem { Content = "Overview" };
            var footer = new FluentNavigationItem { Content = "Help" };
            view.MenuItems.Add(menu);
            view.FooterMenuItems.Add(footer);
            PixelHarness.Build(view, 400, 420);
            PixelHarness.Settle();

            Assert.True(view.IsSettingsVisible);
            var panel = (StackPanel)PixelHarness.Named(view, "PART_FooterMenuItems")!;
            Assert.Equal(2, panel.Children.Count);
            Assert.Same(footer, panel.Children[0]);
            Assert.Same(view.SettingsItem, panel.Children[1]);
            Assert.Single(view.FooterMenuItems);
            Assert.DoesNotContain(view.SettingsItem, view.MenuItems);
            Assert.DoesNotContain(view.SettingsItem, view.FooterMenuItems);
            Assert.Equal("Settings", view.SettingsItem.Content);
            Assert.Same(view, view.SettingsItem.Owner);
        });
    }

    /// <summary>
    /// The click path and the event shape together: invoking the built-in item selects it, and the args carry
    /// IsSettingsSelected beside the item because the item belongs to no collection a host could scan.
    /// </summary>
    [Fact]
    public void Invoking_the_settings_destination_reports_it_beside_the_item()
    {
        _fixture.Run(() =>
        {
            var view = new FluentNavigationView { Width = 400, Height = 420, IsPaneOpen = true };
            var menu = new FluentNavigationItem { Content = "Overview" };
            view.MenuItems.Add(menu);
            var reports = new List<FluentNavigationSelectionChangedEventArgs>();
            view.SelectionChanged += (_, args) => reports.Add(args);
            PixelHarness.Build(view, 400, 420);
            PixelHarness.Settle();

            Invoke(view.SettingsItem);
            Assert.Same(view.SettingsItem, view.SelectedItem);
            Assert.True(view.SettingsItem.IsSelected);
            Assert.Single(reports);
            Assert.True(reports[0].IsSettingsSelected);
            Assert.Same(view.SettingsItem, reports[0].SelectedItem);

            Invoke(menu);
            Assert.Equal(2, reports.Count);
            Assert.False(reports[1].IsSettingsSelected);
            Assert.False(view.SettingsItem.IsSelected);
        });
    }

    /// <summary>Hiding it takes it out of the pane and must not leave an orphaned selection behind.</summary>
    [Fact]
    public void Hiding_the_settings_destination_removes_it_and_clears_its_selection()
    {
        _fixture.Run(() =>
        {
            var view = new FluentNavigationView { Width = 400, Height = 420, IsPaneOpen = true };
            var footer = new FluentNavigationItem { Content = "Help" };
            view.FooterMenuItems.Add(footer);
            PixelHarness.Build(view, 400, 420);
            PixelHarness.Settle();
            view.SelectedItem = view.SettingsItem;
            PixelHarness.Settle();

            view.IsSettingsVisible = false;
            PixelHarness.Settle(60);
            var panel = (StackPanel)PixelHarness.Named(view, "PART_FooterMenuItems")!;
            Assert.Single(panel.Children);
            Assert.Same(footer, panel.Children[0]);
            Assert.Null(view.SelectedItem);
            Assert.False(view.SettingsItem.IsSelected);
            Assert.Null(view.SettingsItem.VisualParent);

            view.IsSettingsVisible = true;
            PixelHarness.Settle(60);
            Assert.Equal(2, panel.Children.Count);
            Assert.Same(view.SettingsItem, panel.Children[1]);
        });
    }

    /// <summary>
    /// It is a destination, so it is the last keyboard stop and it takes the compact state like any other item.
    /// The key raised here is a navigation key, which turns the process-wide focus-cue gate on; the finally
    /// restores it so a later test does not read this test's state.
    /// </summary>
    [Fact]
    public void The_settings_destination_is_the_last_keyboard_stop_and_takes_the_compact_state()
    {
        _fixture.Run(() =>
        {
            var view = new FluentNavigationView { Width = 400, Height = 420, IsPaneOpen = true };
            var menu = new FluentNavigationItem { Content = "Overview" };
            view.MenuItems.Add(menu);
            PixelHarness.Build(view, 400, 420);
            PixelHarness.Settle();

            try
            {
                Assert.True(menu.Focus());
                Assert.True(RaiseKey(menu, Key.End).Handled);
                Assert.True(view.SettingsItem.IsKeyboardFocusWithin
                    || ReferenceEquals(Keyboard.FocusedElement, view.SettingsItem));

                view.IsPaneOpen = false;
                PixelHarness.Settle(60);
                Assert.True(view.SettingsItem.IsCompact);
                view.IsPaneOpen = true;
                PixelHarness.Settle(60);
                Assert.False(view.SettingsItem.IsCompact);
            }
            finally
            {
                ClearFocusCues();
            }
        });
    }

    /// <summary>
    /// The owner check that rejects a foreign item also rejects this one: it is owned by the view but is not
    /// collection content, so a host cannot move it into MenuItems and get a second settings row.
    /// </summary>
    [Fact]
    public void The_settings_item_cannot_be_added_to_a_public_collection()
    {
        _fixture.Run(() =>
        {
            var view = new FluentNavigationView();
            Assert.Throws<InvalidOperationException>(() => view.MenuItems.Add(view.SettingsItem));
            Assert.Throws<InvalidOperationException>(() => view.FooterMenuItems.Add(view.SettingsItem));
            Assert.Empty(view.MenuItems);
            Assert.Empty(view.FooterMenuItems);
        });
    }

    /// <summary>
    /// The glyph is the measured Setting symbol (U+E713, ink 317 in spike/GlyphInkProbe/glyph-ink-symbol.csv),
    /// not a codepoint written from memory.
    /// </summary>
    [Fact]
    public void The_settings_glyph_is_the_measured_setting_symbol()
    {
        _fixture.Run(() =>
        {
            var view = new FluentNavigationView { Width = 400, Height = 420 };
            PixelHarness.Build(view, 400, 420);
            PixelHarness.Settle();

            var icon = Assert.IsType<SymbolIcon>(view.SettingsItem.Icon);
            Assert.Equal(Symbol.Setting, icon.Symbol);
            Assert.Equal(0xE713, (int)Symbol.Setting);
            Assert.Equal("Settings", view.SettingsItem.ToolTip);
        });
    }

    /// <summary>One instance for the life of the view, and the DP that exposes it is read-only.</summary>
    [Fact]
    public void The_settings_item_is_one_instance_and_its_property_is_read_only()
    {
        _fixture.Run(() =>
        {
            var view = new FluentNavigationView { Width = 400, Height = 420 };
            PixelHarness.Build(view, 400, 420);
            var first = view.SettingsItem;
            view.IsSettingsVisible = false;
            view.IsSettingsVisible = true;
            PixelHarness.Settle();

            Assert.Same(first, view.SettingsItem);
            Assert.True(FluentNavigationView.SettingsItemProperty.ReadOnly);
            Assert.False(FluentNavigationView.IsSettingsVisibleProperty.ReadOnly);
        });
    }

    // ---------- the composed back button ----------

    /// <summary>
    /// The back button is collapsed by default, and collapsed rather than hidden is the point: a hidden one
    /// would still reserve its 40 DIP beside the toggle and push the pane's first row out of line.
    /// </summary>
    [Fact]
    public void The_back_button_is_collapsed_by_default_and_reserves_no_width()
    {
        _fixture.Run(() =>
        {
            var view = new FluentNavigationView { Width = 400, Height = 420, IsPaneOpen = true };
            view.MenuItems.Add(new FluentNavigationItem { Content = "Overview" });
            PixelHarness.Build(view, 400, 420);
            PixelHarness.Settle();

            var back = (Button)PixelHarness.Named(view, "PART_BackButton")!;
            Assert.False(view.IsBackButtonVisible);
            Assert.False(view.IsBackEnabled);
            Assert.Equal(Visibility.Collapsed, back.Visibility);
            Assert.Equal(0, back.ActualWidth, 0.01);
            Assert.False(back.IsEnabled);
        });
    }

    /// <summary>
    /// Showing it composes the style §12 published, so those five state aliases finally have a consumer inside
    /// the view rather than only a public named style. The glyph is the measured E72B fallback, not an
    /// AnimatedIcon this runtime does not have.
    /// </summary>
    [Fact]
    public void Showing_the_back_button_composes_the_published_normal_style()
    {
        _fixture.Run(() =>
        {
            var view = new FluentNavigationView { Width = 400, Height = 420, IsPaneOpen = true };
            view.IsBackButtonVisible = true;
            PixelHarness.Build(view, 400, 420);
            PixelHarness.Settle();

            var back = (Button)PixelHarness.Named(view, "PART_BackButton")!;
            Assert.Equal(Visibility.Visible, back.Visibility);
            Assert.Same(FluentThemeManager.GetStyle("NavigationBackButtonNormalStyle"), back.Style);
            Assert.Equal(40, back.ActualWidth, 0.01);
            Assert.Equal(36, back.ActualHeight, 0.01);
            var glyph = (FontIcon)PixelHarness.Named(back, "BackGlyph")!;
            Assert.Equal("\uE72B", glyph.Glyph);
            Assert.Equal("Segoe Fluent Icons", glyph.FontFamily?.Source);
        });
    }

    /// <summary>
    /// IsBackEnabled reaches the composed button, and a disabled back button keeps the transparent fill while
    /// its glyph takes the disabled row - upstream writes no disabled background, so publishing one would be a
    /// dead key.
    /// </summary>
    [Fact]
    public void IsBackEnabled_reaches_the_composed_button_and_disabled_keeps_the_transparent_fill()
    {
        _fixture.Run(() =>
        {
            var view = new FluentNavigationView { Width = 400, Height = 420, IsPaneOpen = true, IsBackButtonVisible = true };
            PixelHarness.Build(view, 400, 420);
            PixelHarness.Settle();

            var back = (Button)PixelHarness.Named(view, "PART_BackButton")!;
            var root = (Border)PixelHarness.Named(back, "RootGrid")!;
            var glyph = (FontIcon)PixelHarness.Named(back, "BackGlyph")!;
            Assert.False(back.IsEnabled);
            Assert.Same(Brush("NavigationViewBackButtonBackground"), root.Background);
            Assert.Same(Brush("NavigationViewButtonForegroundDisabled"), glyph.Foreground);

            view.IsBackEnabled = true;
            PixelHarness.Settle(20);
            Assert.True(back.IsEnabled);
            Assert.Same(Brush("NavigationViewBackButtonBackground"), root.Background);
        });
    }

    /// <summary>
    /// The click raises BackRequested and nothing else: the view does not navigate, and a back click must not
    /// move the selection. Re-hiding and re-showing keeps the same wired instance.
    /// </summary>
    [Fact]
    public void Clicking_the_back_button_raises_BackRequested_without_touching_selection()
    {
        _fixture.Run(() =>
        {
            var view = new FluentNavigationView { Width = 400, Height = 420, IsPaneOpen = true, IsBackButtonVisible = true, IsBackEnabled = true };
            var item = new FluentNavigationItem { Content = "Overview" };
            view.MenuItems.Add(item);
            var raised = 0;
            view.BackRequested += (_, _) => raised++;
            PixelHarness.Build(view, 400, 420);
            PixelHarness.Settle();
            view.SelectedItem = item;
            PixelHarness.Settle();

            var back = (Button)PixelHarness.Named(view, "PART_BackButton")!;
            Invoke(back);
            Assert.Equal(1, raised);
            Assert.Same(item, view.SelectedItem);

            view.IsBackButtonVisible = false;
            view.IsBackButtonVisible = true;
            PixelHarness.Settle(20);
            Assert.Same(back, PixelHarness.Named(view, "PART_BackButton"));
            Invoke(back);
            Assert.Equal(2, raised);
            Assert.Same(item, view.SelectedItem);
        });
    }

    private static void Invoke(Button button) =>
        ((IInvokeProvider)new ButtonAutomationPeer(button)).Invoke();

    /// <summary>
    /// A navigation key raised through PreviewKeyDown turns FocusVisualManager.ShowFocusCues on for the whole
    /// process - the framework registers that class handler on UIElement - and nothing turns it back off. Later
    /// tests read the gate as a precondition, so this restores it through the framework's own mouse path instead
    /// of leaving it dirty. The element is detached on purpose: a press inside the pane would select a destination.
    /// </summary>
    private static void ClearFocusCues() =>
        new Border().RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
        {
            RoutedEvent = UIElement.PreviewMouseDownEvent,
        });

    private static KeyEventArgs RaiseKey(UIElement element, Key key)
    {
        var args = new KeyEventArgs(Keyboard.PrimaryDevice, new TestPresentationSource(), 0, key)
        {
            RoutedEvent = UIElement.PreviewKeyDownEvent,
            Source = element,
        };
        element.RaiseEvent(args);
        return args;
    }

    private sealed class TestPresentationSource : PresentationSource
    {
        public override Visual? RootVisual { get; set; }
        public override bool IsDisposed => false;
        protected override CompositionTarget? GetCompositionTargetCore() => null;
    }
}
