using System.Globalization;
using Jalium.UI;
using Jalium.UI.Automation;
using Jalium.UI.Controls;
using Jalium.UI.Media;
using Jalium.UI.Shapes;

namespace FluentJalium.Controls;

/// <summary>
/// Which of the four pictures a person picture is currently showing. Upstream has no such property: the four
/// <c>CommonStates</c> are walked from <c>UpdateIfReady</c> (<c>PersonPicture.cpp:136-183</c>) and the template's
/// state setters do the rest. This runtime has no <c>VisualStateManager</c>, so the decision is published and a
/// template trigger reads it.
/// </summary>
public enum FluentPersonPictureDisplayState
{
    /// <summary>A profile picture is available and shown in the circle.</summary>
    Photo,

    /// <summary>No picture, but a name produced initials.</summary>
    Initials,

    /// <summary>Neither a picture nor initials: the placeholder glyph.</summary>
    NoPhotoOrInitials,

    /// <summary><c>IsGroup</c> is set: the group glyph, regardless of picture or initials.</summary>
    Group,
}

/// <summary>
/// WinUI's <c>PersonPicture</c>: a circular avatar showing a profile picture, initials, or a placeholder glyph,
/// with an optional badge in its top-right corner.
/// </summary>
/// <remarks>
/// <para>
/// An own type because the runtime has nothing to retemplate: no <c>PersonPicture</c> exists in Jalium.UI 26.11.0
/// (spike/ControlCensus, repeated in docs/astra/audits/gap-inventory.md). Upstream authority is
/// <c>controls/dev/PersonPicture/</c> at the pinned commit: <c>PersonPicture.xaml</c> (blob
/// <c>1bd0a1c6f84ab4565c2b2c8fd10ba092e4ebb98c</c>), <c>PersonPicture_themeresources.xaml</c> (blob
/// <c>228efb45b2e22ae1d482304ecf9b2a6af1496011</c>) and <c>PersonPicture.cpp</c> (blob
/// <c>fa62c1631427dec8bd0c3e92b9bb4e9fac9fd067</c>).
/// </para>
/// <para>
/// The four <c>CommonStates</c> and three <c>BadgeStates</c> become properties and code, not a state machine. The
/// initials text and the photo ellipse are written directly, because both decisions depend on values (the generated
/// initials, the effective image source) that no binding in the template can compute. The one property the template
/// does read is <see cref="DisplayState"/>: its triggers swap the initials part to the symbol font for the group and
/// placeholder states, which is exactly what upstream's two setters do - and doing it with a trigger rather than a
/// code write lets the TemplateBinding on <c>FontFamily</c> reassert itself when the state leaves.
/// </para>
/// <para>
/// One upstream feature is absent by necessity. <c>PersonPicture.idl</c> declares a <c>Contact</c> property and the
/// C++ loads that contact's display name and profile picture asynchronously
/// (<c>PersonPicture.cpp:409-503</c>). The runtime has no <c>Windows.ApplicationModel.Contacts.Contact</c> type and
/// this library targets <c>net10.0</c> as well as <c>net10.0-windows</c>, so there is no property to declare.
/// <see cref="PreferSmallImage"/> stays as upstream declares it but has nothing to prefer; a host sets
/// <see cref="ProfilePicture"/> and <see cref="DisplayName"/> directly. See docs/astra/audits/person-picture.md.
/// </para>
/// <para>
/// This control is not a <c>Control</c> subclass that draws its own chrome: the picture is an <see cref="Ellipse"/>
/// with a TemplateBinding to <see cref="Control.Background"/> and the photo is the same ellipse shape carrying an
/// <see cref="ImageBrush"/>. Both are template parts, so a host can restyle the circle without touching the logic.
/// </para>
/// </remarks>
public class FluentPersonPicture : Control
{
    private const string DefaultStyleResourceKey = "DefaultPersonPictureStyle";

    private const string BackgroundEllipsePartName = "BackgroundEllipse";
    private const string InitialsTextPartName = "InitialsTextBlock";
    private const string PhotoEllipsePartName = "PersonPictureEllipse";
    private const string BadgeGridPartName = "BadgeGrid";
    private const string BadgeBackgroundEllipsePartName = "BadgingBackgroundEllipse";
    private const string BadgeImageEllipsePartName = "BadgingEllipse";
    private const string BadgeNumberTextPartName = "BadgeNumberTextBlock";
    private const string BadgeGlyphPartName = "BadgeGlyphIcon";

    /// <summary>Upstream's group glyph, <c>PersonPicture.xaml:41</c>.</summary>
    private const string GroupGlyph = "\uE716";

    /// <summary>Upstream's no-name glyph, <c>PersonPicture.xaml:33</c>.</summary>
    private const string NoPhotoGlyph = "\uE77B";

    /// <summary>Identifies the <see cref="BadgeGlyph"/> dependency property.</summary>
    public static readonly DependencyProperty BadgeGlyphProperty = DependencyProperty.Register(
        nameof(BadgeGlyph), typeof(string), typeof(FluentPersonPicture),
        new PropertyMetadata(string.Empty, OnBadgeChanged));

    /// <summary>Identifies the <see cref="BadgeImageSource"/> dependency property.</summary>
    public static readonly DependencyProperty BadgeImageSourceProperty = DependencyProperty.Register(
        nameof(BadgeImageSource), typeof(ImageSource), typeof(FluentPersonPicture),
        new PropertyMetadata(null, OnBadgeChanged));

    /// <summary>Identifies the <see cref="BadgeNumber"/> dependency property.</summary>
    public static readonly DependencyProperty BadgeNumberProperty = DependencyProperty.Register(
        nameof(BadgeNumber), typeof(int), typeof(FluentPersonPicture),
        new PropertyMetadata(0, OnBadgeChanged));

    /// <summary>Identifies the <see cref="BadgeText"/> dependency property.</summary>
    public static readonly DependencyProperty BadgeTextProperty = DependencyProperty.Register(
        nameof(BadgeText), typeof(string), typeof(FluentPersonPicture),
        new PropertyMetadata(string.Empty, OnBadgeTextChanged));

    /// <summary>Identifies the <see cref="DisplayName"/> dependency property.</summary>
    public static readonly DependencyProperty DisplayNameProperty = DependencyProperty.Register(
        nameof(DisplayName), typeof(string), typeof(FluentPersonPicture),
        new PropertyMetadata(string.Empty, OnDisplayNameChanged));

    /// <summary>Identifies the <see cref="Initials"/> dependency property.</summary>
    public static readonly DependencyProperty InitialsProperty = DependencyProperty.Register(
        nameof(Initials), typeof(string), typeof(FluentPersonPicture),
        new PropertyMetadata(string.Empty, OnDisplayChanged));

    /// <summary>Identifies the <see cref="IsGroup"/> dependency property.</summary>
    public static readonly DependencyProperty IsGroupProperty = DependencyProperty.Register(
        nameof(IsGroup), typeof(bool), typeof(FluentPersonPicture),
        new PropertyMetadata(false, OnDisplayChanged));

    /// <summary>Identifies the <see cref="PreferSmallImage"/> dependency property.</summary>
    public static readonly DependencyProperty PreferSmallImageProperty = DependencyProperty.Register(
        nameof(PreferSmallImage), typeof(bool), typeof(FluentPersonPicture),
        new PropertyMetadata(false));

    /// <summary>Identifies the <see cref="ProfilePicture"/> dependency property.</summary>
    public static readonly DependencyProperty ProfilePictureProperty = DependencyProperty.Register(
        nameof(ProfilePicture), typeof(ImageSource), typeof(FluentPersonPicture),
        new PropertyMetadata(null, OnDisplayChanged));

    /// <summary>Identifies the <see cref="DisplayState"/> dependency property.</summary>
    /// <remarks>
    /// A writable property with a private setter rather than a read-only key: this runtime's
    /// <c>DependencyPropertyKey</c> hands back the property but the trigger needs a plain property to read, and
    /// nothing outside this type can assign it.
    /// </remarks>
    public static readonly DependencyProperty DisplayStateProperty = DependencyProperty.Register(
        nameof(DisplayState), typeof(FluentPersonPictureDisplayState), typeof(FluentPersonPicture),
        new PropertyMetadata(FluentPersonPictureDisplayState.NoPhotoOrInitials));

    private TextBlock? _initialsText;
    private Ellipse? _photoEllipse;
    private Ellipse? _backgroundEllipse;
    private Grid? _badgeGrid;
    private Ellipse? _badgeBackgroundEllipse;
    private Ellipse? _badgeImageEllipse;
    private TextBlock? _badgeNumberText;
    private FontIcon? _badgeGlyphIcon;
    private ImageBrush? _badgeImageBrush;
    private string _displayNameInitials = string.Empty;
    private Style? _appliedDefaultStyle;

    static FluentPersonPicture()
    {
        // Upstream's template binds the ring's StrokeThickness to BorderThickness (PersonPicture.xaml:65), which is a
        // Thickness-to-double binding this runtime rejects in silence. The template writes the literal instead, and
        // this callback keeps a host's BorderThickness reaching the ring's single number.
        BorderThicknessProperty.OverrideMetadata(
            typeof(FluentPersonPicture),
            new PropertyMetadata(static (sender, _) => ((FluentPersonPicture)sender).ApplyBorderThickness()));
    }

    /// <summary>Creates a person picture and applies its named style when one is available.</summary>
    public FluentPersonPicture()
    {
        TemplateSettings = new FluentPersonPictureTemplateSettings();
        ApplyDefaultStyle();
        Loaded += (_, _) =>
        {
            ApplyDefaultStyle();
            UpdateIfReady();
        };
        SizeChanged += OnSizeChanged;
    }

    /// <summary>Gets the initials and image brush this control computed for its template.</summary>
    public FluentPersonPictureTemplateSettings TemplateSettings { get; }

    /// <summary>Gets or sets the badge glyph. A number or an image badge takes precedence, as upstream's does.</summary>
    public string BadgeGlyph
    {
        get => (string)GetValue(BadgeGlyphProperty)!;
        set => SetValue(BadgeGlyphProperty, value);
    }

    /// <summary>Gets or sets the image shown inside the badge circle.</summary>
    public ImageSource? BadgeImageSource
    {
        get => (ImageSource?)GetValue(BadgeImageSourceProperty);
        set => SetValue(BadgeImageSourceProperty, value);
    }

    /// <summary>Gets or sets the number shown in the badge. <c>0</c> means no badge; over <c>99</c> reads <c>99+</c>.</summary>
    public int BadgeNumber
    {
        get => (int)GetValue(BadgeNumberProperty)!;
        set => SetValue(BadgeNumberProperty, value);
    }

    /// <summary>Gets or sets the word the automation name uses for a numbered badge, replacing "items".</summary>
    public string BadgeText
    {
        get => (string)GetValue(BadgeTextProperty)!;
        set => SetValue(BadgeTextProperty, value);
    }

    /// <summary>Gets or sets the name initials are generated from when <see cref="Initials"/> is empty.</summary>
    public string DisplayName
    {
        get => (string)GetValue(DisplayNameProperty)!;
        set => SetValue(DisplayNameProperty, value);
    }

    /// <summary>Gets or sets initials that override anything generated from <see cref="DisplayName"/>.</summary>
    public string Initials
    {
        get => (string)GetValue(InitialsProperty)!;
        set => SetValue(InitialsProperty, value);
    }

    /// <summary>Gets or sets whether the picture represents a group, which replaces initials with the group glyph.</summary>
    public bool IsGroup
    {
        get => (bool)GetValue(IsGroupProperty)!;
        set => SetValue(IsGroupProperty, value);
    }

    /// <summary>
    /// Gets or sets upstream's small-image preference. It is inert here: the preference selects among a
    /// <c>Contact</c>'s four picture sizes, and this layer has no <c>Contact</c>.
    /// </summary>
    public bool PreferSmallImage
    {
        get => (bool)GetValue(PreferSmallImageProperty)!;
        set => SetValue(PreferSmallImageProperty, value);
    }

    /// <summary>Gets or sets the profile picture shown in the circle.</summary>
    public ImageSource? ProfilePicture
    {
        get => (ImageSource?)GetValue(ProfilePictureProperty);
        set => SetValue(ProfilePictureProperty, value);
    }

    /// <summary>Which of the four pictures is showing. The template's font trigger reads this.</summary>
    public FluentPersonPictureDisplayState DisplayState
    {
        get => (FluentPersonPictureDisplayState)GetValue(DisplayStateProperty)!;
        private set => SetValue(DisplayStateProperty, value);
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _backgroundEllipse = GetTemplateChild(BackgroundEllipsePartName) as Ellipse;
        _initialsText = GetTemplateChild(InitialsTextPartName) as TextBlock;
        _photoEllipse = GetTemplateChild(PhotoEllipsePartName) as Ellipse;
        _badgeGrid = GetTemplateChild(BadgeGridPartName) as Grid;
        _badgeBackgroundEllipse = GetTemplateChild(BadgeBackgroundEllipsePartName) as Ellipse;
        _badgeImageEllipse = GetTemplateChild(BadgeImageEllipsePartName) as Ellipse;
        _badgeNumberText = GetTemplateChild(BadgeNumberTextPartName) as TextBlock;
        _badgeGlyphIcon = GetTemplateChild(BadgeGlyphPartName) as FontIcon;

        ApplyBorderThickness();
        UpdateBadge();
        UpdateIfReady();

        // A template applied to an already-measured control gets no SizeChanged, and the badge circles then keep
        // whatever stretch the grid gave them. Upstream has the same gap; correcting it costs one call.
        if (ActualWidth > 0 && ActualHeight > 0)
        {
            ApplyMetrics(Math.Min(ActualWidth, ActualHeight), Math.Min(ActualWidth, ActualHeight));
        }
    }

    private static void OnBadgeChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args) =>
        ((FluentPersonPicture)sender).UpdateBadge();

    private static void OnBadgeTextChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args) =>
        ((FluentPersonPicture)sender).UpdateAutomationName();

    private static void OnDisplayNameChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args) =>
        ((FluentPersonPicture)sender).OnDisplayNameChanged();

    private static void OnDisplayChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args) =>
        ((FluentPersonPicture)sender).UpdateIfReady();

    private void OnDisplayNameChanged()
    {
        // Upstream recomputes once, in the property callback (PersonPicture.cpp:536-541); GetInitials reads the
        // cached value rather than the name.
        _displayNameInitials = PersonPictureInitials.FromDisplayName(DisplayName);
        UpdateIfReady();
    }

    /// <summary><c>GetInitials</c> (<c>PersonPicture.cpp:108-122</c>), without the contact fallback.</summary>
    private string GetInitials() =>
        !string.IsNullOrEmpty(Initials) ? Initials : _displayNameInitials;

    /// <summary><c>UpdateIfReady</c> (<c>PersonPicture.cpp:136-183</c>).</summary>
    private void UpdateIfReady()
    {
        var initials = GetInitials();
        var image = ProfilePicture;

        TemplateSettings.ActualInitials = initials;
        if (image is not null)
        {
            var brush = TemplateSettings.ActualImageBrush;
            if (brush is null)
            {
                brush = new ImageBrush { Stretch = Stretch.UniformToFill };
                TemplateSettings.ActualImageBrush = brush;
            }

            brush.ImageSource = image;
        }
        else
        {
            TemplateSettings.ActualImageBrush = null;
        }

        var state = IsGroup
            ? FluentPersonPictureDisplayState.Group
            : image is not null
                ? FluentPersonPictureDisplayState.Photo
                : initials.Length > 0
                    ? FluentPersonPictureDisplayState.Initials
                    : FluentPersonPictureDisplayState.NoPhotoOrInitials;
        DisplayState = state;

        if (_initialsText is not null)
        {
            _initialsText.Text = state switch
            {
                FluentPersonPictureDisplayState.Group => GroupGlyph,
                FluentPersonPictureDisplayState.NoPhotoOrInitials => NoPhotoGlyph,
                _ => initials,
            };
        }

        if (_photoEllipse is not null)
        {
            _photoEllipse.Fill = state == FluentPersonPictureDisplayState.Photo
                ? TemplateSettings.ActualImageBrush
                : null;
        }

        UpdateAutomationName();
    }

    /// <summary><c>UpdateBadge</c> (<c>PersonPicture.cpp:185-216</c>): image &gt; number &gt; glyph &gt; nothing.</summary>
    private void UpdateBadge()
    {
        if (BadgeImageSource is not null)
        {
            ShowBadgeImage(BadgeImageSource);
        }
        else if (BadgeNumber != 0)
        {
            ShowBadgeNumber(BadgeNumber);
        }
        else if (!string.IsNullOrEmpty(BadgeGlyph))
        {
            ShowBadgeGlyph(BadgeGlyph);
        }
        else
        {
            ShowNoBadge();
        }

        UpdateAutomationName();
    }

    private void ShowNoBadge()
    {
        HideBadgeImage();
        if (_badgeGrid is not null)
        {
            _badgeGrid.Visibility = Visibility.Collapsed;
        }

        if (_badgeNumberText is not null)
        {
            _badgeNumberText.Text = string.Empty;
        }

        if (_badgeGlyphIcon is not null)
        {
            _badgeGlyphIcon.Glyph = string.Empty;
        }
    }

    /// <summary><c>UpdateBadgeNumber</c> (<c>PersonPicture.cpp:218-245</c>).</summary>
    private void ShowBadgeNumber(int number)
    {
        if (number <= 0)
        {
            // Upstream routes a negative number through this method's own guard (the != 0 branch accepts it) and
            // lands on NoBadge with the text cleared.
            ShowNoBadge();
            return;
        }

        HideBadgeImage();
        if (_badgeGrid is not null)
        {
            _badgeGrid.Visibility = Visibility.Visible;
        }

        if (_badgeNumberText is not null)
        {
            _badgeNumberText.Text = number <= 99 ? number.ToString(CultureInfo.InvariantCulture) : "99+";
        }
    }

    /// <summary><c>UpdateBadgeGlyph</c> (<c>PersonPicture.cpp:247-267</c>).</summary>
    private void ShowBadgeGlyph(string glyph)
    {
        if (string.IsNullOrEmpty(glyph))
        {
            ShowNoBadge();
            return;
        }

        HideBadgeImage();
        if (_badgeGrid is not null)
        {
            _badgeGrid.Visibility = Visibility.Visible;
        }

        if (_badgeGlyphIcon is not null)
        {
            _badgeGlyphIcon.Glyph = glyph;
        }
    }

    /// <summary><c>UpdateBadgeImageSource</c> (<c>PersonPicture.cpp:269-291</c>).</summary>
    private void ShowBadgeImage(ImageSource source)
    {
        _badgeImageBrush ??= new ImageBrush { Stretch = Stretch.UniformToFill };
        _badgeImageBrush.ImageSource = source;

        if (_badgeGrid is not null)
        {
            _badgeGrid.Visibility = Visibility.Visible;
        }

        if (_badgeImageEllipse is not null)
        {
            // The state sets Opacity to PersonPictureEllipseBadgeImageSourceStrokeOpacity, which is 1 in all three
            // upstream dictionaries; the template authors 0 so the image layer stays out of every other state.
            _badgeImageEllipse.Fill = _badgeImageBrush;
            _badgeImageEllipse.Opacity = 1;
        }

        // Upstream does not clear the number or glyph here. A badge that was numbered and later gains an image keeps
        // the old text drawn above the image; that is the shipped behaviour and it is reproduced, not fixed.
    }

    /// <summary>Reverts the badge image layer, which is what leaving upstream's BadgeWithImageSource state does.</summary>
    private void HideBadgeImage()
    {
        if (_badgeImageEllipse is null)
        {
            return;
        }

        _badgeImageEllipse.Fill = null;
        _badgeImageEllipse.Opacity = 0;
    }

    /// <summary><c>OnSizeChanged</c> (<c>PersonPicture.cpp:563-617</c>).</summary>
    private void OnSizeChanged(object? sender, SizeChangedEventArgs args)
    {
        bool widthChanged = args.NewSize.Width != args.PreviousSize.Width;
        bool heightChanged = args.NewSize.Height != args.PreviousSize.Height;

        double square;
        if (widthChanged && heightChanged)
        {
            square = Math.Min(args.NewSize.Width, args.NewSize.Height);
        }
        else if (widthChanged)
        {
            square = args.NewSize.Width;
        }
        else if (heightChanged)
        {
            square = args.NewSize.Height;
        }
        else
        {
            return;
        }

        ApplyMetrics(square, Math.Min(args.NewSize.Width, args.NewSize.Height));
    }

    /// <summary>
    /// The circle and the two font sizes. <paramref name="squareSize"/> is what the control is forced to, and
    /// <paramref name="badgeSize"/> is the badge plate's basis - upstream reads the event's own two dimensions for the
    /// plate, and the squared value for the initials, so the two are passed separately rather than recomputed.
    /// </summary>
    private void ApplyMetrics(double squareSize, double badgeSize)
    {
        Height = squareSize;
        Width = squareSize;

        if (_initialsText is not null)
        {
            // Design guidance: 42% of the container, floored at 1 because a smaller font size is invalid.
            _initialsText.FontSize = Math.Max(1, Width * 0.42);
        }

        if (badgeSize <= 0)
        {
            return;
        }

        var plate = badgeSize * 0.5;
        if (_badgeImageEllipse is not null)
        {
            _badgeImageEllipse.Width = plate;
            _badgeImageEllipse.Height = plate;
        }

        if (_badgeBackgroundEllipse is not null)
        {
            _badgeBackgroundEllipse.Width = plate;
            _badgeBackgroundEllipse.Height = plate;
        }

        var badgeFont = Math.Max(1, plate * 0.6);
        if (_badgeNumberText is not null)
        {
            _badgeNumberText.FontSize = badgeFont;
        }

        if (_badgeGlyphIcon is not null)
        {
            _badgeGlyphIcon.FontSize = badgeFont;
        }
    }

    /// <summary>
    /// <c>UpdateAutomationName</c> (<c>PersonPicture.cpp:293-366</c>). Upstream builds the name from the localized
    /// resource table; this library carries none, so the en-US strings are written here and the localization gap is
    /// recorded in the audit document. The one non-English decision upstream makes - the plural bucket for the
    /// number of items - collapses here because every en-US bucket is the same "items".
    /// </summary>
    private void UpdateAutomationName()
    {
        string name;
        if (IsGroup)
        {
            name = "Group";
        }
        else if (!string.IsNullOrEmpty(DisplayName))
        {
            name = DisplayName;
        }
        else if (!string.IsNullOrEmpty(Initials))
        {
            name = Initials;
        }
        else
        {
            name = "Person";
        }

        if (BadgeNumber > 0)
        {
            name = string.IsNullOrEmpty(BadgeText)
                ? $"{name}, {BadgeNumber} {(BadgeNumber == 1 ? "item" : "items")}"
                : $"{name}, {BadgeNumber} {BadgeText}";
        }
        else if (!string.IsNullOrEmpty(BadgeGlyph) || BadgeImageSource is not null)
        {
            name = string.IsNullOrEmpty(BadgeText) ? $"{name}, icon" : $"{name}, {BadgeText}";
        }

        AutomationProperties.SetName(this, name);
    }

    private void ApplyBorderThickness()
    {
        if (_backgroundEllipse is not null)
        {
            // A stroke has one number and a border has four; upstream's binding would hand the Thickness over and let
            // the framework convert it. There is no conversion, so the uniform case uses Left - the only one the
            // style can express.
            _backgroundEllipse.StrokeThickness = BorderThickness.Left;
        }
    }

    private void ApplyDefaultStyle()
    {
        if ((Style is not null || _appliedDefaultStyle is not null) &&
            !ReferenceEquals(Style, _appliedDefaultStyle))
        {
            return;
        }

        if (_appliedDefaultStyle is null &&
            !ReferenceEquals(ReadLocalValue(StyleProperty), DependencyProperty.UnsetValue))
        {
            return;
        }

        if (TryFindResource(DefaultStyleResourceKey) is not Style style)
        {
            return;
        }

        _appliedDefaultStyle = style;
        SetCurrentValue(StyleProperty, style);
    }
}
