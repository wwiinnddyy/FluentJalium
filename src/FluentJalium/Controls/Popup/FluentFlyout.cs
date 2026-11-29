using Jalium.UI;
using Jalium.UI.Controls;
using Jalium.UI.Controls.Primitives;
using Jalium.UI.Input;

namespace FluentJalium.Controls;

/// <summary>
/// Displays a single <see cref="UIElement"/> in the native <see cref="FlyoutBase"/> popup: WinUI's
/// <c>Flyout</c> contract without a second popup or a public presenter.
/// </summary>
/// <remarks>
/// <para>
/// Jalium.UI 26.11.0 supplies the popup, placement, light dismiss and <see cref="FlyoutBase.Hide"/> path, but
/// exports no concrete Flyout. Its <see cref="FlyoutBase.CreatePresenter"/> hook is the missing leaf. The
/// presenter here is a private <see cref="ContentControl"/>; only that presenter handles Escape and calls the
/// inherited <see cref="FlyoutBase.Hide"/>. The native base remains the sole popup owner.
/// </para>
/// <para>
/// This follows WinUI <c>Flyout_partial.cpp:21-100</c>: Content and FlyoutPresenterStyle are dependency
/// properties, and later changes are forwarded to the already-created presenter. The pinned WinUI IDL is
/// <c>controls2.idl:903-913</c>. The host's generic flyout surface is still the Border created by FlyoutBase,
/// not a public FlyoutPresenter, and no acrylic, shadow or entrance animation is added by this leaf.
/// </para>
/// </remarks>
public class FluentFlyout : FlyoutBase
{
    private const string DefaultStyleResourceKey = "DefaultFluentFlyoutPresenterStyle";

    private FlyoutContentPresenter? _presenter;

    /// <summary>Identifies the <see cref="Content"/> dependency property.</summary>
    public static readonly DependencyProperty ContentProperty = DependencyProperty.Register(
        nameof(Content), typeof(UIElement), typeof(FluentFlyout),
        new PropertyMetadata(null, static (sender, _) => ((FluentFlyout)sender).UpdatePresenterContent()));

    /// <summary>Identifies the <see cref="FlyoutPresenterStyle"/> dependency property.</summary>
    public static readonly DependencyProperty FlyoutPresenterStyleProperty = DependencyProperty.Register(
        nameof(FlyoutPresenterStyle), typeof(Style), typeof(FluentFlyout),
        new PropertyMetadata(null, static (sender, _) => ((FluentFlyout)sender).UpdatePresenterStyle()));

    /// <summary>Creates an empty flyout. Content can be assigned before or after it is shown.</summary>
    public FluentFlyout()
    {
    }

    /// <summary>Gets or sets the single element displayed by the flyout.</summary>
    public UIElement? Content
    {
        get => (UIElement?)GetValue(ContentProperty);
        set => SetValue(ContentProperty, value);
    }

    /// <summary>Gets or sets the style applied to the private content presenter.</summary>
    /// <remarks>
    /// An explicit <c>null</c> clears the presenter style. When this property is unset, Astra's named
    /// <c>DefaultFluentFlyoutPresenterStyle</c> is used if it is available in the application resources.
    /// </remarks>
    public Style? FlyoutPresenterStyle
    {
        get => (Style?)GetValue(FlyoutPresenterStyleProperty);
        set => SetValue(FlyoutPresenterStyleProperty, value);
    }

    /// <inheritdoc />
    protected override Control CreatePresenter()
    {
        _presenter = new FlyoutContentPresenter(this)
        {
            Content = Content,
            Style = ResolvePresenterStyle(),
        };
        return _presenter;
    }

    private Style? ResolvePresenterStyle()
    {
        if (FlyoutPresenterStyle is { } style)
        {
            return style;
        }

        return ReferenceEquals(ReadLocalValue(FlyoutPresenterStyleProperty), DependencyProperty.UnsetValue)
            ? Application.Current?.TryFindResource(DefaultStyleResourceKey) as Style
            : null;
    }

    private void UpdatePresenterContent() => _presenter?.SetCurrentValue(ContentControl.ContentProperty, Content);

    private void UpdatePresenterStyle() => _presenter?.SetCurrentValue(FrameworkElement.StyleProperty, ResolvePresenterStyle());

    private sealed class FlyoutContentPresenter(FluentFlyout owner) : ContentControl
    {
        protected override void OnKeyDown(KeyEventArgs args)
        {
            base.OnKeyDown(args);
            if (args.Handled || args.Key != Key.Escape || !owner.IsOpen)
            {
                return;
            }

            owner.Hide();
            args.Handled = true;
        }
    }
}
