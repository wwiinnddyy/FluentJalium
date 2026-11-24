using System.Reflection;
using FluentJalium.Gallery;
using FluentJalium.Localization;
using FluentJalium.Tests.Pixel;
using FluentJalium.Themes;
using Jalium.UI;
using Jalium.UI.Controls;
using Jalium.UI.Input;
using Jalium.UI.Media;
using Xunit;

namespace FluentJalium.Tests;

[Collection(AstraThemeRuntimeCollection.Name)]
public sealed class AstraCalendarColorPickerTests : IDisposable
{
    private static readonly Color AccentSentinel = Color.FromRgb(0x00, 0xFF, 0x80);

    private readonly AstraThemeRuntimeFixture _fixture;

    public AstraCalendarColorPickerTests(AstraThemeRuntimeFixture fixture)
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
            FluentThemeManager.OverrideBrush("AccentFillColorDefaultBrush", null);
            FluentThemeManager.ApplyTheme(FluentThemeVariant.Light);
        });
    }

    [Theory]
    [InlineData("CalendarViewBackground", "ControlFillColorInputActiveBrush")]
    [InlineData("CalendarViewBorderBrush", "ControlStrokeColorDefaultBrush")]
    [InlineData("CalendarViewFocusBorderBrush", "AccentFillColorDefaultBrush")]
    [InlineData("CalendarViewForeground", "TextFillColorPrimaryBrush")]
    [InlineData("CalendarViewCalendarItemForeground", "TextFillColorPrimaryBrush")]
    [InlineData("CalendarViewNavigationButtonBackground", "SubtleFillColorTransparentBrush")]
    [InlineData("CalendarViewHeaderNavigationButtonForeground", "TextFillColorPrimaryBrush")]
    public void Calendar_rows_forward_the_palette_instances(string row, string token)
    {
        _fixture.Run(() => Assert.Same(FluentThemeManager.GetBrush(token), Resource(row)));
    }

    [Theory]
    [InlineData("CalendarViewCalendarItemBackground")]
    [InlineData("CalendarViewNavigationButtonBackgroundPressed")]
    [InlineData("CalendarViewSelectedPressedBorderBrush")]
    [InlineData("CalendarViewSelectedDisabledForeground")]
    [InlineData("CalendarViewDisabledForeground")]
    [InlineData("ColorPickerSliderThumbBackground")]
    [InlineData("ColorPickerBorderBrush")]
    public void Rows_without_a_safe_native_consumer_stay_unpublished(string key)
    {
        _fixture.Run(() => Assert.Null(Application.Current!.TryFindResource(key)));
    }

    [Fact]
    public void The_native_calendar_takes_property_and_keyed_style_setters_without_a_template()
    {
        _fixture.Run(() =>
        {
            var calendar = new Calendar();
            PixelHarness.Build(calendar, 242, 270);

            Assert.Multiple(
                () => Assert.Null(calendar.Template),
                () => Assert.Same(Resource("CalendarViewBackground"), calendar.Background),
                () => Assert.Same(Resource("CalendarViewForeground"), calendar.Foreground),
                () => Assert.Same(Resource("CalendarViewBorderBrush"), calendar.BorderBrush),
                () => Assert.Equal(new Thickness(1), calendar.BorderThickness),
                () => Assert.Equal(new Thickness(8), calendar.Padding),
                () => Assert.Equal(4d, calendar.CornerRadius.TopLeft),
                () => Assert.Same(FluentThemeManager.GetStyle("AstraCalendarItemSurfaceStyle"), calendar.CalendarItemStyle),
                () => Assert.Same(FluentThemeManager.GetStyle("AstraCalendarButtonSurfaceStyle"), calendar.CalendarButtonStyle),
                () => Assert.Same(FluentThemeManager.GetStyle("AstraCalendarDayButtonSurfaceStyle"), calendar.CalendarDayButtonStyle));

            var itemSetters = calendar.CalendarItemStyle!.Setters.Cast<object>().OfType<Setter>().ToArray();
            Assert.DoesNotContain(itemSetters, setter => setter.Property == Control.BackgroundProperty);
        });
    }

    [Fact]
    public void The_native_color_picker_takes_a_property_only_style()
    {
        _fixture.Run(() =>
        {
            var picker = new ColorPicker();
            PixelHarness.Build(picker, 224, 328);

            Assert.Multiple(
                () => Assert.Null(picker.Template),
                () => Assert.Same(FluentThemeManager.GetBrush("ControlFillColorInputActiveBrush"), picker.Background),
                () => Assert.Same(FluentThemeManager.GetBrush("TextFillColorPrimaryBrush"), picker.Foreground),
                () => Assert.Same(FluentThemeManager.GetBrush("ControlStrokeColorDefaultBrush"), picker.BorderBrush),
                () => Assert.Equal(new Thickness(1), picker.BorderThickness),
                () => Assert.Equal(new Thickness(12), picker.Padding),
                () => Assert.Equal(4d, picker.CornerRadius.TopLeft));
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void The_calendar_face_lands_in_pixels_for_normal_and_disabled(bool disabled)
    {
        _fixture.Run(() =>
        {
            var calendar = new Calendar { Width = 242, Height = 270, IsEnabled = !disabled };
            var (_, sample) = PixelHarness.AssertSurfaceLands(
                calendar, PixelHarness.Self, PixelHarness.LightPage, 242, 270, 40_000, "the Calendar face");
            Assert.True(sample.Stable, $"Calendar capture never settled: {sample.Top(6)}");
        });
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void The_color_picker_face_lands_in_pixels_for_normal_hover_and_disabled(bool hover, bool disabled)
    {
        _fixture.Run(() =>
        {
            var picker = new ColorPicker { Width = 224, Height = 328, IsEnabled = !disabled };
            EnterHover(picker, hover);
            var (_, sample) = PixelHarness.AssertSurfaceLands(
                picker, PixelHarness.Self, PixelHarness.LightPage, 224, 328, 1_000, "the ColorPicker face");
            Assert.True(sample.Stable, $"ColorPicker capture never settled: {sample.Top(6)}");
        });
    }

    [Fact]
    public void Calendar_focus_paints_the_framework_accent_border()
    {
        _fixture.Run(() =>
        {
            FluentThemeManager.OverrideBrush("AccentFillColorDefaultBrush", AccentSentinel);
            try
            {
                var calendar = new Calendar { Width = 242, Height = 270 };
                var host = PixelHarness.Backdrop(calendar, PixelHarness.LightPage);
                PixelHarness.Build(host, 242, 270);
                var resting = PixelHarness.Render(host, 242, 270);
                Assert.True(calendar.Focus());
                PixelHarness.SettleFrames(4);
                Assert.True(calendar.IsKeyboardFocused);

                var sample = PixelHarness.Render(host, 242, 270);
                // The native centered 1px pen lands at half coverage over the white face.
                var borderInk = Color.FromRgb(0x80, 0xFF, 0xC0);
                Assert.True(sample.Stable, $"focused Calendar capture never settled: {sample.Top(6)}");
                Assert.Same(Resource("CalendarViewFocusBorderBrush"), calendar.BorderBrush);
                Assert.True(sample.Count(borderInk) > resting.Count(borderInk) + 100,
                    $"focus did not grow the accent border (resting={resting.Count(borderInk)}, focused={sample.Count(borderInk)}): {sample.Top(6)}");
            }
            finally
            {
                FluentThemeManager.OverrideBrush("AccentFillColorDefaultBrush", null);
            }
        });
    }

    [Fact]
    public void Calendar_programmatic_selection_keeps_the_native_display_range_gap()
    {
        _fixture.Run(() =>
        {
            var calendar = new Calendar
            {
                DisplayDate = new DateTime(2030, 4, 5),
                DisplayDateStart = new DateTime(2030, 1, 1),
                DisplayDateEnd = new DateTime(2030, 12, 31),
            };

            calendar.SelectedDate = new DateTime(2031, 1, 1);
            Assert.Equal(new DateTime(2031, 1, 1), calendar.SelectedDate);
        });
    }

    [Fact]
    public void ColorPicker_reports_color_changes_and_compact_layout_reduces_its_desired_size()
    {
        _fixture.Run(() =>
        {
            var picker = new ColorPicker();
            ColorChangedEventArgs? change = null;
            picker.ColorChanged += (_, args) => change = args;
            var oldColor = picker.Color;
            var newColor = Color.FromRgb(0x12, 0x34, 0x56);

            picker.Color = newColor;
            Assert.Equal(newColor, picker.Color);
            Assert.NotNull(change);
            Assert.Equal(oldColor, change!.OldColor);
            Assert.Equal(newColor, change.NewColor);

            picker.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            var full = picker.DesiredSize;
            picker.IsCompact = true;
            picker.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            Assert.True(picker.DesiredSize.Width < full.Width);
            Assert.True(picker.DesiredSize.Height < full.Height);
        });
    }

    [Fact]
    public void Disabled_color_picker_ignores_synthetic_mouse_input()
    {
        _fixture.Run(() =>
        {
            var picker = new ColorPicker { IsEnabled = false };
            PixelHarness.Build(picker, 224, 328);
            var color = picker.Color;
            picker.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
            {
                RoutedEvent = UIElement.MouseDownEvent,
                Source = picker,
            });
            Assert.Equal(color, picker.Color);
        });
    }

    [Fact]
    public void Gallery_calendar_and_color_readouts_switch_language_and_restore_english()
    {
        _fixture.Run(() =>
        {
            GalleryText.Register();
            UiText.SetLanguage(UiLanguage.English);
            var window = new MainWindow();
            try
            {
                var calendar = GalleryControl<Calendar>("CalendarSample");
                var disabledCalendar = GalleryControl<Calendar>("DisabledCalendarSample");
                var picker = GalleryControl<ColorPicker>("ColorSample");
                var disabledPicker = GalleryControl<ColorPicker>("DisabledColorSample");
                var calendarReadout = GalleryControl<TextBlock>("CalendarReadout");
                var colorReadout = GalleryControl<TextBlock>("ColorReadout");

                Assert.Equal(new DateTime(2030, 4, 5), calendar.SelectedDate);
                Assert.Equal(calendar.SelectedDate, disabledCalendar.SelectedDate);
                Assert.False(disabledCalendar.IsEnabled);
                Assert.Equal(Color.FromRgb(0x00, 0x78, 0xD4), picker.Color);
                Assert.Equal(picker.Color, disabledPicker.Color);
                Assert.False(disabledPicker.IsEnabled);
                Assert.Equal("Selected day: 2030-04-05", calendarReadout.Text);
                Assert.Equal("Color: #0078D4", colorReadout.Text);

                UiText.SetLanguage(UiLanguage.ZhHans);
                Assert.Equal("所选日期：2030-04-05", calendarReadout.Text);
                Assert.Equal("颜色：#0078D4", colorReadout.Text);

                UiText.SetLanguage(UiLanguage.English);
                Assert.Equal("Selected day: 2030-04-05", calendarReadout.Text);
                Assert.Equal("Color: #0078D4", colorReadout.Text);
            }
            finally
            {
                UiText.SetLanguage(UiLanguage.English);
                window.Close();
            }

            T GalleryControl<T>(string name) where T : FrameworkElement
            {
                var field = typeof(MainWindow).GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                    ?? throw new InvalidOperationException($"The Gallery field {name} was not generated.");
                return Assert.IsAssignableFrom<T>(field.GetValue(window));
            }
        });
    }

    private static Brush Resource(string key) =>
        Application.Current!.TryFindResource(key) as Brush
        ?? throw new InvalidOperationException($"{key} resolved to no brush.");

    private static void EnterHover(UIElement element, bool value = true)
    {
        var setter = typeof(UIElement).GetMethod("SetIsMouseOver", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("The native mouse-over tracker is unavailable.");
        setter.Invoke(element, [value]);
    }
}
