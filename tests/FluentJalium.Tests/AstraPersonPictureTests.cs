using FluentJalium.Controls;
using FluentJalium.Tests.Pixel;
using FluentJalium.Themes;
using Jalium.UI;
using Jalium.UI.Automation;
using Jalium.UI.Controls;
using Jalium.UI.Media;
using Jalium.UI.Media.Imaging;
using Jalium.UI.Shapes;

namespace FluentJalium.Tests;

/// <summary>
/// What the person picture decides for itself and what its style has to deliver. 26.11.0 ships no
/// <c>PersonPicture</c> (spike/ControlCensus), so the control, the initials generator and the badge decision are this
/// layer's; the names, the numbers and the eleven resource rows are upstream's, transcribed from
/// <c>PersonPicture.xaml</c> blob 1bd0a1c6f84ab4565c2b2c8fd10ba092e4ebb98c,
/// <c>PersonPicture_themeresources.xaml</c> blob 228efb45b2e22ae1d482304ecf9b2a6af1496011 and
/// <c>InitialsGenerator.cpp</c> blob 7747fd1000a0db817a7ceba76c70b1b61199eb6f.
/// </summary>
/// <remarks>
/// <para>
/// The assertions split where a claim can be faked. That the two symbol-font states were reached is read off the
/// <em>font family the initials part is wearing</em>, because the glyph text alone would read the same if the trigger
/// had matched nothing; that the photo is shown is read off pixels, because a brush on a part proves only that a
/// property was written. Text has no ink on this runtime (#50), so nothing here claims to have photographed the
/// initials, the number or a glyph - only that the part holds the string and is laid out.
/// </para>
/// <para>
/// One measurement is this file's own: <c>Ellipse.Fill</c> with an <c>ImageBrush</c> had never been asked to paint in
/// this suite. The photo test counts the image's colour in a capture of the control, and the same colour is counted
/// zero times on a control without a picture, so "the photo layer draws" is a reading rather than an assumption
/// (docs/astra/audits/person-picture.md §5).
/// </para>
/// </remarks>
[Collection(AstraThemeRuntimeCollection.Name)]
public sealed class AstraPersonPictureTests
{
    /// <summary>The image's own colour: no Astra token produces it, so counting it cannot mistake a token for the photo.</summary>
    private static readonly Color PhotoGreen = Color.FromRgb(0x12, 0xAB, 0x34);

    private const string GroupGlyph = "\uE716";

    private const string PlaceholderGlyph = "\uE77B";

    private readonly AstraThemeRuntimeFixture _fixture;

    public AstraPersonPictureTests(AstraThemeRuntimeFixture fixture)
    {
        _fixture = fixture;
        _fixture.Run(() =>
        {
            FluentThemeManager.ApplyTheme(FluentThemeVariant.Light);
            FluentThemeManager.ApplyAccent(null);
        });
    }

    [Fact]
    public void The_named_style_lands_and_the_template_realizes_every_part()
    {
        _fixture.Run(() =>
        {
            var picture = Picture();

            // Each name is read back as its own type: a template that parsed and dropped a branch would still hand
            // back a control that has a style.
            Assert.NotNull(Part(picture, "RootGrid") as Grid);
            Assert.NotNull(Part(picture, "BackgroundEllipse") as Ellipse);
            Assert.NotNull(Part(picture, "InitialsTextBlock") as TextBlock);
            Assert.NotNull(Part(picture, "PersonPictureEllipse") as Ellipse);
            Assert.NotNull(Part(picture, "BadgeGrid") as Grid);
            Assert.NotNull(Part(picture, "BadgingBackgroundEllipse") as Ellipse);
            Assert.NotNull(Part(picture, "BadgingEllipse") as Ellipse);
            Assert.NotNull(Part(picture, "BadgeNumberTextBlock") as TextBlock);
            Assert.NotNull(Part(picture, "BadgeGlyphIcon") as FontIcon);
        });
    }

    [Fact]
    public void The_default_style_carries_upstreams_eight_setters()
    {
        _fixture.Run(() =>
        {
            var picture = Picture();

            // PersonPicture.xaml:5-13. FontFamily (:11) is the only setter upstream writes that this layer cannot:
            // it points at ContentControlThemeFontFamily, which no dictionary here publishes (audit §3).
            Assert.Same(Resource("PersonPictureForegroundThemeBrush"), picture.Foreground);
            Assert.Same(Resource("PersonPictureEllipseFillThemeBrush"), picture.Background);
            Assert.Same(Resource("PersonPictureEllipseFillStrokeBrush"), picture.BorderBrush);
            Assert.Equal(new Thickness(1), picture.BorderThickness);
            Assert.Equal(FontWeights.SemiBold, picture.FontWeight);
            Assert.False(picture.IsTabStop);

            // Width/Height cannot be read off a mounted control: the square-on-SizeChanged rule writes 96 itself
            // (PersonPicture.cpp:563-617), so that reading is 96 whether or not the style carries the two setters.
            // Before layout only a style setter has written, so an unmounted instance attributes the number.
            var unmounted = new FluentPersonPicture();
            Assert.Equal(96, unmounted.Width, 1);
            Assert.Equal(96, unmounted.Height, 1);

            // :65 binds the ring's StrokeThickness to BorderThickness; the Thickness-to-double binding fails in
            // silence, so the control copies the one number across. The ring is the receiver asserted here.
            Assert.Equal(1, Ring(picture).StrokeThickness, 1);
        });
    }

    [Fact]
    public void A_hosts_BorderThickness_reaches_the_ring()
    {
        _fixture.Run(() =>
        {
            var picture = Picture();
            picture.BorderThickness = new Thickness(3);
            Assert.Equal(3, Ring(picture).StrokeThickness, 1);
        });
    }

    [Theory]
    [InlineData("PersonPictureForegroundThemeBrush", "TextFillColorPrimaryBrush")]
    [InlineData("PersonPictureEllipseBadgeForegroundThemeBrush", "TextOnAccentFillColorPrimaryBrush")]
    [InlineData("PersonPictureEllipseBadgeFillThemeBrush", "AccentFillColorDefaultBrush")]
    [InlineData("PersonPictureEllipseBadgeStrokeThemeBrush", "ControlFillColorTransparentBrush")]
    [InlineData("PersonPictureEllipseFillThemeBrush", "ControlAltFillColorQuarternaryBrush")]
    [InlineData("PersonPictureEllipseFillStrokeBrush", "CardStrokeColorDefaultBrush")]
    public void Each_alias_points_where_upstream_points(string alias, string target)
    {
        _fixture.Run(() =>
        {
            // Upstream :5-10. The fifth row is the one adaptation: upstream names ControlAltFillColorQuarternary, a
            // Color in this palette and not a brush a shape can wear, so it points at the matching brush (audit §2).
            Assert.Same(Resource(target), Resource(alias));
            Assert.IsAssignableFrom<Brush>(Resource(alias));
        });
    }

    [Fact]
    public void The_badge_margin_row_is_a_thickness_this_reader_can_carry()
    {
        _fixture.Run(() =>
        {
            // Upstream :15 / :28 / :41. A Thickness row is the one metric shape that parses and keeps its numbers;
            // its own consumers are the template's margin, read below.
            Assert.Equal(new Thickness(0, -4, -4, 0), Resource("PersonPictureBadgeGridMargin"));
            Assert.Equal(new Thickness(0, -4, -4, 0), ((Grid)Part(Picture(), "BadgeGrid")!).Margin);
        });
    }

    [Theory]
    [InlineData("PersonPictureEllipseBadgeStrokeOpacity")]
    [InlineData("PersonPictureEllipseBadgeImageSourceStrokeOpacity")]
    [InlineData("PersonPictureEllipseStrokeThickness")]
    [InlineData("PersonPictureEllipseBadgeStrokeThickness")]
    [InlineData("PersonPictureBadgeGridMarginX")]
    [InlineData("PersonPictureInitialsFontSize")]
    public void The_metric_names_upstream_publishes_but_this_layer_cannot_stay_out(string key)
    {
        _fixture.Run(() =>
        {
            // The first four are x:Double rows, which this reader either rejects or reads back as zero; publishing a
            // row that lies about its number would be worse than none (spike/DoubleRowProbe). The last two are names
            // upstream never writes, pinned here so a future helper cannot quietly invent them.
            Assert.Null(Resource(key));
        });
    }

    [Theory]
    [InlineData(null, "")]
    [InlineData("", "")]
    [InlineData("Ada", "A")]
    [InlineData("ada", "A")]
    [InlineData("Ada Lovelace", "AL")]
    [InlineData("  Ada   Lovelace  ", "AL")]
    [InlineData("Ada (Lovelace)", "A")]
    [InlineData("Ada {Lovelace}", "A")]
    [InlineData("Ada [Lovelace]", "A")]
    [InlineData("Dr. Jordan von Hammerspike III", "DI")]
    [InlineData(".Ada Lovelace", "AL")]
    [InlineData("Émile Zola", "ÉZ")]
    [InlineData("Сергей Есенин", "СЕ")]
    [InlineData("李 小龙", "")]
    [InlineData("محمد علي", "")]
    [InlineData("Αλέξανδρος Παπαδιαμάντης", "")]
    public void The_initials_follow_upstreams_display_name_path(string? name, string expected)
    {
        _fixture.Run(() => Assert.Equal(expected, PersonPictureInitials.FromDisplayName(name)));
    }

    [Fact]
    public void Only_the_first_twenty_five_words_are_considered()
    {
        _fixture.Run(() =>
        {
            // InitialsGenerator.cpp:190-211 stops adding tokens at the twenty-fifth. The 26th word is Z, so a port
            // that kept every word would answer AZ instead of AY - which is exactly the reading this pins.
            var names = "A0 B1 C2 D3 E4 F5 G6 H7 I8 J9 K0 L1 M2 N3 O4 P5 Q6 R7 S8 T9 U0 V1 W2 X3 Y4 Z5";
            Assert.Equal("AY", PersonPictureInitials.FromDisplayName(names));
        });
    }

    [Fact]
    public void The_display_name_reaches_the_initials_part_through_the_control()
    {
        _fixture.Run(() =>
        {
            var picture = Picture();
            picture.DisplayName = "Ada Lovelace";
            PixelHarness.Settle();

            var initials = Part(picture, "InitialsTextBlock") as TextBlock;
            Assert.Equal("AL", initials!.Text);
            Assert.Equal(FluentPersonPictureDisplayState.Initials, picture.DisplayState);
            Assert.Equal("AL", picture.TemplateSettings.ActualInitials);

            // The initials state is upstream's empty state (:28): the part keeps the control's font.
            Assert.Same(picture.FontFamily, initials.FontFamily);
        });
    }

    [Fact]
    public void An_explicit_Initials_value_overrides_the_name_and_keeps_its_case()
    {
        _fixture.Run(() =>
        {
            // PersonPicture.cpp:108-122 returns the Initials property verbatim; only the generated path upper-cases.
            var picture = Picture();
            picture.DisplayName = "Ada Lovelace";
            picture.Initials = "mIx";
            PixelHarness.Settle();

            Assert.Equal("mIx", ((TextBlock)Part(picture, "InitialsTextBlock")!).Text);
            Assert.Equal("mIx", picture.TemplateSettings.ActualInitials);
        });
    }

    [Fact]
    public void A_picture_beats_initials_and_a_group_beats_the_picture()
    {
        _fixture.Run(() =>
        {
            var picture = Picture();
            picture.DisplayName = "Ada Lovelace";
            picture.ProfilePicture = SolidPhoto();
            PixelHarness.Settle();

            Assert.Equal(FluentPersonPictureDisplayState.Photo, picture.DisplayState);
            Assert.IsType<ImageBrush>(Photo(picture).Fill);
            Assert.Same(picture.ProfilePicture, ((ImageBrush)Photo(picture).Fill!).ImageSource);

            // IsGroup is upstream's first branch (:136-183): the group picture wins over a set photograph.
            picture.IsGroup = true;
            PixelHarness.Settle();
            Assert.Equal(FluentPersonPictureDisplayState.Group, picture.DisplayState);
            Assert.Null(Photo(picture).Fill);
            Assert.Equal(GroupGlyph, ((TextBlock)Part(picture, "InitialsTextBlock")!).Text);
        });
    }

    [Fact]
    public void A_name_that_yields_no_initials_falls_to_the_placeholder()
    {
        _fixture.Run(() =>
        {
            var picture = Picture();
            picture.DisplayName = "李小龙";
            PixelHarness.Settle();

            Assert.Equal(FluentPersonPictureDisplayState.NoPhotoOrInitials, picture.DisplayState);
            Assert.Equal(PlaceholderGlyph, ((TextBlock)Part(picture, "InitialsTextBlock")!).Text);
        });
    }

    [Fact]
    public void The_two_symbol_states_swap_the_font_and_letting_go_restores_the_binding()
    {
        _fixture.Run(() =>
        {
            var picture = Picture();
            var initials = (TextBlock)Part(picture, "InitialsTextBlock")!;

            picture.IsGroup = true;
            PixelHarness.Settle();
            Assert.Equal("Segoe Fluent Icons", initials.FontFamily?.Source);

            // The load-bearing half: a targeted template trigger outranks the TemplateBinding on FontFamily, so
            // leaving the state has to let the binding reassert itself. A code write here would have needed
            // ClearValue, which detaches the binding and would leave the symbol font behind.
            picture.IsGroup = false;
            picture.DisplayName = "Ada";
            PixelHarness.Settle();
            Assert.Same(picture.FontFamily, initials.FontFamily);

            picture.DisplayName = "李";
            PixelHarness.Settle();
            Assert.Equal("Segoe Fluent Icons", initials.FontFamily?.Source);
        });
    }

    [Fact]
    public void The_badge_prefers_an_image_a_number_and_then_a_glyph()
    {
        _fixture.Run(() =>
        {
            // PersonPicture.cpp:185-216.
            var picture = Picture();
            var grid = (Grid)Part(picture, "BadgeGrid")!;
            var number = (TextBlock)Part(picture, "BadgeNumberTextBlock")!;
            var glyph = (FontIcon)Part(picture, "BadgeGlyphIcon")!;

            picture.BadgeGlyph = "\uE73E";
            PixelHarness.Settle();
            Assert.Equal(Visibility.Visible, grid.Visibility);
            Assert.Equal("\uE73E", glyph.Glyph);
            Assert.Equal(string.Empty, number.Text);

            picture.BadgeNumber = 12;
            PixelHarness.Settle();
            Assert.Equal("12", number.Text);
            Assert.Equal("\uE73E", glyph.Glyph);

            picture.BadgeImageSource = SolidPhoto();
            PixelHarness.Settle();
            var image = (Ellipse)Part(picture, "BadgingEllipse")!;
            Assert.Same(picture.BadgeImageSource, ((ImageBrush)image.Fill!).ImageSource);
            Assert.Equal(1, image.Opacity, 3);

            // Upstream's own quirk: the image path never clears the number or the glyph, so a badge that had a
            // number keeps drawing it over the photograph. Reproduced so a future "cleanup" is a visible diff.
            Assert.Equal("12", number.Text);
        });
    }

    [Theory]
    [InlineData(1, Visibility.Visible, "1")]
    [InlineData(99, Visibility.Visible, "99")]
    [InlineData(100, Visibility.Visible, "99+")]
    [InlineData(0, Visibility.Collapsed, "")]
    [InlineData(-4, Visibility.Collapsed, "")]
    public void A_number_badge_caps_at_99_and_a_nonpositive_number_has_no_badge(int number, Visibility expected, string text)
    {
        _fixture.Run(() =>
        {
            var picture = Picture();
            picture.BadgeNumber = number;
            PixelHarness.Settle();

            Assert.Equal(expected, ((Grid)Part(picture, "BadgeGrid")!).Visibility);
            Assert.Equal(text, ((TextBlock)Part(picture, "BadgeNumberTextBlock")!).Text);
        });
    }

    [Fact]
    public void Clearing_the_badge_puts_the_image_layer_and_the_texts_back()
    {
        _fixture.Run(() =>
        {
            var picture = Picture();
            picture.BadgeNumber = 7;
            picture.BadgeImageSource = SolidPhoto();
            PixelHarness.Settle();

            picture.BadgeImageSource = null;
            picture.BadgeNumber = 0;
            PixelHarness.Settle();

            var image = (Ellipse)Part(picture, "BadgingEllipse")!;
            Assert.Equal(Visibility.Collapsed, ((Grid)Part(picture, "BadgeGrid")!).Visibility);
            Assert.Null(image.Fill);
            Assert.Equal(0, image.Opacity, 3);
            Assert.Equal(string.Empty, ((TextBlock)Part(picture, "BadgeNumberTextBlock")!).Text);
        });
    }

    [Fact]
    public void The_picture_is_squared_and_the_two_fonts_are_its_42_and_60_percent()
    {
        _fixture.Run(() =>
        {
            // PersonPicture.cpp:563-617. A 200x120 control becomes 120x120; 42% of the square sizes the initials,
            // half the square sizes the badge plate, and 60% of the plate sizes both badge glyphs.
            var picture = Picture(width: 200, height: 120);
            Assert.Equal(120, picture.Width, 1);
            Assert.Equal(120, picture.Height, 1);

            var initials = (TextBlock)Part(picture, "InitialsTextBlock")!;
            Assert.Equal(120 * 0.42, initials.FontSize, 2);

            var plate = (Ellipse)Part(picture, "BadgingBackgroundEllipse")!;
            Assert.Equal(60, plate.Width, 1);
            Assert.Equal(60, plate.Height, 1);

            var badgeFont = 60 * 0.6;
            Assert.Equal(badgeFont, ((TextBlock)Part(picture, "BadgeNumberTextBlock")!).FontSize, 2);
            Assert.Equal(badgeFont, ((FontIcon)Part(picture, "BadgeGlyphIcon")!).FontSize, 2);

            // A later resize re-runs the same arithmetic: 96% -> 84%.
            picture.Width = 200;
            picture.Height = 200;
            PixelHarness.Settle();
            Assert.Equal(84, initials.FontSize, 2);
            Assert.Equal(100, plate.Width, 1);
        });
    }

    [Fact]
    public void The_template_settings_brush_is_repointed_rather_than_rebuilt()
    {
        _fixture.Run(() =>
        {
            var picture = Picture();
            var first = SolidPhoto();

            picture.ProfilePicture = first;
            PixelHarness.Settle();
            var brush = picture.TemplateSettings.ActualImageBrush;
            Assert.NotNull(brush);
            Assert.Same(first, brush!.ImageSource);

            // A new photograph has to reach the same brush instance: the template writes that instance onto the
            // ellipse, so replacing the brush in TemplateSettings would leave the ellipse holding the old image.
            var second = SolidPhoto(Color.FromRgb(0xAB, 0x12, 0x34));
            picture.ProfilePicture = second;
            PixelHarness.Settle();
            Assert.Same(brush, picture.TemplateSettings.ActualImageBrush);
            Assert.Same(second, brush.ImageSource);
            Assert.Same(brush, Photo(picture).Fill);

            // Clearing the picture drops the brush from the settings but does not destroy it.
            picture.ProfilePicture = null;
            PixelHarness.Settle();
            Assert.Null(picture.TemplateSettings.ActualImageBrush);
            Assert.Null(Photo(picture).Fill);
        });
    }

    [Theory]
    [InlineData("", 0, "", "Person")]
    [InlineData("Ada Lovelace", 0, "", "Ada Lovelace")]
    [InlineData("Ada Lovelace", 1, "", "Ada Lovelace, 1 item")]
    [InlineData("Ada Lovelace", 3, "", "Ada Lovelace, 3 items")]
    [InlineData("Ada Lovelace", 3, "messages", "Ada Lovelace, 3 messages")]
    [InlineData("Ada Lovelace", 0, "badge", "Ada Lovelace, badge")]
    public void The_automation_name_is_the_row_upstream_builds(string name, int number, string badgeText, string expected)
    {
        _fixture.Run(() =>
        {
            // PersonPicture.cpp:293-366, minus the localized table: this library carries no string catalog, so the
            // en-US rows are literals (audit §6). A badge text overrides "items" but only when a badge exists.
            var picture = Picture();
            picture.DisplayName = name;
            picture.BadgeNumber = number;
            picture.BadgeText = badgeText;
            if (number == 0 && badgeText.Length > 0)
            {
                picture.BadgeGlyph = "\uE73E";
            }

            Assert.Equal(expected, AutomationProperties.GetName(picture));
        });
    }

    [Fact]
    public void A_group_and_a_badge_glyph_reach_the_automation_name()
    {
        _fixture.Run(() =>
        {
            var picture = Picture();
            picture.IsGroup = true;
            Assert.Equal("Group", AutomationProperties.GetName(picture));

            picture.BadgeGlyph = "\uE73E";
            Assert.Equal("Group, icon", AutomationProperties.GetName(picture));

            picture.BadgeText = "members";
            Assert.Equal("Group, members", AutomationProperties.GetName(picture));
        });
    }

    [Fact]
    public void The_contact_property_is_absent_and_PreferSmallImage_is_inert()
    {
        _fixture.Run(() =>
        {
            // The one upstream feature this port cannot carry: no Contact type exists in this runtime, and the
            // library also targets net10.0, where Windows.ApplicationModel.Contacts does not exist at all.
            Assert.Null(typeof(FluentPersonPicture).GetProperty("Contact"));

            var picture = Picture();
            var before = picture.DisplayState;
            picture.PreferSmallImage = true;
            Assert.True(picture.PreferSmallImage);
            Assert.Equal(before, picture.DisplayState);
        });
    }

    [Fact]
    public void The_photo_paints_inside_the_circle()
    {
        _fixture.Run(() =>
        {
            // The measurement this suite had never taken: Ellipse.Fill with an ImageBrush. An 8x8 opaque green
            // photograph stretched UniformToFill over the 96x96 circle printed 6956 of 9216 pixels as #12AB34;
            // the rest is the four corners a circle cannot cover plus a bilinear fringe. The floor sits under
            // that reading and far above zero, and the second leg is the falsifier - the same colour counted on
            // a control with no photograph must be nothing, so the ink above belongs to the picture layer.
            var withPhoto = Picture(mount: false);
            withPhoto.ProfilePicture = SolidPhoto();
            var photo = PixelHarness.Render(withPhoto, 96, 96);

            var withoutPhoto = Picture(mount: false);
            withoutPhoto.DisplayName = "Ada Lovelace";
            var none = PixelHarness.Render(withoutPhoto, 96, 96);

            Assert.True(photo.Count(PhotoGreen) > 6000,
                $"the photograph printed {photo.Count(PhotoGreen)} green pixels of {96 * 96}: {photo.Top(6)}");
            Assert.Equal(FluentPersonPictureDisplayState.Initials, withoutPhoto.DisplayState);
            Assert.Equal(0, none.Count(PhotoGreen));
        });
    }

    /// <summary>A mounted control with its template realized.</summary>
    private static FluentPersonPicture Picture(double width = 96, double height = 96, bool mount = true)
    {
        var picture = new FluentPersonPicture();
        if (mount)
        {
            PixelHarness.Build(picture, (int)width, (int)height);
            PixelHarness.Settle();
        }

        return picture;
    }

    private static Ellipse Ring(FluentPersonPicture picture) => (Ellipse)Part(picture, "BackgroundEllipse")!;

    private static Ellipse Photo(FluentPersonPicture picture) => (Ellipse)Part(picture, "PersonPictureEllipse")!;

    private static FrameworkElement? Part(FrameworkElement root, string name) => PixelHarness.Named(root, name);

    private static object? Resource(string key) => Application.Current?.TryFindResource(key);

    /// <summary>An opaque one-colour image, built from pixels so no decoder or file is involved.</summary>
    private static BitmapImage SolidPhoto(Color? colour = null)
    {
        var (r, g, b) = colour is { } c ? (c.R, c.G, c.B) : (PhotoGreen.R, PhotoGreen.G, PhotoGreen.B);
        var pixels = new byte[8 * 8 * 4];
        for (var index = 0; index < pixels.Length; index += 4)
        {
            pixels[index] = b;
            pixels[index + 1] = g;
            pixels[index + 2] = r;
            pixels[index + 3] = 0xFF;
        }

        return BitmapImage.FromPixels(pixels, 8, 8);
    }
}
