namespace FluentJalium.Controls.Navigation;

/// <summary>Identifies the interaction that produced an annotated scroll-bar request.</summary>
public enum FluentAnnotatedScrollBarScrollingEventKind
{
    /// <summary>The user pressed or clicked the scroll track.</summary>
    Click,

    /// <summary>The user dragged a captured pointer.</summary>
    Drag,

    /// <summary>The upper repeat button, or an upward keyboard adaptation, requested scrolling.</summary>
    IncrementButton,

    /// <summary>The lower repeat button, or a downward keyboard adaptation, requested scrolling.</summary>
    DecrementButton,
}

/// <summary>An immutable annotation displayed at a scroll offset.</summary>
public sealed class FluentAnnotatedScrollBarLabel
{
    /// <summary>Creates an annotation with display content and a scroll offset.</summary>
    public FluentAnnotatedScrollBarLabel(object? content, double scrollOffset)
    {
        Content = content;
        ScrollOffset = scrollOffset;
    }

    /// <summary>Gets the object displayed by the label template.</summary>
    public object? Content { get; }

    /// <summary>Gets the scroll offset at which the label is anchored.</summary>
    public double ScrollOffset { get; }
}

/// <summary>Carries a detail-label request and the content supplied by its handler.</summary>
public sealed class FluentAnnotatedScrollBarDetailLabelRequestedEventArgs : EventArgs
{
    /// <summary>Creates event arguments for a scroll offset.</summary>
    public FluentAnnotatedScrollBarDetailLabelRequestedEventArgs(double scrollOffset)
    {
        ScrollOffset = scrollOffset;
    }

    /// <summary>Gets the scroll offset represented by the pointer position.</summary>
    public double ScrollOffset { get; }

    /// <summary>Gets or sets the content shown in the detail-label tooltip.</summary>
    public object? Content { get; set; }
}

/// <summary>Carries a scroll request that a handler can cancel.</summary>
public sealed class FluentAnnotatedScrollBarScrollingEventArgs : EventArgs
{
    /// <summary>Creates event arguments for a scroll request.</summary>
    public FluentAnnotatedScrollBarScrollingEventArgs(
        double scrollOffset,
        FluentAnnotatedScrollBarScrollingEventKind scrollingEventKind)
    {
        ScrollOffset = scrollOffset;
        ScrollingEventKind = scrollingEventKind;
    }

    /// <summary>Gets the requested scroll offset.</summary>
    public double ScrollOffset { get; }

    /// <summary>Gets the interaction that produced the request.</summary>
    public FluentAnnotatedScrollBarScrollingEventKind ScrollingEventKind { get; }

    /// <summary>Gets or sets whether the request should be canceled.</summary>
    public bool Cancel { get; set; }
}
