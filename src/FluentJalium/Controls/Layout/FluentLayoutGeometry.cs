using Jalium.UI;

namespace FluentJalium.Controls;

internal static class FluentLayoutGeometry
{
    internal static double NonNegative(double value) => double.IsNaN(value) ? 0 : Math.Max(0, value);

    internal static (double Offset, double Gap) Align(
        int count,
        double availableMinor,
        double usedMinor,
        double spacing,
        int alignment)
    {
        var free = Math.Max(0, availableMinor - usedMinor);
        return alignment switch
        {
            1 => (free / 2, spacing),
            2 => (free, spacing),
            3 => (free / count, spacing + free / count),
            4 => (0, spacing + (count > 1 ? free / (count - 1) : 0)),
            5 => (free / (count + 1), spacing + free / (count + 1)),
            _ => (0, spacing)
        };
    }

    internal static Size Oriented(double minor, double major, bool horizontal) =>
        horizontal ? new Size(minor, major) : new Size(major, minor);

    internal static Rect OrientedRect(double minorStart, double majorStart, double minorSize, double majorSize, bool horizontal) =>
        horizontal
            ? new Rect(minorStart, majorStart, minorSize, majorSize)
            : new Rect(majorStart, minorStart, majorSize, minorSize);
}

internal sealed class FluentLayoutBounds
{
    internal UIElement[] Elements { get; private set; } = [];
    internal Rect[] Rects { get; private set; } = [];
    internal List<FluentLayoutLine> Lines { get; } = [];
    internal Size Desired { get; set; }

    internal void Reset(IReadOnlyList<UIElement> children)
    {
        Elements = children.ToArray();
        Rects = new Rect[Elements.Length];
        Lines.Clear();
    }
}

internal sealed class FluentLayoutLine(int start, int count, double minor, double major, double spacing)
{
    internal int Start { get; } = start;
    internal int Count { get; } = count;
    internal double Minor { get; } = minor;
    internal double Major { get; } = major;
    internal double Spacing { get; } = spacing;
}
