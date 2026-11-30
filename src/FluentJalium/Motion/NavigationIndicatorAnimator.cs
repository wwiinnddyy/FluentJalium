using Jalium.UI;
using Jalium.UI.Controls;
using Jalium.UI.Media.Animation;

namespace FluentJalium.Motion;

/// <summary>
/// One indicator spans item boundaries. Adapted from NavigationView.cpp's 200/600 ms
/// stretch/settle keyframes at microsoft-ui-xaml commit 19e3bdc3c.
/// </summary>
internal sealed class NavigationIndicatorAnimator : IDisposable
{
    internal const double RestingHeight = 16;
    internal const double RestingWidth = 16;
    internal const double RestingThickness = 3;
    private readonly Border _indicator;
    private readonly bool _horizontal;
    private bool _positioned;
    private bool _disposed;
    private double _targetLeft;
    private double _targetTop;
    private int _generation;

    internal NavigationIndicatorAnimator(Border indicator, bool horizontal = false)
    {
        _indicator = indicator;
        _horizontal = horizontal;
    }

    internal void MoveTo(double left, double top, bool animate)
    {
        if (_disposed || !double.IsFinite(left) || !double.IsFinite(top)) return;

        // The animated axis must be READ before it is WRITTEN. Writing the destination first and reading it back
        // as the source turns the slide into a no-op: the keyframes would run fromOffset == targetOffset and the
        // indicator would teleport instead of travelling. Measured on both axes: the left pane's indicator jumped
        // 558 px in a single frame, and the top pane's sat at its destination for all 45 sampled frames.
        var unchanged = _horizontal
            ? Math.Abs(left - _targetLeft) < 0.01
            : Math.Abs(top - _targetTop) < 0.01;
        if (_positioned && unchanged) return;

        var fromOffset = _horizontal ? Canvas.GetLeft(_indicator) : Canvas.GetTop(_indicator);
        var fromLength = _horizontal ? _indicator.Width : _indicator.Height;
        var restingLength = _horizontal ? RestingWidth : RestingHeight;
        var canAnimate = animate && _positioned && double.IsFinite(fromOffset) &&
            double.IsFinite(fromLength) && fromLength > 0;
        _positioned = true;
        _targetLeft = left;
        _targetTop = top;

        // Only the axis the animation does not drive is written here. The driven axis is left where it is so the
        // keyframes have a real source value to start from.
        if (_horizontal) Canvas.SetTop(_indicator, top);
        else Canvas.SetLeft(_indicator, left);

        Complete();
        _indicator.Opacity = 1;
        if (!canAnimate) return;

        var targetOffset = _horizontal ? left : top;
        var extendedOffset = Math.Min(fromOffset, targetOffset);
        var extendedEnd = Math.Max(fromOffset + fromLength, targetOffset + restingLength);
        var offsetAnimation = CreateAnimation(fromOffset, extendedOffset, targetOffset);
        var lengthAnimation = CreateAnimation(fromLength, extendedEnd - extendedOffset, restingLength);
        var generation = _generation;
        offsetAnimation.Completed += (_, _) =>
        {
            if (!_disposed && generation == _generation) Complete();
        };

        if (_horizontal)
        {
            _indicator.BeginAnimation(Canvas.LeftProperty, offsetAnimation);
            _indicator.BeginAnimation(FrameworkElement.WidthProperty, lengthAnimation);
        }
        else
        {
            _indicator.BeginAnimation(Canvas.TopProperty, offsetAnimation);
            _indicator.BeginAnimation(FrameworkElement.HeightProperty, lengthAnimation);
        }
    }

    internal void Complete()
    {
        _generation++;
        _indicator.BeginAnimation(Canvas.LeftProperty, (AnimationTimeline?)null);
        _indicator.BeginAnimation(Canvas.TopProperty, (AnimationTimeline?)null);
        _indicator.BeginAnimation(FrameworkElement.WidthProperty, (AnimationTimeline?)null);
        _indicator.BeginAnimation(FrameworkElement.HeightProperty, (AnimationTimeline?)null);
        Canvas.SetLeft(_indicator, _targetLeft);
        Canvas.SetTop(_indicator, _targetTop);
        _indicator.Width = _horizontal ? RestingWidth : 3;
        _indicator.Height = _horizontal ? 3 : RestingHeight;
    }

    internal void Hide()
    {
        Complete();
        _positioned = false;
        _indicator.Opacity = 0;
    }

    public void Dispose()
    {
        if (_disposed) return;
        Hide();
        _disposed = true;
    }

    private static DoubleAnimationUsingKeyFrames CreateAnimation(double from, double extended, double to)
    {
        var animation = new DoubleAnimationUsingKeyFrames
        {
            Duration = new Duration(TimeSpan.FromMilliseconds(600)),
            FillBehavior = FillBehavior.Stop,
        };
        animation.KeyFrames.Add(new SplineDoubleKeyFrame(from, KeyTime.FromTimeSpan(TimeSpan.Zero)));
        animation.KeyFrames.Add(new SplineDoubleKeyFrame(extended,
            KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(200)), new KeySpline(0.9, 0.1, 1, 0.2)));
        animation.KeyFrames.Add(new SplineDoubleKeyFrame(to,
            KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(600)), new KeySpline(0.1, 0.9, 0.2, 1)));
        return animation;
    }
}
