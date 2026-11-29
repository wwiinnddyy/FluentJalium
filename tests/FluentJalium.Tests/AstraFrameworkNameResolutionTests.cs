using System.Reflection;
using FluentJalium.Tests.Pixel;
using FluentJalium.Themes;
using Jalium.UI;
using Jalium.UI.Controls;
using Jalium.UI.Controls.Primitives;
using Jalium.UI.Markup;
using Jalium.UI.Media;
using Xunit;

namespace FluentJalium.Tests;

/// <summary>
/// Whether a framework-owned colour name is read by NAME at call time on the NuGet 26.10.9 authority, which is the
/// precondition for the A2 retint layer (`ThemeResources/FrameworkRetints.jalxaml`) reaching any surface this library
/// cannot re-template.
///
/// The reading that motivated this file came from the sibling source tree, where the text-control families are
/// `private static readonly SolidColorBrush s_fallback = new(ThemeColors.ControlBorderFocused);` plus
/// `return TryFindResource("ControlBorderFocused") as Brush ?? s_fallback;` - so the static the IL census finds in
/// `.cctor` is the right-hand side of a null-coalescing operator, not the read path. That shape is not the authority:
/// a reference tree may be newer than the shipped assembly, and an earlier batch of this project had a source-tree
/// reading contradict 26.10.9 (the framework's `Style` property never reports a theme style on a mounted control).
/// So the shape gets measured here instead of inherited, one family per leg.
///
/// Nothing publishes `ControlBorderFocused`: the row is installed into the application dictionary inside the test and
/// removed in the same dispatcher turn, because a leftover entry would silently retint framework-drawn surfaces for
/// every later class in the shared host. Measuring with a runtime insert rather than a shipped row keeps this file
/// honest about one thing and defers the other: it proves the *lever exists*, not that a colour has been chosen for
/// it, which is a transcription decision that still needs its own upstream reading.
/// </summary>
[Collection(AstraThemeRuntimeCollection.Name)]
public sealed class AstraFrameworkNameResolutionTests : IDisposable
{
    private const string FocusedBorderName = "ControlBorderFocused";

    /// <summary>A colour no token in this library paints with, so seeing it can only mean the lookup was used.</summary>
    private static readonly Color Probe = Color.FromRgb(0x11, 0x22, 0x33);

    private readonly AstraThemeRuntimeFixture _fixture;

    public AstraFrameworkNameResolutionTests(AstraThemeRuntimeFixture fixture)
    {
        _fixture = fixture;
        _fixture.Run(() =>
        {
            FluentThemeManager.ApplyTheme(FluentThemeVariant.Light);
            FluentThemeManager.ApplyAccent(null);
        });
    }

    public void Dispose()
    {
        _fixture.Run(() =>
        {
            Application.Current!.Resources.Remove(FocusedBorderName);
            FluentThemeManager.OverrideBrush("AccentFillColorDefaultBrush", null);
            FluentThemeManager.ApplyTheme(FluentThemeVariant.Light);
        });
    }

    [Fact]
    public void An_application_entry_under_the_frameworks_focused_border_name_is_what_the_family_paints_with()
    {
        _fixture.Run(() =>
        {
            foreach (var family in new[] { typeof(TextBox), typeof(PasswordBox), typeof(NumberBox), typeof(AutoCompleteBox) })
            {
                var ours = new SolidColorBrush(Probe);
                var resources = Application.Current!.Resources;
                resources[FocusedBorderName] = ours;
                Brush resolved;
                try
                {
                    resolved = ResolveFocusedBorder(family);
                }
                finally
                {
                    resources.Remove(FocusedBorderName);
                }

                Assert.True(ReferenceEquals(ours, resolved),
                    $"{family.Name} returned {Describe(resolved)} instead of the installed instance, so its focused "
                    + $"border is not reachable through the name {FocusedBorderName} on this runtime");
            }
        });
    }

    [Fact]
    public void A_published_row_cannot_be_uninstalled_at_top_level_so_the_frameworks_green_is_unreachable()
    {
        // Rewritten the day the row shipped: this fact used to read the framework's own fallback, and publishing
        // ThemeResources/FrameworkRetints.jalxaml's row made that reading unconstructible - the name arrives through a
        // dictionary the manifest merges, so removing a top-level entry leaves the row in force. That is the fact now
        // pinned: the brand-green fallback is out of reach for any application-level write, and what the resolver
        // returns is the palette accent instance itself (#FF0078D4 in this host, where ApplyAccent(null) leaves the
        // palette at the system accent - measured, not inferred). Instance identity is why the row aliases instead of
        // redefining: ApplyAccent and OverrideBrush keep moving the focused border after this.
        _fixture.Run(() =>
        {
            Application.Current!.Resources.Remove(FocusedBorderName);
            var accent = FluentThemeManager.GetBrush("AccentFillColorDefaultBrush");
            var resolved = ResolveFocusedBorder(typeof(TextBox));
            Assert.Multiple(
                () => Assert.Same(accent, resolved),
                () => Assert.NotEqual(Color.FromRgb(0x1E, 0x79, 0x3F), ((SolidColorBrush)resolved).Color),
                () => Assert.NotEqual(Color.FromRgb(0x20, 0x72, 0x45), ((SolidColorBrush)resolved).Color),
                () => Assert.Equal(Describe(accent), Describe(resolved)));
        });
    }

    [Fact]
    public void The_published_row_moves_the_frameworks_focused_border_name_onto_our_accent()
    {
        // What ThemeResources/FrameworkRetints.jalxaml actually ships for this name, read without installing anything:
        // the framework's brand-green fallback must be gone from the lookup, and the value that replaces it must be
        // the same instance ApplyAccent and OverrideBrush move - otherwise the focused border follows the accent at
        // startup and drifts off it the moment the app retints.
        _fixture.Run(() =>
        {
            Application.Current!.Resources.Remove(FocusedBorderName);
            var accent = FluentThemeManager.GetBrush("AccentFillColorDefaultBrush");
            var published = Application.Current!.TryFindResource(FocusedBorderName);
            Assert.NotNull(published);
            Assert.Same(accent, published);
            Assert.Same(accent, ResolveFocusedBorder(typeof(TextBox)));
        });
    }

    /// <summary>
    /// The published retint rows, in both variants, read as the instance the palette holds for their twin and at the
    /// colour that variant declares. The instance half is what makes ApplyAccent and OverrideBrush keep working
    /// through the framework's name; the colour half is the part that could silently break: a StaticResource alias
    /// forwards one object, so if the theme flip ever stopped re-tinting that object in place the name would freeze on
    /// the variant that happened to be active at load - which is the exact failure the gradient deviation above
    /// documents for non-solid brushes. One leg per variant, applied before the read, because a built-but-not-shown
    /// element keeps whatever it resolved at build time.
    /// </summary>
    [Theory]
    [InlineData("ControlBorderFocused", "AccentFillColorDefaultBrush", FluentThemeVariant.Light)]
    [InlineData("ControlBorderFocused", "AccentFillColorDefaultBrush", FluentThemeVariant.Dark)]
    [InlineData("SurfaceBackground", "SolidBackgroundFillColorBaseBrush", FluentThemeVariant.Light)]
    [InlineData("SurfaceBackground", "SolidBackgroundFillColorBaseBrush", FluentThemeVariant.Dark)]
    [InlineData("ControlBorder", "ControlStrokeColorDefaultBrush", FluentThemeVariant.Light)]
    [InlineData("ControlBorder", "ControlStrokeColorDefaultBrush", FluentThemeVariant.Dark)]
    [InlineData("TextSecondary", "TextFillColorSecondaryBrush", FluentThemeVariant.Light)]
    [InlineData("TextSecondary", "TextFillColorSecondaryBrush", FluentThemeVariant.Dark)]
    [InlineData("TextPrimary", "TextFillColorPrimaryBrush", FluentThemeVariant.Light)]
    [InlineData("TextPrimary", "TextFillColorPrimaryBrush", FluentThemeVariant.Dark)]
    [InlineData("TextDisabled", "TextFillColorDisabledBrush", FluentThemeVariant.Light)]
    [InlineData("TextDisabled", "TextFillColorDisabledBrush", FluentThemeVariant.Dark)]
    public void A_retint_row_follows_the_theme_flip_to_the_variant_it_declares(string frameworkName, string twinKey, FluentThemeVariant variant)
    {
        _fixture.Run(() =>
        {
            FluentThemeManager.ApplyTheme(variant);
            try
            {
                var twin = FluentThemeManager.GetBrush(twinKey);
                var published = Application.Current!.TryFindResource(frameworkName);
                Assert.True(ReferenceEquals(twin, published),
                    $"{frameworkName} [{variant}] is not the {twinKey} instance its row names - the alias forwarded an "
                    + "object the palette no longer uses, i.e. it froze at load");
                // Solid in both variants: a non-solid twin behind an alias is the freeze case the gradient deviation
                // in FrameworkRetints.jalxaml documents, so the type is part of the claim, not an implementation detail.
                var solid = Assert.IsType<SolidColorBrush>(published);
                Assert.Equal(Assert.IsType<SolidColorBrush>(twin).Color, solid.Color);
            }
            finally
            {
                FluentThemeManager.ApplyTheme(FluentThemeVariant.Light);
            }
        });
    }

    /// <summary>
    /// What <c>ThemeResources/FrameworkRetints.jalxaml</c> now ships for <c>TextPrimary</c>, read without installing
    /// anything: the name resolves to the palette instance itself in both variants, so the framework's own opaque
    /// near-black (measured pre-row at #FF1D1D1F light / #FFF5F5F7 dark, recorded in docs/astra/ROADMAP.md #12 - that
    /// reading is no longer reachable through the lookup, which is why it lives in the ledger and not in an
    /// assertion) is gone. Instance identity is the half that could silently break: if the alias forwarded an object
    /// the palette no longer uses, the ink would still follow the theme and quietly drift off ApplyAccent and
    /// OverrideBrush. The second half is the finding that earned the row - the self-drawn <see cref="MenuItem"/>'s
    /// own resolver hands back that same instance, so the row reaches a surface no template of ours can replace.
    /// This is not a pixel claim; <see cref="A_self_drawn_menu_item_reads_the_primary_text_name" /> carries that limit.
    /// </summary>
    [Fact]
    public void The_published_row_moves_the_frameworks_primary_text_name_onto_our_ink()
    {
        _fixture.Run(() =>
        {
            var application = Application.Current!;
            FluentThemeManager.ApplyTheme(FluentThemeVariant.Light);
            try
            {
                var lightTwin = Assert.IsType<SolidColorBrush>(FluentThemeManager.GetBrush("TextFillColorPrimaryBrush"));
                var lightPublished = application.TryFindResource("TextPrimary");
                var lightMenuItem = ResolveMenuItemPrimaryText(new MenuItem());
                // Colour, not brush: the palette re-tints this one instance in place, so holding the object across the
                // flip holds whatever variant is active when the assertion finally reads it. Assert.Multiple defers
                // every lambda below to the end of the block, which is after Dark has been applied.
                var lightColour = lightTwin.Color;
                FluentThemeManager.ApplyTheme(FluentThemeVariant.Dark);
                var darkTwin = Assert.IsType<SolidColorBrush>(FluentThemeManager.GetBrush("TextFillColorPrimaryBrush"));
                var darkPublished = application.TryFindResource("TextPrimary");
                var darkColour = darkTwin.Color;
                var labelColour = ColorOf(InkedForeground());

                Assert.Multiple(
                    () => Assert.Same(lightTwin, lightPublished),
                    () => Assert.Same(darkTwin, darkPublished),
                    // One instance for both variants, which is what the alias forwards and what the in-place
                    // re-tint makes observable: the light handle IS the dark brush.
                    () => Assert.Same(lightTwin, darkTwin),
                    () => Assert.Equal(Color.FromArgb(0xE4, 0x00, 0x00, 0x00), lightColour),
                    () => Assert.Equal(Color.FromRgb(0xFF, 0xFF, 0xFF), darkColour),
                    // The framework's own reader hands back the forwarded instance, not a copy of its old fallback.
                    () => Assert.Same(lightTwin, lightMenuItem),
                    // A native Label still reads the *secondary* token, so the two names stay distinguishable.
                    () => Assert.NotEqual(labelColour, lightColour));
            }
            finally
            {
                FluentThemeManager.ApplyTheme(FluentThemeVariant.Light);
            }
        });
    }

    /// <summary>
    /// The palette-family text names the A2 layer was asked to consider that are still NOT published, measured as
    /// live framework projections: each is a non-null app-level entry and a *different object* from the shipped
    /// WinUI-literal token of the same meaning - the framework hands out opaque macOS-flavoured greys (and a constant
    /// white for <c>TextOnAccent</c>) where our palette ships translucent WinUI values that flip by variant. That
    /// divergence is why publishing is a decision rather than a formality, and the standing bar is a reader this layer
    /// cannot reach any other way. For <c>TextOnAccent</c> that bar is now half-cleared and the other half is what
    /// holds the row: <see cref="The_on_accent_name_is_read_by_name_per_call_by_the_families_that_hold_it" /> shows
    /// three live per-call readers, and
    /// <see cref="The_calendar_family_has_no_template_cell_and_builds_no_elements_to_write_onto" /> shows that
    /// behind them there is no element to write onto - the family paints itself, and what its readers return is glyph
    /// ink, which #50 keeps out of every capture. The measured colours below are the baseline that decision revisits.
    ///
    /// This theory used to carry a <c>TextSecondary</c> leg and then a <c>TextDisabled</c> leg. Both were deleted
    /// rather than re-pinned when their rows shipped, because every claim in this fact is false by design for a
    /// published name and the same instrument covers the published case better:
    /// <see cref="A_retint_row_follows_the_theme_flip_to_the_variant_it_declares" /> pins each name to the palette
    /// instance in both variants, and for <c>TextDisabled</c> the reader itself is a live control's generated label -
    /// four facts in <c>AstraForegroundRoutingTests</c> read the stamp back as our instance on a disabled
    /// CheckBox / RadioButton / ListBoxItem / ComboBoxItem.
    /// </summary>
    [Theory]
    [InlineData("TextOnAccent", "TextOnAccentFillColorPrimaryBrush", 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF)]
    public void A_remaining_text_name_is_a_live_projection_but_not_our_token(
        string frameworkName, string twinKey, byte lr, byte lg, byte lb, byte dr, byte dg, byte db)
    {
        _fixture.Run(() =>
        {
            var application = Application.Current!;
            FluentThemeManager.ApplyTheme(FluentThemeVariant.Light);
            try
            {
                var light = Assert.IsType<SolidColorBrush>(application.TryFindResource(frameworkName));
                var lightTwin = FluentThemeManager.GetBrush(twinKey);
                FluentThemeManager.ApplyTheme(FluentThemeVariant.Dark);
                var dark = Assert.IsType<SolidColorBrush>(application.TryFindResource(frameworkName));
                var darkTwin = Assert.IsType<SolidColorBrush>(FluentThemeManager.GetBrush(twinKey));
                Assert.Multiple(
                    () => Assert.Equal(Color.FromRgb(lr, lg, lb), light.Color),
                    () => Assert.Equal(Color.FromRgb(dr, dg, db), dark.Color),
                    // Projection is a distinct object from our token in both variants...
                    () => Assert.NotSame(light, lightTwin),
                    // ...and in Dark at least a distinct colour too (TextOnAccent's twin goes #000000 under its white).
                    () => Assert.NotEqual(dark.Color, darkTwin.Color));
            }
            finally
            {
                FluentThemeManager.ApplyTheme(FluentThemeVariant.Light);
            }
        });
    }

    /// <summary>
    /// The non-retemplatable reader that <c>TextPrimary</c>'s "no demonstrated reader" verdict was missing. A
    /// <see cref="MenuItem"/> is self-drawn (its <c>OnRender</c> resolves text colour by name, and the menu batch found
    /// no instantiable template to replace), so the framework's own name lookup is the only lever over its ink — and
    /// that lever is live for <c>TextPrimary</c>: <c>ResolvePrimaryTextBrush</c> returns the <c>TextPrimary</c>
    /// projection, and installing a sentinel under <c>TextPrimary</c> in <c>Application.Resources</c> makes the same
    /// call return that sentinel, so the resolver reads the name per call, exactly like <c>ControlBorderFocused</c>'s
    /// focused-border path. Proving this is what made a <c>TextPrimary → TextFillColorPrimaryBrush</c> alias row
    /// warranted, and the row now ships: <see cref="The_published_row_moves_the_frameworks_primary_text_name_onto_our_ink" />
    /// reads the resolver's resting value back as the palette instance. What this class still does not have is a
    /// PIXEL for that surface - every capture of a built MenuItem came back uniform #000000 (the #50 glyph limit),
    /// so the claim here is deliberately about resolution, not about appearance.
    /// </summary>
    [Fact]
    public void A_self_drawn_menu_item_reads_the_primary_text_name()
    {
        _fixture.Run(() =>
        {
            var application = Application.Current!;
            FluentThemeManager.ApplyTheme(FluentThemeVariant.Light);
            try
            {
                var item = new MenuItem();
                var resting = ResolveMenuItemPrimaryText(item);
                // The resolver's resting value is the framework's TextPrimary projection...
                Assert.Equal(ColorOf(application.TryFindResource("TextPrimary")), Assert.IsType<SolidColorBrush>(resting).Color);
                // ...and it follows whatever an application-level entry under that name holds.
                var sentinel = new SolidColorBrush(Probe);
                application.Resources["TextPrimary"] = sentinel;
                try
                {
                    Assert.True(ReferenceEquals(sentinel, ResolveMenuItemPrimaryText(item)),
                        "MenuItem.ResolvePrimaryTextBrush did not follow an installed TextPrimary entry, so the name "
                        + "is not read per call on this runtime and an alias row would reach nothing");
                }
                finally
                {
                    application.Resources.Remove("TextPrimary");
                }
            }
            finally
            {
                FluentThemeManager.ApplyTheme(FluentThemeVariant.Light);
            }
        });
    }

    /// <summary>
    /// The reader that earned the fifth row in <c>ThemeResources/FrameworkRetints.jalxaml</c>, proven at the PIXEL
    /// rather than at the dictionary. A <see cref="MenuFlyoutSubItem"/> paints its own row text (the ghost batch found
    /// the control's label unreachable from a template), and the name it paints from is <c>TextSecondary</c>: a probe
    /// brush installed under that name replaces the whole glyph run, while probes under the neighbouring names leave
    /// it on the value the shipped row forwards.
    ///
    /// Both branches are captured on an opaque plate, because the row's token is translucent (#9E000000) and a capture
    /// on nothing composites it onto the black harness host and reports no ink at all - measured after the row, 9120 of
    /// 9120 pixels black - which would make this a vacuous pass rather than a reading. The colour claimed is therefore
    /// the composite <see cref="PixelHarness.Over" /> predicts, not the brush's own bytes.
    /// </summary>
    [Theory]
    [InlineData("TextSecondary", true)]
    [InlineData("TextPrimary", false)]
    [InlineData("TextDisabled", false)]
    public void The_flyout_rows_own_text_is_painted_from_the_secondary_text_name(string frameworkName, bool isRead)
    {
        _fixture.Run(() =>
        {
            var application = Application.Current!;
            FluentThemeManager.ApplyTheme(FluentThemeVariant.Light);
            var host = PixelHarness.Backdrop(new MenuFlyoutSubItem { Text = "sub" }, PixelHarness.LightPage);
            PixelHarness.Build(host, 240, 38);
            PixelHarness.Settle(20);

            var token = Assert.IsType<SolidColorBrush>(FluentThemeManager.GetBrush("TextFillColorSecondaryBrush"));
            var rowInk = PixelHarness.Over(PixelHarness.LightPage, token.Color);
            var resting = PixelHarness.Render(host, 240, 38);
            var sentinel = new SolidColorBrush(Probe);
            application.Resources[frameworkName] = sentinel;
            try
            {
                PixelHarness.Settle(10);
                var painted = PixelHarness.Render(host, 240, 38);
                Assert.Multiple(
                    // The instrument reads an inked row on the plate, and no probe ink in it yet.
                    () => Assert.True(resting.Count(rowInk) > PaintedFloor,
                        $"the row's own text did not reach pixels before the probe; top={resting.Top(4)}"),
                    () => Assert.Equal(0, resting.Count(Probe)),
                    // Whether the name is on the paint path is decided by the same two counts after the probe lands.
                    () => Assert.Equal(isRead ? 0 : resting.Count(rowInk), painted.Count(rowInk)),
                    () => Assert.True(isRead ? painted.Count(Probe) > PaintedFloor : painted.Count(Probe) == 0,
                        $"expected {frameworkName} to{(isRead ? "" : " not")} reach the row text; top={painted.Top(4)}"));
            }
            finally
            {
                application.Resources.Remove(frameworkName);
            }
        });
    }

    /// <summary>
    /// The same name on a native <see cref="Label"/> carrying an explicit empty style: the control resolves its
    /// foreground from <c>TextSecondary</c>. Astra's implicit Label row supplies primary ink, and a local
    /// <c>Style = null</c> does not suppress this runtime's implicit lookup, so the empty style is what leaves the
    /// framework-name path measurable (spike/LabelInkProbe). Before the row this ink was
    /// the framework's opaque <c>#FF6E6E73</c>; it is now the palette instance the
    /// row forwards, and the probe leg is what shows the value still arrives through a per-call lookup rather than a
    /// load-time substitution. A built control keeps what it resolved at build time, so the probe has to be installed
    /// before the element is built for the reading to mean anything.
    /// </summary>
    [Fact]
    public void A_native_label_resolves_its_ink_from_the_same_name()
    {
        _fixture.Run(() =>
        {
            var application = Application.Current!;
            FluentThemeManager.ApplyTheme(FluentThemeVariant.Light);
            var token = Assert.IsType<SolidColorBrush>(FluentThemeManager.GetBrush("TextFillColorSecondaryBrush"));
            try
            {
                // The row forwards the palette instance itself, so the Label's ink is that object, not a copy of it.
                Assert.Same(token, InkedForeground());

                application.Resources["TextSecondary"] = new SolidColorBrush(Probe);
                var probed = InkedForeground();

                Assert.Multiple(
                    // The name reaches the property, not just the dictionary: the built element resolved the probe.
                    () => Assert.Equal(Probe, ColorOf(probed)),
                    // And the neighbouring name is not what carries this ink - the Label follows TextSecondary only.
                    () => Assert.NotEqual(ColorOf(application.TryFindResource("TextPrimary")), ColorOf(probed)));
            }
            finally
            {
                application.Resources.Remove("TextSecondary");
                Assert.Same(token, InkedForeground());
            }
        });
    }

    /// <summary>
    /// The last colour name in the #12 gap table, and the round that answers the question the goal put to it: which
    /// surface does <c>TextOnAccent</c> actually paint? Shape one of the census - a by-name read that runs per call -
    /// is here, and it holds for three families: install a probe under the name and each resolver hands back the probe
    /// instance, then hands back the projection again once the probe is gone. Shape three is what separates this name
    /// from the text rows already shipped: <c>ThemeColors</c> has no <c>TextOnAccent</c> member (pinned by
    /// <see cref="The_on_accent_name_has_no_theme_colors_member_so_every_read_of_it_is_a_lookup" />), so unlike
    /// <c>TextDisabled</c> - whose framework grey and name projection coincide in value, which cost that row a round -
    /// there is no direct static read here that an alias could miss. What the row still does not have is a surface: see
    /// <see cref="The_calendar_family_carries_no_template_cell_in_this_host_so_the_name_reaches_no_ink" />. That is why
    /// the name stays unpublished while its lever is measured, and why this class keeps the probe install/remove inside
    /// one dispatcher turn: nothing ships this name, so a leftover entry would be an unrecorded retint.
    /// </summary>
    [Theory]
    [InlineData(typeof(Calendar), "ResolveSelectedTextBrush")]
    [InlineData(typeof(CalendarDayButton), "ResolveSelectedForegroundBrush")]
    [InlineData(typeof(DataGridRowHeader), "ResolveSelectionIndicatorBrush")]
    public void The_on_accent_name_is_read_by_name_per_call_by_the_families_that_hold_it(Type family, string resolverName)
    {
        _fixture.Run(() =>
        {
            var application = Application.Current!;
            FluentThemeManager.ApplyTheme(FluentThemeVariant.Light);
            var control = (Control)Activator.CreateInstance(family)!;
            var resolver = family.GetMethod(resolverName, BindingFlags.Instance | BindingFlags.NonPublic)
                ?? throw new InvalidOperationException(
                    $"{family.Name} has no {resolverName} on this runtime, so the IL census that named it does not "
                    + "describe 26.10.9 and this family needs a different instrument");

            var resting = Assert.IsType<SolidColorBrush>(resolver.Invoke(control, null));
            var projection = Assert.IsType<SolidColorBrush>(application.TryFindResource(OnAccentName));
            var probe = new SolidColorBrush(Probe);
            application.Resources[OnAccentName] = probe;
            Brush? followed;
            Brush? restored;
            try
            {
                followed = Assert.IsType<SolidColorBrush>(resolver.Invoke(control, null));
            }
            finally
            {
                application.Resources.Remove(OnAccentName);
                restored = Assert.IsType<SolidColorBrush>(resolver.Invoke(control, null));
            }

            Assert.Multiple(
                // The resting value is the framework's own projection, and it is white in both variants - the literal
                // our palette does not carry, which is what made this name a candidate at all.
                () => Assert.Same(projection, resting),
                () => Assert.Equal(Color.FromRgb(0xFF, 0xFF, 0xFF), resting.Color),
                // The read is per call: the resolver returns the installed instance, not a copy of its old value.
                () => Assert.True(ReferenceEquals(probe, followed),
                    $"{family.Name}.{resolverName}() returned {Describe(followed)} with a probe installed, so the name "
                    + "is not the lever for this family and a row would reach nothing here"),
                () => Assert.Same(resting, restored));
        });
    }

    /// <summary>
    /// The census shape that decides how complete an alias row could be. <c>TextPrimary</c>, <c>TextSecondary</c>,
    /// <c>TextDisabled</c> and <c>ControlBorderFocused</c> are all also static members of the framework's own
    /// <c>ThemeColors</c>, so a surface reading <c>ThemeColors.TextDisabled</c> directly is outside the reach of
    /// whatever the name resolves to - the reason <c>TextDisabled</c>'s value coincidence had to be untangled by a
    /// probe rather than by a colour comparison. <c>TextOnAccent</c> has no such member, so a row for it would cover
    /// every read the runtime makes of the name. Pinned as a fact because the claim is about the shipped assembly: a
    /// later version that adds the member reintroduces the ambiguity, and this is where that would show up.
    /// </summary>
    [Fact]
    public void The_on_accent_name_has_no_theme_colors_member_so_every_read_of_it_is_a_lookup()
    {
        _fixture.Run(() =>
        {
            var colors = FrameworkType("Jalium.UI.Controls.Themes.ThemeColors");
            Assert.Null(colors.GetProperty("TextOnAccent", BindingFlags.Public | BindingFlags.Static));
            Assert.Null(colors.GetField("TextOnAccent", BindingFlags.Public | BindingFlags.Static));
            foreach (var name in new[] { "TextPrimary", "TextSecondary", "TextDisabled", "ControlBorderFocused" })
            {
                Assert.NotNull(TypeMember(colors, name));
            }
        });
    }

    /// <summary>
    /// Shape two, and what it does and does not say. The name is read in six compiled framework dictionaries
    /// (Calendar, DataGrid, TreeDataGrid, Dialogs, TitleBar, ToggleControls - the IL census in
    /// <c>spike/OnAccentProbe</c> lists them by generated builder), and every one of those families is one this library
    /// re-templates, so those reads ask a question our own markup never asks. What is left are the three code readers
    /// above, and they sit on a family that carries no <c>Control.Template</c> cell and builds no elements at all:
    /// a built calendar holds zero visual children where a <see cref="Button"/> built through the same harness in the
    /// same turn holds a tree.
    ///
    /// That shape is NOT "nothing paints", and this fact used to be named as if it were. The family draws itself in
    /// <c>OnRender</c> and does print a face - see
    /// <see cref="AstraCalendarFamilyTests.A_self_drawn_family_member_prints_a_face_without_a_visual_tree" />, which
    /// measures 80k+ surface pixels and 39 distinct colours for a 300x300 calendar, and
    /// <see cref="AstraCalendarFamilyTests.A_selected_day_reaches_pixels_on_a_control_that_has_no_parts_to_write_onto" />,
    /// which shows a state arriving as pixels. So the reason this row stays un-issued is not a missing surface but
    /// what the name carries: every one of its readers returns the selected-day TEXT brush, and glyph ink is #50's
    /// wall - measured in <c>spike/CalendarProbe</c>, where installing a probe under <c>TextOnAccent</c> moved 0
    /// pixels of a calendar while the same install under <c>AccentBrush</c> moved its 88 accent pixels.
    /// </summary>
    [Theory]
    [InlineData(typeof(Calendar))]
    [InlineData(typeof(DatePicker))]
    [InlineData(typeof(TimePicker))]
    public void The_calendar_family_has_no_template_cell_and_builds_no_elements_to_write_onto(Type family)
    {
        _fixture.Run(() =>
        {
            var calibration = new Button { Content = "calibrate" };
            PixelHarness.Build(calibration, 120, 32);
            Assert.True(VisualTreeHelper.GetChildrenCount(calibration) > 0,
                "the walk itself found no tree even for a button, so a zero below says nothing about this family");

            var subject = (Control)Activator.CreateInstance(family)!;
            var implicitStyle = Assert.IsType<Style>(Application.Current!.TryFindResource(family));
            PixelHarness.Build(subject, 320, 280);

            Assert.Multiple(
                () => Assert.Null(implicitStyle.Setters.Cast<object>().OfType<Setter>()
                    .FirstOrDefault(static setter => setter.Property == Control.TemplateProperty)?
                    .Value as ControlTemplate),
                () => Assert.Equal(0, VisualTreeHelper.GetChildrenCount(subject)));
        });
    }

    /// <summary>
    /// The carrier question the last colour round left unanswered, measured on this layer's own row shape. The #12 gap
    /// table's <c>CaptionFontSize</c> entry was closed as "Known Gap, no Double carrier" on the strength of
    /// <see cref="AstraTypographyTests.A_numeric_row_written_in_markup_loses_its_number_while_one_written_in_code_does_not" />
    /// - but that fact measures a row that carries a <em>literal</em>, and no row in
    /// <c>ThemeResources/FrameworkRetints.jalxaml</c> has ever carried a literal: every shipped row is a
    /// <c>StaticResource</c> redirect. A redirect needs no number, so the earlier verdict was reasoning from the wrong
    /// experiment, and this is the right one: a redirect row does carry a number, all the way to a mounted
    /// <c>TextBlock.FontSize</c>. The leg below reads 9 on keys of its own; the same redirect aimed at the real
    /// framework names, run in <c>spike/OnAccentProbe</c> mode <c>carrier</c>, moved a mounted <c>FontSize</c> from the
    /// projected 10 to <c>SmallFontSize</c>'s 8 and back to 10 once the row was removed.
    ///
    /// What the same reading gives back is the reason not to publish: the row holds a <em>copy</em> taken while it was
    /// parsed. Moving the source to 5 leaves the alias on 9, so a <c>CaptionFontSize</c> row would freeze the framework's
    /// caption size against whatever drives its projection, where the seven brush rows stay live because a brush is a
    /// reference and <c>ApplyAccent</c>/<c>OverrideBrush</c> retint the instance the row forwarded. Both legs run on keys
    /// of this class's own so no framework name is installed in the shared host.
    /// </summary>
    [Fact]
    public void A_redirect_row_carries_a_number_to_a_live_font_size_and_freezes_it_there()
    {
        const string Source = "AstraFrameworkNameResolutionTests.NumericSource";
        const string Aliased = "AstraFrameworkNameResolutionTests.NumericAlias";
        _fixture.Run(() =>
        {
            var resources = Application.Current!.Resources;
            resources[Source] = 9d;
            var alias = (ResourceDictionary)XamlReader.Parse(
                "<ResourceDictionary xmlns='http://schemas.jalium.ui/2024' " +
                "xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>" +
                $"<StaticResource x:Key='{Aliased}' ResourceKey='{Source}' />" +
                "</ResourceDictionary>")!;
            var consumer = (ResourceDictionary)XamlReader.Parse(
                "<ResourceDictionary xmlns='http://schemas.jalium.ui/2024' " +
                "xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>" +
                "<Style x:Key='S' TargetType='TextBlock'>" +
                $"<Setter Property='FontSize' Value='{{ThemeResource {Aliased}}}' /></Style>" +
                "</ResourceDictionary>")!;
            var merged = resources.MergedDictionaries;
            merged.Add(alias);
            merged.Add(consumer);
            try
            {
                // The row resolved during the parse: the alias entry is already the number, not a deferred reference.
                Assert.Equal(9d, Assert.IsType<double>(alias[Aliased]));

                var first = MountSize((Style)consumer["S"]!);
                resources[Source] = 5d;
                var second = MountSize((Style)consumer["S"]!);
                Assert.Multiple(
                    () => Assert.Equal(9d, first),
                    // A live alias would follow the source; the measured shape is a copy, which is the cost a published
                    // numeric row would pay against the framework's own typography driver.
                    () => Assert.Equal(9d, second),
                    () => Assert.Equal(5d, Assert.IsType<double>(Application.Current!.TryFindResource(Source))));
            }
            finally
            {
                merged.Remove(consumer);
                merged.Remove(alias);
                resources.Remove(Source);
            }
        });
    }

    /// <summary>
    /// Why the row is still not published even though the carrier exists: a redirect has to point at something of ours,
    /// and this layer has no number to point at. The name is a live <c>Double</c> projection (with a sibling
    /// <c>SmallFontSize</c> that a redirect could nominally borrow), the upstream key a Fluent transcription would
    /// answer to resolves to nothing, <c>ThemeColors</c> carries no member for it (so no read of it is outside the
    /// layer's reach), and <c>SystemFonts.CaptionFontSize</c> reports a number that an application-level entry does not
    /// move - measured in <c>spike/OnAccentProbe</c>'s <c>carrier</c> leg, where installing a redirect under the
    /// framework name left <c>SystemFonts</c> on 12 while a mounted <c>FontSize</c> followed to 8.
    ///
    /// ROADMAP #72 rewrote the last leg of that argument. <c>FluentThemeManager</c> now drives the framework's own
    /// typography, so the projection is 14/12/10 and the caption pair this test once used as its witness has
    /// <em>coincided</em> (12 against 12) - it can no longer show an entry that reaches one reader and not the other.
    /// The witness is therefore read from the pair that still disagrees: the driver value application code did reach
    /// (<c>ThemeManager.CurrentBodyFontSize</c>, 14) against the system message size it did not (12), which is the same
    /// shape of fact with a different pair of names.
    /// </summary>
    [Fact]
    public void The_caption_size_name_is_a_projected_double_with_no_astra_number_to_alias_it_to()
    {
        _fixture.Run(() =>
        {
            var application = Application.Current!;
            var caption = Assert.IsType<double>(application.TryFindResource("CaptionFontSize"));
            var small = Assert.IsType<double>(application.TryFindResource("SmallFontSize"));
            var colors = FrameworkType("Jalium.UI.Controls.Themes.ThemeColors");
            var systemFonts = FrameworkType("Jalium.UI.SystemFonts");
            var member = TypeMember(systemFonts, "CaptionFontSize")
                ?? throw new InvalidOperationException(
                    "SystemFonts exposes no CaptionFontSize on this runtime, so the third caption number this reading "
                    + "claims is not a fact about 26.10.9");
            var message = TypeMember(systemFonts, "MessageFontSize")
                ?? throw new InvalidOperationException(
                    "SystemFonts exposes no MessageFontSize on this runtime, so the disagreement leg has no witness");
            var driver = TypeMember(FrameworkType("Jalium.UI.Controls.Themes.ThemeManager"), "CurrentBodyFontSize")
                ?? throw new InvalidOperationException(
                    "ThemeManager exposes no CurrentBodyFontSize on this runtime, so #72's driver is not the member this "
                    + "reading names");
            var driven = Convert.ToDouble(ReadMember(driver), System.Globalization.CultureInfo.InvariantCulture);

            Assert.Multiple(
                () => Assert.True(caption > 0d, $"the framework projected {caption} for its own caption size"),
                () => Assert.NotEqual(caption, small),
                // The upstream name this library transcribes from has no answer at all on this runtime: the census
                // found zero reads of CaptionTextBlockFontSize, and no row of ours is published under it.
                () => Assert.Null(application.TryFindResource("CaptionTextBlockFontSize")),
                () => Assert.Null(TypeMember(colors, "CaptionFontSize")),
                // The consequence of #72, stated as a fact rather than left to go stale: the projection and the system
                // number now agree for the caption, so the caption pair proves nothing about reach.
                () => Assert.Equal(caption, Convert.ToDouble(ReadMember(member), System.Globalization.CultureInfo.InvariantCulture)),
                // What still proves it: a number the application-level driver moved, against a system number it left.
                () => Assert.Equal(14d, driven),
                () => Assert.NotEqual(driven, Convert.ToDouble(ReadMember(message), System.Globalization.CultureInfo.InvariantCulture)));
        });
    }

    private static object? ReadMember(object member) => member switch
    {
        PropertyInfo property => property.GetValue(null),
        FieldInfo field => field.GetValue(null),
        _ => throw new InvalidOperationException($"{member.GetType().Name} is neither a property nor a field"),
    };

    private static double MountSize(Style style)
    {
        var block = new TextBlock { Text = "size", Style = style };
        PixelHarness.Build(block, 240, 40);
        PixelHarness.Settle(12);
        return block.FontSize;
    }

    private const string OnAccentName = "TextOnAccent";

    private static Type FrameworkType(string full)
    {
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            if (assembly.GetType(full, throwOnError: false) is { } found)
            {
                return found;
            }
        }

        throw new InvalidOperationException($"{full} is not in the loaded runtime, so this reading has no authority");
    }

    private static object? TypeMember(Type holder, string name) =>
        holder.GetProperty(name, BindingFlags.Public | BindingFlags.Static)
        ?? (object?)holder.GetField(name, BindingFlags.Public | BindingFlags.Static);

    // ---------- helpers ----------

    /// <summary>The pixel floor <see cref="AstraMenuTests"/> uses for "this ink is really painted", measured here at
    /// 38 pixels on a 240x38 row, so the floor is the menu batch's own and not a number picked for this file.</summary>
    private const int PaintedFloor = 8;

    /// <summary>MenuItem's own per-call text-colour resolution. Not public; reaching it is a test-only instrument, the
    /// same shape as <see cref="ResolveFocusedBorder" /> — the product ban on framework reflection is unaffected.</summary>
    private static Brush? ResolveMenuItemPrimaryText(MenuItem item)
    {
        var resolver = typeof(MenuItem).GetMethod("ResolvePrimaryTextBrush", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException(
                "MenuItem has no ResolvePrimaryTextBrush on this runtime, so the menu-ink reading does not describe 26.10.9");
        return (Brush?)resolver.Invoke(item, null);
    }

    /// <summary>
    /// The framework's own per-call resolution of the focused-border brush. The method is not public, and reaching it
    /// is a test-only instrument: product code may not reflect into framework internals (AGENTS.md, enforced by
    /// AstraGateTests.Theme_kernel_stays_free_of_repair_loops_and_reflection).
    /// </summary>
    private static Brush ResolveFocusedBorder(Type family)
    {
        var control = (Control)Activator.CreateInstance(family)!;
        var resolver = family.GetMethod("ResolveFocusedBorderBrush", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException(
                $"{family.Name} has no ResolveFocusedBorderBrush on this runtime, so the source-tree reading of the "
                + "name-lookup path does not describe 26.10.9 - this family needs a different instrument");
        return Assert.IsAssignableFrom<Brush>(resolver.Invoke(control, null))
            ?? throw new InvalidOperationException($"{family.Name}.{resolver.Name}() returned null");
    }

    private static string Describe(Brush? brush) => brush switch
    {
        null => "null",
        SolidColorBrush solid => $"{brush.GetType().Name} #{solid.Color.A:X2}{solid.Color.R:X2}{solid.Color.G:X2}{solid.Color.B:X2}",
        _ => brush.GetType().Name,
    };

    private static Color ColorOf(object? brush) => Assert.IsType<SolidColorBrush>(brush).Color;

    /// <summary>The foreground a native <see cref="Label"/> carrying an explicit empty <see cref="Style"/> resolves
    /// to, built under whatever theme variant is currently applied (a built-but-not-shown element keeps what it
    /// resolved at build time). The empty style is load-bearing: Astra ships an implicit Label row that supplies
    /// primary ink, and a local <c>Style = null</c> does not suppress this runtime's implicit lookup - the element
    /// still builds with that template and that ink (spike/LabelInkProbe). An explicit style with no setters does
    /// suppress it, which leaves the framework's own TextSecondary resolution as the only source of foreground.</summary>
    private static Brush? InkedForeground()
    {
        var label = new Label { Content = "Reading", Style = new Style(typeof(Label)) };
        PixelHarness.Build(label, 200, 40);
        return label.Foreground;
    }

    /// <summary>
    /// Whether a native type can be re-templated at all, measured on the shipped authority instead of inherited
    /// from the reference tree. ContentControl.cs:388 there flips a plain ContentControl to template management
    /// when a template is assigned; 26.11.0 does not. Handing a template to ContentControl, GroupItem or
    /// NavigationViewItemHeader leaves UsesDirectContent true and builds no named template part. GroupItem's
    /// explicit empty Style suppresses Astra's implicit ContentTemplate so the child remains the framework's
    /// unnamed direct-content TextBlock. Only a subclass that calls UseTemplateContentManagement builds the
    /// template, which is why FluentNavigationHeader exists and why a template row on these natives would be a
    /// dead row (audits/navigation.md §13). The opted-in probe is the positive half: without it, "no named part"
    /// could just mean the walk cannot find parts at all.
    /// </summary>
    [Fact]
    public void A_content_control_without_the_opt_in_stores_a_template_it_never_builds()
    {
        _fixture.Run(() =>
        {
            static ControlTemplate Template(string targetType) => (ControlTemplate)XamlReader.Parse(
                $"<ControlTemplate xmlns='http://schemas.jalium.ui/2024' TargetType='{targetType}'>" +
                "<TextBlock Name='ProbePart' Text='{TemplateBinding Content}' /></ControlTemplate>");

            var plain = new ContentDirectProbe { Content = "x", Template = Template("ContentControl") };
            var group = new GroupDirectProbe
            {
                Content = "x",
                Style = new Style(typeof(GroupItem)),
                Template = Template("GroupItem"),
            };
            var header = new HeaderDirectProbe { Content = "x", Template = Template("NavigationViewItemHeader") };
            var optedIn = new OptedInProbe { Content = "x", Template = Template("ContentControl") };

            foreach (var control in new ContentControl[] { plain, group, header, optedIn })
            {
                PixelHarness.Build(control, 200, 60);
                PixelHarness.Settle(4);
                Assert.NotNull(control.Template);
            }

            Assert.True(plain.Direct);
            Assert.True(group.Direct);
            Assert.True(header.Direct);
            Assert.False(optedIn.Direct);

            Assert.Null(PixelHarness.Named(plain, "ProbePart"));
            Assert.Null(PixelHarness.Named(group, "ProbePart"));
            Assert.Null(PixelHarness.Named(header, "ProbePart"));
            Assert.NotNull(PixelHarness.Named(optedIn, "ProbePart"));

            // The child the first two do show is direct content: an unnamed TextBlock, not the template's part.
            foreach (var control in new ContentControl[] { plain, group })
            {
                Assert.Equal(1, VisualTreeHelper.GetChildrenCount(control));
                var child = Assert.IsType<TextBlock>(VisualTreeHelper.GetChild(control, 0));
                Assert.Equal(string.Empty, child.Name);
            }
            Assert.Equal(0, VisualTreeHelper.GetChildrenCount(header));
        });
    }

    [Fact]
    public void GroupItem_foreground_and_font_size_on_the_parent_do_not_reach_its_generated_text()
    {
        _fixture.Run(() =>
        {
            var ink = new SolidColorBrush(Color.FromRgb(0x12, 0x34, 0x56));
            var controlStyle = new Style(typeof(GroupItem));
            controlStyle.Setters.Add(new Setter(Control.ForegroundProperty, ink));
            controlStyle.Setters.Add(new Setter(Control.FontSizeProperty, 31d));
            controlStyle.Setters.Add(new Setter(Control.FontWeightProperty, FontWeights.Bold));
            var textStyle = new Style(typeof(GroupItem));
            textStyle.Setters.Add(new Setter(TextBlock.ForegroundProperty, ink));
            textStyle.Setters.Add(new Setter(TextBlock.FontSizeProperty, 31d));
            textStyle.Setters.Add(new Setter(TextBlock.FontWeightProperty, FontWeights.Bold));
            var groups = new[]
            {
                new GroupItem { Content = "Control properties", Style = controlStyle },
                new GroupItem { Content = "TextBlock properties", Style = textStyle },
            };

            foreach (var group in groups)
            {
                PixelHarness.Build(group, 240, 60);
                Assert.Equal(1, VisualTreeHelper.GetChildrenCount(group));
                var text = Assert.IsType<TextBlock>(VisualTreeHelper.GetChild(group, 0));
                Assert.Multiple(
                    () => Assert.Equal(string.Empty, text.Name),
                    () => Assert.Equal(Color.FromRgb(0xFF, 0xFF, 0xFF), Assert.IsType<SolidColorBrush>(text.Foreground).Color),
                    () => Assert.Equal(14d, text.FontSize),
                    () => Assert.Equal(FontWeights.Bold, text.FontWeight));
            }

            Assert.Same(controlStyle, groups[0].Style);
            Assert.Same(textStyle, groups[1].Style);
            Assert.Same(ink, groups[0].Foreground);
            Assert.Same(ink, groups[0].GetValue(TextBlock.ForegroundProperty));
            Assert.Same(ink, groups[1].GetValue(TextBlock.ForegroundProperty));
        });
    }

    private sealed class ContentDirectProbe : ContentControl
    {
        public bool Direct => UsesDirectContent;
    }

    private sealed class GroupDirectProbe : GroupItem
    {
        public bool Direct => UsesDirectContent;
    }

    private sealed class HeaderDirectProbe : NavigationViewItemHeader
    {
        public bool Direct => UsesDirectContent;
    }

    private sealed class OptedInProbe : ContentControl
    {
        public OptedInProbe() => UseTemplateContentManagement();
        public bool Direct => UsesDirectContent;
    }
}
