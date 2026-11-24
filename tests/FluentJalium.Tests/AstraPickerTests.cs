using System.Globalization;
using System.Reflection;
using FluentJalium.Gallery;
using FluentJalium.Localization;
using FluentJalium.Tests.Pixel;
using FluentJalium.Themes;
using Jalium.UI;
using Jalium.UI.Controls;
using Jalium.UI.Controls.Primitives;
using Jalium.UI.Input;
using Jalium.UI.Media;
using Xunit;

namespace FluentJalium.Tests;

[Collection(AstraThemeRuntimeCollection.Name)]
public sealed class AstraPickerTests : IDisposable
{
    private static readonly Color SurfaceSentinel = Color.FromRgb(0xFF, 0x00, 0xFF);
    private static readonly Color AccentSentinel = Color.FromRgb(0x00, 0xFF, 0x80);
    private static readonly Color PlaceholderSentinel = Color.FromRgb(0x12, 0x34, 0x56);

    private readonly AstraThemeRuntimeFixture _fixture;
    private DatePicker? _datePicker;
    private TimePicker? _timePicker;

    public AstraPickerTests(AstraThemeRuntimeFixture fixture)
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
            if (_datePicker is { IsDropDownOpen: true }) _datePicker.IsDropDownOpen = false;
            if (_timePicker is { IsDropDownOpen: true }) _timePicker.IsDropDownOpen = false;
            Application.Current!.Resources.Remove("TextPlaceholder");
            FluentThemeManager.OverrideBrush("AccentFillColorDefaultBrush", null);
            PixelHarness.Settle(10);
            FluentThemeManager.ApplyTheme(FluentThemeVariant.Light);
        });
    }

    [Theory]
    [InlineData("DatePickerButtonBackground", "ControlFillColorDefaultBrush")]
    [InlineData("DatePickerButtonBackgroundPointerOver", "ControlFillColorSecondaryBrush")]
    [InlineData("DatePickerButtonBackgroundDisabled", "ControlFillColorDisabledBrush")]
    [InlineData("DatePickerButtonForeground", "TextFillColorPrimaryBrush")]
    [InlineData("DatePickerButtonForegroundPointerOver", "TextFillColorPrimaryBrush")]
    [InlineData("DatePickerButtonForegroundDisabled", "TextFillColorDisabledBrush")]
    [InlineData("DatePickerButtonBorderBrush", "ControlStrokeColorDefaultBrush")]
    [InlineData("DatePickerButtonBorderBrushPointerOver", "ControlStrokeColorDefaultBrush")]
    [InlineData("DatePickerButtonBorderBrushDisabled", "ControlStrokeColorDefaultBrush")]
    [InlineData("TimePickerButtonBackgroundPointerOver", "ControlFillColorSecondaryBrush")]
    [InlineData("TimePickerButtonBackgroundDisabled", "ControlFillColorDisabledBrush")]
    [InlineData("TimePickerButtonForeground", "TextFillColorPrimaryBrush")]
    [InlineData("TimePickerButtonForegroundPointerOver", "TextFillColorPrimaryBrush")]
    [InlineData("TimePickerButtonForegroundDisabled", "TextFillColorDisabledBrush")]
    [InlineData("TimePickerButtonBorderBrushPointerOver", "ControlStrokeColorDefaultBrush")]
    [InlineData("TimePickerButtonBorderBrushDisabled", "ControlStrokeColorDefaultBrush")]
    public void Face_rows_forward_the_palette_instances(string row, string token)
    {
        _fixture.Run(() => Assert.Same(FluentThemeManager.GetBrush(token), Resource(row)));
    }

    [Theory]
    [InlineData("DatePickerButtonBackgroundPressed")]
    [InlineData("DatePickerButtonBackgroundFocused")]
    [InlineData("DatePickerButtonForegroundPressed")]
    [InlineData("DatePickerButtonForegroundFocused")]
    [InlineData("DatePickerHeaderForeground")]
    [InlineData("DatePickerFlyoutPresenterBackground")]
    [InlineData("TimePickerButtonBackground")]
    [InlineData("TimePickerButtonBackgroundPressed")]
    [InlineData("TimePickerButtonBorderBrush")]
    [InlineData("TimePickerHeaderForeground")]
    [InlineData("TimePickerFlyoutPresenterHighlightFill")]
    public void Rows_without_a_reachable_consumer_stay_unpublished(string key)
    {
        _fixture.Run(() => Assert.Null(Application.Current!.TryFindResource(key)));
    }

    [Fact]
    public void The_native_pickers_take_property_only_styles_and_upstream_widths()
    {
        _fixture.Run(() =>
        {
            var root = new Grid();
            var datePicker = new DatePicker();
            var timePicker = new TimePicker();
            root.Children.Add(datePicker);
            root.Children.Add(timePicker);
            PixelHarness.Build(root, 520, 80);

            Assert.Multiple(
                () => Assert.Null(datePicker.Template),
                () => Assert.Null(timePicker.Template),
                () => Assert.Equal(296d, datePicker.Width),
                () => Assert.Equal(296d, datePicker.MinWidth),
                () => Assert.Equal(456d, datePicker.MaxWidth),
                () => Assert.Equal(242d, timePicker.Width),
                () => Assert.Equal(242d, timePicker.MinWidth),
                () => Assert.Equal(456d, timePicker.MaxWidth),
                () => Assert.Equal(32d, datePicker.MinHeight),
                () => Assert.Equal(32d, timePicker.MinHeight),
                () => Assert.Equal(14d, datePicker.FontSize),
                () => Assert.Equal(14d, timePicker.FontSize),
                () => Assert.Equal(new Thickness(10, 6, 10, 6), datePicker.Padding),
                () => Assert.Equal(new Thickness(10, 6, 10, 6), timePicker.Padding),
                () => Assert.Equal(new Thickness(1), datePicker.BorderThickness),
                () => Assert.Equal(new Thickness(1), timePicker.BorderThickness));
        });
    }

    [Fact]
    public void DatePicker_hover_and_disabled_rows_replace_the_face_in_priority_order()
    {
        _fixture.Run(() =>
        {
            var picker = MountDate();
            Assert.Same(Resource("DatePickerButtonBackground"), picker.Background);
            Assert.Same(Resource("DatePickerButtonForeground"), picker.Foreground);
            Assert.Same(Resource("DatePickerButtonBorderBrush"), picker.BorderBrush);

            EnterHover(picker);
            Assert.Same(Resource("DatePickerButtonBackgroundPointerOver"), picker.Background);
            Assert.Same(Resource("DatePickerButtonForegroundPointerOver"), picker.Foreground);
            Assert.Same(Resource("DatePickerButtonBorderBrushPointerOver"), picker.BorderBrush);

            picker.IsEnabled = false;
            Assert.Same(Resource("DatePickerButtonBackgroundDisabled"), picker.Background);
            Assert.Same(Resource("DatePickerButtonForegroundDisabled"), picker.Foreground);
            Assert.Same(Resource("DatePickerButtonBorderBrushDisabled"), picker.BorderBrush);
        });
    }

    [Fact]
    public void TimePicker_hover_and_disabled_rows_replace_the_face_in_priority_order()
    {
        _fixture.Run(() =>
        {
            var picker = MountTime();
            Assert.Same(Resource("DatePickerButtonBackground"), picker.Background);
            Assert.Same(Resource("TimePickerButtonForeground"), picker.Foreground);
            Assert.Same(Resource("DatePickerButtonBorderBrush"), picker.BorderBrush);

            EnterHover(picker);
            Assert.Same(Resource("TimePickerButtonBackgroundPointerOver"), picker.Background);
            Assert.Same(Resource("TimePickerButtonForegroundPointerOver"), picker.Foreground);
            Assert.Same(Resource("TimePickerButtonBorderBrushPointerOver"), picker.BorderBrush);

            picker.IsEnabled = false;
            Assert.Same(Resource("TimePickerButtonBackgroundDisabled"), picker.Background);
            Assert.Same(Resource("TimePickerButtonForegroundDisabled"), picker.Foreground);
            Assert.Same(Resource("TimePickerButtonBorderBrushDisabled"), picker.BorderBrush);
        });
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void The_DatePicker_face_lands_in_pixels_for_normal_hover_and_disabled(bool hover, bool disabled)
    {
        _fixture.Run(() =>
        {
            var picker = new DatePicker { Width = 296, Height = 32, IsEnabled = !disabled };
            EnterHover(picker, hover);
            var (_, sample) = PixelHarness.AssertSurfaceLands(
                picker, PixelHarness.Self, PixelHarness.LightPage, 296, 32, 4_000, "the DatePicker face");
            Assert.True(sample.Stable, $"DatePicker capture never settled: {sample.Top(6)}");
        });
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void The_TimePicker_face_lands_in_pixels_for_normal_hover_and_disabled(bool hover, bool disabled)
    {
        _fixture.Run(() =>
        {
            var picker = new TimePicker { Width = 242, Height = 32, IsEnabled = !disabled };
            EnterHover(picker, hover);
            var (_, sample) = PixelHarness.AssertSurfaceLands(
                picker, PixelHarness.Self, PixelHarness.LightPage, 242, 32, 3_000, "the TimePicker face");
            Assert.True(sample.Stable, $"TimePicker capture never settled: {sample.Top(6)}");
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Focus_paints_the_framework_accent_border_not_the_callers_border(bool time)
    {
        _fixture.Run(() =>
        {
            FluentThemeManager.OverrideBrush("AccentFillColorDefaultBrush", AccentSentinel);
            try
            {
                Control picker = time ? new TimePicker { Width = 242, Height = 32 } : new DatePicker { Width = 296, Height = 32 };
                picker.BorderBrush = new SolidColorBrush(SurfaceSentinel);
                var host = PixelHarness.Backdrop(picker, PixelHarness.LightPage);
                PixelHarness.Build(host, time ? 242 : 296, 32);
                Assert.True(picker.Focus());
                PixelHarness.SettleFrames(4);
                Assert.True(picker.IsKeyboardFocused);

                var sample = PixelHarness.Render(host, time ? 242 : 296, 32);
                Assert.True(sample.Stable, $"focused picker capture never settled: {sample.Top(6)}");
                Assert.True(sample.Count(AccentSentinel) >= 100, $"focus did not paint the accent border: {sample.Top(6)}");
                Assert.Equal(0, sample.Count(SurfaceSentinel));
            }
            finally
            {
                FluentThemeManager.OverrideBrush("AccentFillColorDefaultBrush", null);
            }
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Disabling_a_focused_picker_releases_keyboard_focus(bool time)
    {
        _fixture.Run(() =>
        {
            Control picker = time ? MountTime() : MountDate();
            Assert.True(picker.Focus());
            PixelHarness.SettleFrames(3);
            Assert.True(picker.IsKeyboardFocused);

            picker.IsEnabled = false;
            PixelHarness.SettleFrames(3);
            Assert.False(picker.IsKeyboardFocused);
        });
    }

    [Theory]
    [InlineData(typeof(DatePicker))]
    [InlineData(typeof(TimePicker))]
    public void The_mounted_placeholder_resolver_reads_the_published_name(Type type)
    {
        _fixture.Run(() =>
        {
            var picker = (Control)Activator.CreateInstance(type)!;
            PixelHarness.Build(picker, 296, 32);
            var resolver = type.GetMethod("ResolvePlaceholderBrush", BindingFlags.Instance | BindingFlags.NonPublic)
                ?? throw new InvalidOperationException($"{type.Name} has no placeholder resolver.");
            var sentinel = new SolidColorBrush(PlaceholderSentinel);
            Application.Current!.Resources["TextPlaceholder"] = sentinel;
            try
            {
                Assert.Same(sentinel, resolver.Invoke(picker, null));
            }
            finally
            {
                Application.Current!.Resources.Remove("TextPlaceholder");
            }

            Assert.Same(FluentThemeManager.GetBrush("TextFillColorTertiaryBrush"), Resource("TextPlaceholder"));
        });
    }

    [Fact]
    public void DatePicker_selection_updates_text_and_reports_old_and_new_values()
    {
        _fixture.Run(() =>
        {
            var picker = MountDate();
            var first = new DateTime(2030, 4, 5);
            var second = new DateTime(2030, 5, 6);
            SelectionChangedEventArgs? change = null;
            picker.SelectedDateChanged += (_, args) => change = args;

            picker.SelectedDate = first;
            Assert.Equal(first.ToString("D", CultureInfo.CurrentCulture), picker.Text);
            Assert.NotNull(change);
            Assert.Empty(change!.RemovedItems);
            Assert.Equal(first, Assert.Single(change.AddedItems));

            picker.SelectedDate = second;
            Assert.Equal(second, Assert.Single(change.AddedItems));
            Assert.Equal(first, Assert.Single(change.RemovedItems));
            Assert.Equal(second.ToString("D", CultureInfo.CurrentCulture), picker.Text);
        });
    }

    [Fact]
    public void DatePicker_honors_custom_format_display_range_and_blackout_dates()
    {
        _fixture.Run(() =>
        {
            var picker = MountDate();
            picker.DateFormat = "yyyy-MM-dd";
            picker.DisplayDateStart = new DateTime(2030, 1, 1);
            picker.DisplayDateEnd = new DateTime(2030, 12, 31);
            picker.SelectedDate = new DateTime(2030, 4, 5);
            Assert.Equal("2030-04-05", picker.Text);

            picker.DisplayDate = new DateTime(2029, 12, 31);
            Assert.Equal(new DateTime(2030, 1, 1), picker.DisplayDate);

            var blackout = new DateTime(2030, 6, 7);
            picker.BlackoutDates.Add(new CalendarDateRange(blackout, blackout));
            Assert.Throws<ArgumentOutOfRangeException>(() => picker.SelectedDate = blackout);
            Assert.Equal(new DateTime(2030, 4, 5), picker.SelectedDate);
        });
    }

    [Fact]
    public void DatePicker_text_commits_valid_input_and_reports_invalid_input()
    {
        _fixture.Run(() =>
        {
            var picker = MountDate();
            picker.DateFormat = "yyyy-MM-dd";
            DatePickerDateValidationErrorEventArgs? error = null;
            picker.DateValidationError += (_, args) => error = args;

            picker.Text = "2031-02-03";
            Assert.Equal(new DateTime(2031, 2, 3), picker.SelectedDate);
            Assert.Null(error);

            picker.Text = "not a date";
            Assert.NotNull(error);
            Assert.Equal("not a date", error!.Text);
            Assert.IsType<FormatException>(error.Exception);
            Assert.Equal("2031-02-03", picker.Text);
            Assert.Equal(new DateTime(2031, 2, 3), picker.SelectedDate);
        });
    }

    [Fact]
    public void DatePicker_mouse_and_keyboard_open_and_close_the_calendar()
    {
        _fixture.Run(() =>
        {
            var picker = MountDate();
            var opened = 0;
            var closed = 0;
            picker.CalendarOpened += (_, _) => opened++;
            picker.CalendarClosed += (_, _) => closed++;

            RaiseMouse(picker, UIElement.MouseDownEvent);
            Assert.True(picker.IsDropDownOpen);
            Assert.Equal(1, opened);
            RaiseKey(picker, Key.Escape);
            Assert.False(picker.IsDropDownOpen);
            Assert.Equal(1, closed);

            RaiseKey(picker, Key.Enter);
            Assert.True(picker.IsDropDownOpen);
            RaiseKey(picker, Key.Space);
            Assert.False(picker.IsDropDownOpen);
            Assert.Equal(2, opened);
            Assert.Equal(2, closed);
        });
    }

    [Fact]
    public void TimePicker_selection_reports_values_and_keyboard_increment_wraps_at_midnight()
    {
        _fixture.Run(() =>
        {
            var picker = MountTime();
            picker.MinuteIncrement = 15;
            TimePickerSelectedValueChangedEventArgs? change = null;
            picker.SelectedTimeChanged += (_, args) => change = args;

            picker.SelectedTime = new TimeSpan(23, 50, 0);
            Assert.Equal(new TimeSpan(23, 50, 0), change!.NewTime);
            Assert.Null(change.OldTime);

            RaiseKey(picker, Key.Up);
            Assert.Equal(new TimeSpan(0, 5, 0), picker.SelectedTime);
            Assert.Equal(new TimeSpan(23, 50, 0), change.OldTime);

            RaiseKey(picker, Key.Down);
            Assert.Equal(new TimeSpan(23, 50, 0), picker.SelectedTime);
        });
    }

    [Fact]
    public void TimePicker_mouse_and_keyboard_open_and_close_the_popup()
    {
        _fixture.Run(() =>
        {
            var picker = MountTime();
            RaiseMouse(picker, UIElement.MouseDownEvent);
            Assert.True(picker.IsDropDownOpen);
            RaiseKey(picker, Key.Escape);
            Assert.False(picker.IsDropDownOpen);

            RaiseKey(picker, Key.Space);
            Assert.True(picker.IsDropDownOpen);
            RaiseKey(picker, Key.Enter);
            Assert.False(picker.IsDropDownOpen);
        });
    }

    [Fact]
    public void Disabled_pickers_ignore_synthetic_mouse_and_keyboard_input()
    {
        _fixture.Run(() =>
        {
            var datePicker = MountDate();
            var timePicker = MountTime();
            datePicker.IsEnabled = false;
            timePicker.IsEnabled = false;

            RaiseMouse(datePicker, UIElement.MouseDownEvent);
            RaiseMouse(timePicker, UIElement.MouseDownEvent);
            RaiseKey(datePicker, Key.Enter);
            RaiseKey(timePicker, Key.Space);

            Assert.False(datePicker.IsDropDownOpen);
            Assert.False(timePicker.IsDropDownOpen);
        });
    }

    [Fact]
    public void Gallery_picker_labels_and_readout_switch_language_and_restore_english()
    {
        _fixture.Run(() =>
        {
            GalleryText.Register();
            UiText.SetLanguage(UiLanguage.English);
            var window = new MainWindow();
            try
            {
                var date = GalleryControl<DatePicker>("DateSample");
                var time = GalleryControl<TimePicker>("TimeSample");
                var disabledDate = GalleryControl<DatePicker>("DisabledDateSample");
                var disabledTime = GalleryControl<TimePicker>("DisabledTimeSample");
                var readout = GalleryControl<TextBlock>("DateTimeReadout");

                Assert.Equal("Date", date.Header);
                Assert.Equal("Select date", date.PlaceholderText);
                Assert.Equal("Time", time.Header);
                Assert.Equal("Select time", time.PlaceholderText);
                Assert.Equal("Disabled date", disabledDate.Header);
                Assert.Equal("Disabled time", disabledTime.Header);
                Assert.Equal("Date: 2030-04-05 · Time: 14:30", readout.Text);

                UiText.SetLanguage(UiLanguage.ZhHans);
                Assert.Equal("日期", date.Header);
                Assert.Equal("选择日期", date.PlaceholderText);
                Assert.Equal("时间", time.Header);
                Assert.Equal("选择时间", time.PlaceholderText);
                Assert.Equal("禁用的日期", disabledDate.Header);
                Assert.Equal("禁用的时间", disabledTime.Header);
                Assert.Equal("日期：2030-04-05 · 时间：14:30", readout.Text);

                UiText.SetLanguage(UiLanguage.English);
                Assert.Equal("Date", date.Header);
                Assert.Equal("Select date", date.PlaceholderText);
                Assert.Equal("Time", time.Header);
                Assert.Equal("Select time", time.PlaceholderText);
                Assert.Equal("Date: 2030-04-05 · Time: 14:30", readout.Text);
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

    private DatePicker MountDate()
    {
        _datePicker?.IsDropDownOpen = false;
        var picker = new DatePicker();
        _datePicker = picker;
        PixelHarness.Build(picker, 296, 32);
        return picker;
    }

    private TimePicker MountTime()
    {
        _timePicker?.IsDropDownOpen = false;
        var picker = new TimePicker();
        _timePicker = picker;
        PixelHarness.Build(picker, 242, 32);
        return picker;
    }

    private static void EnterHover(UIElement element, bool value = true)
    {
        var setter = typeof(UIElement).GetMethod("SetIsMouseOver", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("The native mouse-over tracker is unavailable.");
        setter.Invoke(element, [value]);
    }

    private static void RaiseMouse(FrameworkElement element, RoutedEvent routedEvent)
    {
        element.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
        {
            RoutedEvent = routedEvent,
            Source = element,
        });
    }

    private static void RaiseKey(FrameworkElement element, Key key)
    {
        element.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, new TestPresentationSource(), 0, key)
        {
            RoutedEvent = Keyboard.KeyDownEvent,
            Source = element,
        });
    }

    private static Brush Resource(string key) =>
        Application.Current!.TryFindResource(key) as Brush
        ?? throw new InvalidOperationException($"{key} resolved to no brush.");

    private sealed class TestPresentationSource : PresentationSource
    {
        public override Visual? RootVisual { get; set; }
        public override bool IsDisposed => false;
        protected override CompositionTarget? GetCompositionTargetCore() => null;
    }
}
