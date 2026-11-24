using FluentJalium.Themes;
using Jalium.UI;
using Jalium.UI.Controls;
using Jalium.UI.Media;

namespace FluentJalium.Tests;

/// <summary>Pins the material facade's palette, Border effect and window-backdrop glue.</summary>
[Collection(AstraThemeRuntimeCollection.Name)]
public sealed class AstraMaterialTests
{
    private readonly AstraThemeRuntimeFixture _fixture;

    public AstraMaterialTests(AstraThemeRuntimeFixture fixture) => _fixture = fixture;

    [Fact]
    public void Acrylic_presets_take_their_tint_from_the_current_theme()
    {
        _fixture.Run(() =>
        {
            FluentThemeManager.ApplyTheme(FluentThemeVariant.Light);
            try
            {
                var light = FluentMaterial.CreateAcrylic();
                var lightToken = Assert.IsType<SolidColorBrush>(
                    FluentThemeManager.GetBrush("AcrylicInAppFillColorDefaultBrush"));

                Assert.Equal(lightToken.Color, light.TintColor);
                Assert.Equal(30f, light.BlurRadius);
                Assert.Equal(0.60f, light.TintOpacity);

                FluentThemeManager.ApplyTheme(FluentThemeVariant.Dark);
                var dark = FluentMaterial.CreateAcrylic();
                var darkToken = Assert.IsType<SolidColorBrush>(
                    FluentThemeManager.GetBrush("AcrylicInAppFillColorDefaultBrush"));

                Assert.Equal(darkToken.Color, dark.TintColor);
                Assert.NotEqual(light.TintColor, dark.TintColor);
            }
            finally
            {
                FluentThemeManager.ApplyTheme(FluentThemeVariant.Light);
            }
        });
    }

    [Fact]
    public void Applying_acrylic_sets_the_effect_and_keeps_the_fallback_background()
    {
        _fixture.Run(() =>
        {
            var fallback = new SolidColorBrush(Color.FromArgb(0x80, 0x2C, 0x2C, 0x2C));
            var surface = new Border { Background = fallback };

            surface.ApplyAcrylic(FluentAcrylicKind.Thin, tintOpacity: 0.4f, blurRadius: 22f);

            Assert.Same(fallback, surface.Background);
            var effect = Assert.IsType<AcrylicEffect>(surface.BackdropEffect);
            Assert.Equal(22f, effect.BlurRadius);
            Assert.Equal(0.4f, effect.TintOpacity);
        });
    }

    [Fact]
    public void Window_material_maps_to_the_jalium_backdrop_and_prepares_transparency()
    {
        _fixture.Run(() =>
        {
            var window = new Window();
            try
            {
                window.ApplyWindowMaterial(FluentWindowMaterial.Mica);
                Assert.True(window.AllowsTransparency);
                Assert.Null(window.Background);
                Assert.Equal(WindowBackdropType.Mica, window.SystemBackdrop);

                window.ApplyWindowMaterial(FluentWindowMaterial.MicaAlt);
                Assert.Equal(WindowBackdropType.MicaAlt, window.SystemBackdrop);

                window.ApplyWindowMaterial(FluentWindowMaterial.Acrylic);
                Assert.Equal(WindowBackdropType.Acrylic, window.SystemBackdrop);
            }
            finally
            {
                window.Close();
            }
        });
    }
}
