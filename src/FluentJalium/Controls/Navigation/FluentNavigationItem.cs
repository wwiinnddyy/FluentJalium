using Jalium.UI;
using Jalium.UI.Automation;
using Jalium.UI.Controls;

namespace FluentJalium.Controls;

/// <summary>A flat navigation destination. Keyboard focus does not imply selection.</summary>
public sealed class FluentNavigationItem : Button
{
    public static readonly DependencyProperty IsSelectedProperty = DependencyProperty.Register(
        nameof(IsSelected), typeof(bool), typeof(FluentNavigationItem),
        new PropertyMetadata(false, OnIsSelectedChanged));

    public static readonly DependencyProperty IconProperty = DependencyProperty.Register(
        nameof(Icon), typeof(object), typeof(FluentNavigationItem),
        new PropertyMetadata(null, OnIconChanged));

    private static readonly DependencyPropertyKey IsCompactPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(IsCompact), typeof(bool), typeof(FluentNavigationItem), new PropertyMetadata(false));

    public static readonly DependencyProperty IsCompactProperty = IsCompactPropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey IsTopPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(IsTop), typeof(bool), typeof(FluentNavigationItem), new PropertyMetadata(false));

    public static readonly DependencyProperty IsTopProperty = IsTopPropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey IsIconOnlyPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(IsIconOnly), typeof(bool), typeof(FluentNavigationItem), new PropertyMetadata(false));

    public static readonly DependencyProperty IsIconOnlyProperty = IsIconOnlyPropertyKey.DependencyProperty;

    private string? _automaticName;

    public FluentNavigationItem()
    {
        DefaultStyleKey = typeof(FluentNavigationItem);
    }

    public bool IsSelected
    {
        get => (bool)GetValue(IsSelectedProperty)!;
        set => SetValue(IsSelectedProperty, value);
    }

    /// <summary>An optional Jalium icon or other small visual, displayed in the 40-DIP icon column.</summary>
    public object? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    public bool IsCompact => (bool)GetValue(IsCompactProperty)!;

    public bool IsTop => (bool)GetValue(IsTopProperty)!;

    public bool IsIconOnly => (bool)GetValue(IsIconOnlyProperty)!;

    internal FluentNavigationView? Owner { get; set; }

    internal void SetCompact(bool value) => SetValue(IsCompactPropertyKey, value);

    internal void SetTop(bool value) => SetValue(IsTopPropertyKey, value);

    internal void SetIconOnly(bool value) => SetValue(IsIconOnlyPropertyKey, value);

    protected override void OnContentChanged(object? oldContent, object? newContent)
    {
        base.OnContentChanged(oldContent, newContent);
        var currentName = AutomationProperties.GetName(this);
        if (IsTop && ReferenceEquals(Owner?.SettingsItem, this)) return;
        if (string.IsNullOrEmpty(currentName) || currentName == _automaticName)
        {
            _automaticName = newContent as string ?? string.Empty;
            AutomationProperties.SetName(this, _automaticName);
        }
    }

    private static void OnIsSelectedChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var item = (FluentNavigationItem)sender;
        item.Owner?.OnItemSelectionChanged(item, (bool)args.NewValue!);
    }

    private static void OnIconChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var item = (FluentNavigationItem)sender;
        item.RemoveLogicalChild(args.OldValue);
        item.AddLogicalChild(args.NewValue);

        // The glyph is not invalidated when the theme changes, only when its own property does - see IconInk.
        if (args.NewValue is IconElement icon) IconInk.Apply(item, icon);
    }
}
