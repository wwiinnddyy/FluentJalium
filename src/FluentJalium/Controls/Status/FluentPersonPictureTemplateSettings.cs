using Jalium.UI;
using Jalium.UI.Media;

namespace FluentJalium.Controls;

/// <summary>
/// The two numbers a person picture computes for its template: WinUI's <c>PersonPictureTemplateSettings</c>
/// (<c>controls/dev/PersonPicture/PersonPictureTemplateSettings.h</c>, blob
/// <c>80fb805c112d99aa5106bf8af92074eb6e1bf934</c>).
/// </summary>
/// <remarks>
/// <para>
/// Upstream's template binds to these two rather than to the properties that feed them, because the template cannot
/// run <c>GetInitials</c> or build the image brush itself. This port drives its parts from code, so nothing here is
/// load-bearing for the picture - but the type is published anyway, because it is the readable answer to "what did the
/// control decide", and a test that reads it cannot accidentally assert the same value twice from one source.
/// </para>
/// <para>
/// <see cref="ActualImageBrush"/> is <c>null</c> when there is no image, matching upstream's <c>nullptr</c> write in
/// <c>PersonPicture.cpp:155-158</c>. The brush instance is created once and re-pointed, so it survives an image
/// change the way upstream's does.
/// </para>
/// </remarks>
public sealed class FluentPersonPictureTemplateSettings : DependencyObject
{
    private static readonly DependencyPropertyKey ActualInitialsPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(ActualInitials), typeof(string), typeof(FluentPersonPictureTemplateSettings),
        new PropertyMetadata(string.Empty));

    private static readonly DependencyPropertyKey ActualImageBrushPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(ActualImageBrush), typeof(ImageBrush), typeof(FluentPersonPictureTemplateSettings),
        new PropertyMetadata(null));

    /// <summary>Identifies the <see cref="ActualInitials"/> dependency property.</summary>
    public static readonly DependencyProperty ActualInitialsProperty = ActualInitialsPropertyKey.DependencyProperty;

    /// <summary>Identifies the <see cref="ActualImageBrush"/> dependency property.</summary>
    public static readonly DependencyProperty ActualImageBrushProperty = ActualImageBrushPropertyKey.DependencyProperty;

    /// <summary>Gets the initials the current name is worth: the explicit <c>Initials</c>, or the display name's.</summary>
    public string ActualInitials
    {
        get => (string)GetValue(ActualInitialsProperty)!;
        internal set => SetValue(ActualInitialsPropertyKey, value);
    }

    /// <summary>Gets the brush for the current profile picture, or <c>null</c> when there is none.</summary>
    public ImageBrush? ActualImageBrush
    {
        get => (ImageBrush?)GetValue(ActualImageBrushProperty);
        internal set => SetValue(ActualImageBrushPropertyKey, value);
    }
}
