using Jalium.UI;
using Jalium.UI.Automation.Peers;
using Jalium.UI.Controls;
using Jalium.UI.Input;
using Jalium.UI.Markup;

namespace FluentJalium.Controls.Navigation;

[ContentProperty(nameof(Child))]
public class FluentSelectorBarItem : ContentControl
{
    public static readonly DependencyProperty TextProperty = DependencyProperty.Register(
        nameof(Text), typeof(string), typeof(FluentSelectorBarItem),
        new PropertyMetadata(string.Empty, OnVisualPropertyChanged));

    public static readonly DependencyProperty IconProperty = DependencyProperty.Register(
        nameof(Icon), typeof(IconElement), typeof(FluentSelectorBarItem),
        new PropertyMetadata(null, OnVisualPropertyChanged));

    public static readonly DependencyProperty ChildProperty = DependencyProperty.Register(
        nameof(Child), typeof(UIElement), typeof(FluentSelectorBarItem),
        new PropertyMetadata(null, OnVisualPropertyChanged));

    public static readonly DependencyProperty IsSelectedProperty = DependencyProperty.Register(
        nameof(IsSelected), typeof(bool), typeof(FluentSelectorBarItem),
        new PropertyMetadata(false, OnIsSelectedChanged));

    private static readonly DependencyPropertyKey HasIconPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(HasIcon), typeof(bool), typeof(FluentSelectorBarItem), new PropertyMetadata(false));

    public static readonly DependencyProperty HasIconProperty = HasIconPropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey HasTextPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(HasText), typeof(bool), typeof(FluentSelectorBarItem), new PropertyMetadata(false));

    public static readonly DependencyProperty HasTextProperty = HasTextPropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey HasChildPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(HasChild), typeof(bool), typeof(FluentSelectorBarItem), new PropertyMetadata(false));

    public static readonly DependencyProperty HasChildProperty = HasChildPropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey IsPointerPressedPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(IsPointerPressed), typeof(bool), typeof(FluentSelectorBarItem), new PropertyMetadata(false));

    public static readonly DependencyProperty IsPointerPressedProperty = IsPointerPressedPropertyKey.DependencyProperty;

    private TouchDevice? _touch;
    private bool _mouse;
    private Style? _appliedDefaultStyle;
    private object? _content;
    private IconElement? _icon;
    private UIElement? _child;
    private object? _desiredContent;
    private IconElement? _desiredIcon;
    private UIElement? _desiredChild;
    private IconElement? _inkedIcon;
    private bool _publishing;

    public FluentSelectorBarItem()
    {
        UseTemplateContentManagement();
        DefaultStyleKey = typeof(FluentSelectorBarItem);
        ApplyDefaultStyle();

        PreviewMouseLeftButtonDown += OnMouseDown;
        PreviewMouseLeftButtonUp += OnMouseUp;
        LostMouseCapture += (_, _) => CancelMouse();
        PreviewTouchDown += OnTouchDown;
        PreviewTouchMove += OnTouchMove;
        PreviewTouchUp += OnTouchUp;
        LostTouchCapture += (_, args) =>
        {
            if (_touch?.Id == args.TouchDevice.Id) CancelTouch();
        };
        PreviewPointerCancel += (_, args) =>
        {
            if (args is PointerEventArgs pointer && _touch?.Id == pointer.Pointer.PointerId) CancelTouch();
            else CancelMouse();
        };
        PreviewKeyDown += OnPreviewKeyDown;
        Loaded += (_, _) => ApplyDefaultStyle();
        Unloaded += (_, _) => Cancel();
    }

    public string Text
    {
        get => (string)GetValue(TextProperty)!;
        set => SetValue(TextProperty, value);
    }

    public IconElement? Icon
    {
        get => GetValue(IconProperty) as IconElement;
        set => SetValue(IconProperty, value);
    }

    public UIElement? Child
    {
        get => GetValue(ChildProperty) as UIElement;
        set => SetValue(ChildProperty, value);
    }

    public bool IsSelected
    {
        get => (bool)GetValue(IsSelectedProperty)!;
        set => SetValue(IsSelectedProperty, value);
    }

    public bool HasIcon => (bool)GetValue(HasIconProperty)!;

    public bool HasText => (bool)GetValue(HasTextProperty)!;

    public bool HasChild => (bool)GetValue(HasChildProperty)!;

    public bool IsPointerPressed => (bool)GetValue(IsPointerPressedProperty)!;

    internal FluentSelectorBar? Owner { get; set; }

    internal void EnsureCanJoin(FluentSelectorBar owner)
    {
        if (Owner is { } existing && !ReferenceEquals(existing, owner))
        {
            throw new InvalidOperationException("A FluentSelectorBarItem cannot belong to more than one FluentSelectorBar.");
        }
    }

    internal void Select() => Owner?.SelectItem(this);

    protected override AutomationPeer? OnCreateAutomationPeer() => new FluentSelectorBarItemAutomationPeer(this);

    protected override void OnIsEnabledChanged(bool oldValue, bool newValue)
    {
        base.OnIsEnabledChanged(oldValue, newValue);
        if (!newValue) Cancel();
    }

    // Logical attachment raises Loaded before insertion and Unloaded before parent clearing, so handlers can reenter.
    protected override void OnContentChanged(object? oldContent, object? newContent)
    {
        if (_publishing)
        {
            SetDesiredValue(ContentProperty, newContent);
            return;
        }

        PublishContent(newContent);
    }

    private void PublishContent(object? content)
    {
        if (!CanOwnLogicalChild(ContentProperty, content, _content, _icon, _child))
        {
            SetCurrentValue(ContentProperty, _content);
            return;
        }

        if (ReferenceEquals(_content, content)) return;
        BeginPublication();
        try
        {
            _desiredContent = content;
            PublishLogicalChild(ContentProperty, _content, content);
        }
        finally
        {
            EndPublication();
        }

        InvalidateMeasure();
    }

    private bool CanOwnChild(DependencyObject child, DependencyProperty property)
    {
        var parent = LogicalTreeHelper.GetParent(child);
        if (parent is null || ReferenceEquals(parent, this)) return true;
        if (!ReferenceEquals(child, GetValue(property))) return false;

        var isChildPresenter = property == ChildProperty && parent is ContentPresenter childPresenter &&
            ReferenceEquals(GetTemplateChild("PART_ChildVisual"), childPresenter);
        var isIconPresenter = property == IconProperty && parent is ContentControl iconPresenter &&
            ReferenceEquals(GetTemplateChild("PART_IconVisual"), iconPresenter);
        return (isChildPresenter || isIconPresenter) &&
            !LogicalTreeHelper.GetChildren(parent).Cast<object>().Any(candidate => ReferenceEquals(candidate, child));
    }

    private void ApplyDefaultStyle()
    {
        if ((Style is not null || _appliedDefaultStyle is not null) && !ReferenceEquals(Style, _appliedDefaultStyle)) return;
        if (_appliedDefaultStyle is null && !ReferenceEquals(ReadLocalValue(StyleProperty), DependencyProperty.UnsetValue)) return;
        if (TryFindResource("DefaultSelectorBarItemStyle") is not Style style) return;

        _appliedDefaultStyle = style;
        SetCurrentValue(StyleProperty, style);
    }

    private void Begin()
    {
        Focus();
        SetValue(IsPointerPressedPropertyKey, true);
    }

    private void End(Point point)
    {
        var activate = IsEnabled && point.X >= 0 && point.X <= ActualWidth && point.Y >= 0 && point.Y <= ActualHeight;
        Cancel();
        if (activate) Select();
    }

    private void Cancel()
    {
        CancelMouse();
        CancelTouch();
    }

    private void CancelMouse()
    {
        if (!_mouse) return;
        _mouse = false;
        SetValue(IsPointerPressedPropertyKey, false);
        if (IsMouseCaptured) ReleaseMouseCapture();
    }

    private void CancelTouch()
    {
        var touch = _touch;
        if (touch is null) return;
        _touch = null;
        SetValue(IsPointerPressedPropertyKey, false);
        ReleaseTouchCapture(touch);
    }

    private void OnMouseDown(object sender, MouseButtonEventArgs args)
    {
        if (!IsEnabled || _mouse || _touch is not null) return;
        args.Handled = true;
        if (!CaptureMouse()) return;
        _mouse = true;
        Begin();
    }

    private void OnMouseUp(object sender, MouseButtonEventArgs args)
    {
        if (!_mouse) return;
        End(args.GetPosition(this));
        args.Handled = true;
    }

    private void OnTouchDown(object sender, TouchEventArgs args)
    {
        if (!IsEnabled || _mouse || _touch is not null) return;
        args.Handled = true;
        if (!CaptureTouch(args.TouchDevice)) return;
        _touch = args.TouchDevice;
        Begin();
    }

    private void OnTouchMove(object sender, TouchEventArgs args)
    {
        if (_touch?.Id != args.TouchDevice.Id) return;
        args.Handled = true;
    }

    private void OnTouchUp(object sender, TouchEventArgs args)
    {
        if (_touch?.Id != args.TouchDevice.Id) return;
        End(args.GetTouchPoint(this).Position);
        args.Handled = true;
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs args)
    {
        if (args.Handled || !IsEnabled) return;
        if (args.Key is Key.Enter or Key.Space)
        {
            Select();
            args.Handled = true;
        }
        else if (args.Key is Key.Left or Key.Right && Owner?.MoveFocusFrom(this, args.Key) == true)
        {
            args.Handled = true;
        }
        else if (args.Key == Key.Escape && IsPointerPressed)
        {
            Cancel();
            args.Handled = true;
        }
    }

    private static void OnIsSelectedChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var item = (FluentSelectorBarItem)sender;
        item.Owner?.OnItemIsSelectedChanged(item, (bool)args.NewValue!);
    }

    private bool CanOwnLogicalChild(
        DependencyProperty property,
        object? value,
        object? content,
        IconElement? icon,
        UIElement? child)
    {
        if (value is null) return true;
        if (value is not DependencyObject element || ReferenceEquals(element, this)) return false;
        if (property == ContentProperty && (ReferenceEquals(element, icon) || ReferenceEquals(element, child))) return false;
        if (property == ChildProperty && (ReferenceEquals(element, content) || ReferenceEquals(element, icon))) return false;
        if (property == IconProperty && (ReferenceEquals(element, content) || ReferenceEquals(element, child))) return false;
        return CanOwnChild(element, property);
    }

    private static void OnVisualPropertyChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var item = (FluentSelectorBarItem)sender;
        if (args.Property == IconProperty)
        {
            if (item._publishing) item.SetDesiredValue(IconProperty, args.NewValue);
            else item.PublishIcon(args.NewValue as IconElement);
        }
        else if (args.Property == TextProperty)
        {
            item.SetValue(HasTextPropertyKey, !string.IsNullOrEmpty(item.Text));
        }
        else if (args.Property == ChildProperty)
        {
            if (item._publishing) item.SetDesiredValue(ChildProperty, args.NewValue);
            else item.PublishChild(args.NewValue as UIElement);
        }
    }

    private void PublishIcon(IconElement? icon)
    {
        if (!CanOwnLogicalChild(IconProperty, icon, _content, _icon, _child))
        {
            SetCurrentValue(IconProperty, _icon);
            return;
        }

        if (ReferenceEquals(_icon, icon)) return;
        BeginPublication();
        try
        {
            _desiredIcon = icon;
            PublishLogicalChild(IconProperty, _icon, icon);
        }
        finally
        {
            EndPublication();
        }
    }

    private void PublishChild(UIElement? child)
    {
        if (!CanOwnLogicalChild(ChildProperty, child, _content, _icon, _child))
        {
            SetCurrentValue(ChildProperty, _child);
            return;
        }

        if (ReferenceEquals(_child, child)) return;
        BeginPublication();
        try
        {
            _desiredChild = child;
            PublishLogicalChild(ChildProperty, _child, child);
        }
        finally
        {
            EndPublication();
        }
    }

    private void BeginPublication()
    {
        _desiredContent = _content;
        _desiredIcon = _icon;
        _desiredChild = _child;
        _publishing = true;
    }

    private void EndPublication()
    {
        try
        {
            ReconcilePublication();
        }
        finally
        {
            _publishing = false;
        }
    }

    private void PublishLogicalChild(DependencyProperty property, object? previous, object? current)
    {
        DetachLogicalChild(property, previous);
        if (ReferenceEquals(GetDesiredValue(property), current))
        {
            AttachLogicalChild(property, current!);
        }
        else
        {
            SetCommittedValue(property, null);
        }
    }

    private void AttachLogicalChild(DependencyProperty property, object child)
    {
        SetCommittedValue(property, child);
        try
        {
            AddLogicalChild(child);
        }
        catch
        {
            var attachmentStarted = ReferenceEquals(LogicalTreeHelper.GetParent((DependencyObject)child), this);
            SetCommittedValue(property, null);
            if (attachmentStarted)
            {
                try
                {
                    if (!RunRollback(() => RemoveFailedAttachment((DependencyObject)child)))
                    {
                        SetCommittedValue(property, child);
                    }
                }
                catch
                {
                }
            }

            RestoreDesiredValues();
            throw;
        }
    }

    private void DetachLogicalChild(DependencyProperty property, object? previous)
    {
        if (previous is null) return;
        SetCommittedValue(property, null);
        try
        {
            RemoveLogicalChild(previous);
        }
        catch
        {
            SetCommittedValue(property, previous);
            try
            {
                RunRollback(() => AddLogicalChild(previous));
            }
            catch
            {
            }

            RestoreDesiredValues();
            throw;
        }
    }

    private void RunRollback(Action rollback)
    {
        if (Owner is { } owner && IsLoaded) owner.RunRollbackWithItemUnloaded(this, rollback);
        else rollback();
    }

    private bool RunRollback(Func<bool> rollback)
    {
        if (Owner is { } owner && IsLoaded) return owner.RunRollbackWithItemUnloaded(this, rollback);
        return rollback();
    }

    private bool RemoveFailedAttachment(DependencyObject child)
    {
        EnsureLogicalChild(child);
        try
        {
            RemoveLogicalChild(child);
            return true;
        }
        catch
        {
            EnsureLogicalChild(child);
            try
            {
                RemoveLogicalChild(child);
                return true;
            }
            catch
            {
                EnsureLogicalChild(child);
                return false;
            }
        }
    }

    private void EnsureLogicalChild(DependencyObject child)
    {
        if (IsLogicalChild(child)) return;
        try
        {
            AddLogicalChild(child);
        }
        catch when (child is FrameworkElement { IsLoaded: true } && ReferenceEquals(LogicalTreeHelper.GetParent(child), this))
        {
            AddLogicalChild(child);
        }
    }

    private bool IsLogicalChild(object child) =>
        LogicalTreeHelper.GetChildren(this).Cast<object>().Any(candidate => ReferenceEquals(candidate, child));

    private void RestoreDesiredValues()
    {
        _desiredContent = _content;
        _desiredIcon = _icon;
        _desiredChild = _child;
    }

    private void SetDesiredValue(DependencyProperty property, object? value)
    {
        var desired = GetDesiredValue(property);
        if (ReferenceEquals(desired, value)) return;
        if (!CanOwnLogicalChild(property, value, _desiredContent, _desiredIcon, _desiredChild)) return;

        if (property == ContentProperty) _desiredContent = value;
        else if (property == ChildProperty) _desiredChild = (UIElement?)value;
        else if (property == IconProperty) _desiredIcon = (IconElement?)value;
    }

    private object? GetDesiredValue(DependencyProperty property)
    {
        if (property == ContentProperty) return _desiredContent;
        if (property == ChildProperty) return _desiredChild;
        if (property == IconProperty) return _desiredIcon;
        throw new InvalidOperationException("Unknown SelectorBar item content property.");
    }

    private void SetCommittedValue(DependencyProperty property, object? value)
    {
        if (property == ContentProperty) _content = value;
        else if (property == ChildProperty) _child = (UIElement?)value;
        else if (property == IconProperty) _icon = (IconElement?)value;
        else throw new InvalidOperationException("Unknown SelectorBar item content property.");
    }

    private void ReconcilePublication()
    {
        while (true)
        {
            if (_content is not null && !ReferenceEquals(_content, _desiredContent))
            {
                DetachLogicalChild(ContentProperty, _content);
                continue;
            }

            if (_child is not null && !ReferenceEquals(_child, _desiredChild))
            {
                DetachLogicalChild(ChildProperty, _child);
                continue;
            }

            if (_icon is not null && !ReferenceEquals(_icon, _desiredIcon))
            {
                DetachLogicalChild(IconProperty, _icon);
                continue;
            }

            if (_content is null && _desiredContent is not null)
            {
                AttachLogicalChild(ContentProperty, _desiredContent);
                continue;
            }

            if (_child is null && _desiredChild is not null)
            {
                AttachLogicalChild(ChildProperty, _desiredChild);
                continue;
            }

            if (_icon is null && _desiredIcon is not null)
            {
                AttachLogicalChild(IconProperty, _desiredIcon);
                continue;
            }

            if (_content is not null) EnsureLogicalChild((DependencyObject)_content);
            if (_child is not null) EnsureLogicalChild(_child);
            if (_icon is not null) EnsureLogicalChild(_icon);

            SetValue(HasChildPropertyKey, _child is not null);
            SetValue(HasIconPropertyKey, _icon is not null);
            if (!ReferenceEquals(_inkedIcon, _icon))
            {
                if (_icon is not null) IconInk.Apply(this, _icon);
                _inkedIcon = _icon;
            }

            if (!ReferenceEquals(GetValue(ContentProperty), _desiredContent))
            {
                SetCurrentValue(ContentProperty, _desiredContent);
                continue;
            }

            if (!ReferenceEquals(GetValue(ChildProperty), _desiredChild))
            {
                SetCurrentValue(ChildProperty, _desiredChild);
                continue;
            }

            if (!ReferenceEquals(GetValue(IconProperty), _desiredIcon))
            {
                SetCurrentValue(IconProperty, _desiredIcon);
                continue;
            }

            return;
        }
    }
}
