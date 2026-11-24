using Jalium.UI;
using Jalium.UI.Controls;
using Jalium.UI.Media;

namespace FluentJalium.Themes;

/// <summary>Fluent's two in-app Acrylic presets.</summary>
public enum FluentAcrylicKind
{
    /// <summary>Standard acrylic for panes and cards: 30-pixel blur with a 60% tint.</summary>
    Standard,

    /// <summary>Thin acrylic for transient surfaces: 20-pixel blur with a 35% tint.</summary>
    Thin,
}

/// <summary>Window-level materials delegated to Jalium's Windows DWM and macOS system-backdrop bridges.</summary>
public enum FluentWindowMaterial
{
    /// <summary>Requests Jalium's Mica system backdrop.</summary>
    Mica,

    /// <summary>Requests Jalium's Mica Alt system backdrop.</summary>
    MicaAlt,

    /// <summary>Requests a system backdrop that blurs content behind the window where supported.</summary>
    Acrylic,
}

/// <summary>Maps Fluent material names to Jalium's Border effects and window backdrops.</summary>
public static class FluentMaterial
{
    /// <summary>Creates a Border acrylic effect using the current theme tint. Blur radius values are pixels.</summary>
    public static AcrylicEffect CreateAcrylic(
        FluentAcrylicKind kind = FluentAcrylicKind.Standard,
        float? tintOpacity = null,
        float? blurRadius = null)
    {
        if (!Enum.IsDefined(kind)) throw new ArgumentOutOfRangeException(nameof(kind));

        var (presetOpacity, presetBlur) = kind switch
        {
            FluentAcrylicKind.Standard => (0.60f, 30f),
            FluentAcrylicKind.Thin => (0.35f, 20f),
            _ => throw new ArgumentOutOfRangeException(nameof(kind)),
        };

        return new AcrylicEffect(
            ResolveAcrylicTint(),
            tintOpacity ?? presetOpacity,
            blurRadius ?? presetBlur);
    }

    /// <summary>Applies an acrylic effect to a Border without changing its fallback background.</summary>
    public static void ApplyAcrylic(
        this Border surface,
        FluentAcrylicKind kind = FluentAcrylicKind.Standard,
        float? tintOpacity = null,
        float? blurRadius = null)
    {
        ArgumentNullException.ThrowIfNull(surface);
        surface.BackdropEffect = CreateAcrylic(kind, tintOpacity, blurRadius);
    }

    /// <summary>Applies a Jalium system backdrop, preparing transparency and clearing the background before Show.</summary>
    public static void ApplyWindowMaterial(this Window window, FluentWindowMaterial material)
    {
        ArgumentNullException.ThrowIfNull(window);
        if (!Enum.IsDefined(material)) throw new ArgumentOutOfRangeException(nameof(material));

        if (!window.IsLoaded)
        {
            // Prepare the transparent client area before the native window is created.
            window.AllowsTransparency = true;
            window.Background = null;
        }

        window.SystemBackdrop = material switch
        {
            FluentWindowMaterial.Mica => WindowBackdropType.Mica,
            FluentWindowMaterial.MicaAlt => WindowBackdropType.MicaAlt,
            FluentWindowMaterial.Acrylic => WindowBackdropType.Acrylic,
            _ => throw new ArgumentOutOfRangeException(nameof(material)),
        };
    }

    private static Color ResolveAcrylicTint()
    {
        if (FluentThemeManager.IsInitialized &&
            FluentThemeManager.GetBrush("AcrylicInAppFillColorDefaultBrush") is SolidColorBrush brush)
        {
            return brush.Color;
        }

        return FluentThemeManager.IsDark
            ? Color.FromRgb(0x2C, 0x2C, 0x2C)
            : Color.FromRgb(0xF9, 0xF9, 0xF9);
    }
}
