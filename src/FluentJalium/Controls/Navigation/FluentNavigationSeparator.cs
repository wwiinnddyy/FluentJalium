using Jalium.UI;
using Jalium.UI.Controls;

namespace FluentJalium.Controls;

/// <summary>
/// A navigation separator that can switch between the left-pane horizontal rule and the top-pane vertical
/// rule. The native separator builds a template, but exposes no top-mode state for this library to drive.
/// </summary>
public sealed class FluentNavigationSeparator : NavigationViewItemSeparator
{
    private static readonly DependencyPropertyKey IsTopPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(IsTop), typeof(bool), typeof(FluentNavigationSeparator), new PropertyMetadata(false));

    public static readonly DependencyProperty IsTopProperty = IsTopPropertyKey.DependencyProperty;

    public bool IsTop => (bool)GetValue(IsTopProperty)!;

    internal void SetTop(bool value) => SetValue(IsTopPropertyKey, value);
}
