using System.Collections.ObjectModel;
using FluentJalium.Controls;
using FluentJalium.Tests.Pixel;
using FluentJalium.Themes;
using Jalium.UI;
using Jalium.UI.Controls;
using Jalium.UI.Controls.Primitives;
using Jalium.UI.Input;
using Jalium.UI.Markup;
using Jalium.UI.Media;
using ShapePath = Jalium.UI.Shapes.Path;

namespace FluentJalium.Tests;

/// <summary>
/// Contract tests for the non-virtualizing Astra ItemsView foundation. Input is synthetic routed input; these tests
/// are not hardware panning or full WinUI factory/virtualization evidence.
/// </summary>
[Collection(AstraThemeRuntimeCollection.Name)]
public sealed class AstraItemsViewTests
{
    private readonly AstraThemeRuntimeFixture _fixture;

    public AstraItemsViewTests(AstraThemeRuntimeFixture fixture)
    {
        _fixture = fixture;
        _fixture.Run(() =>
        {
            FluentThemeManager.ApplyTheme(FluentThemeVariant.Light);
            FluentThemeManager.ApplyAccent(null);
        });
    }

    [Fact]
    public void Defaults_and_realization_use_native_items_ownership()
    {
        _fixture.Run(() =>
        {
            var source = new[] { "first", "second" };
            var template = new DataTemplate();
            template.SetVisualTree(() => new SizedBorder(40, 20));
            var view = Host(source);
            view.ItemTemplate = template;
            PixelHarness.Settle(4);

            Assert.Equal(ItemsViewSelectionMode.Single, view.SelectionMode);
            Assert.Equal(Orientation.Vertical, Assert.IsType<FluentStackLayout>(view.Layout).Orientation);
            Assert.Equal(typeof(FluentLayoutPanel), view.ItemsPanel!.PanelType);
            Assert.Equal(-1, view.SelectedIndex);
            Assert.Null(view.SelectedItem);
            Assert.Empty(view.SelectedItems);
            Assert.Equal(-1, view.CurrentItemIndex);
            Assert.False(view.IsItemInvokedEnabled);

            var first = Choice(view, 0);
            var second = Choice(view, 1);
            Assert.NotSame(first, second);
            Assert.Equal(source[0], first.DataContext);
            Assert.Equal(source[0], first.Content);
            Assert.Same(template, first.ContentTemplate);
            Assert.Same(view, ItemsControl.ItemsControlFromItemContainer(first));
            Assert.Same(source[0], view.ItemContainerGenerator.ItemFromContainer(first));
            Assert.Equal(0, view.GetElementIndex(first));
            Assert.Equal(1, view.GetElementIndex(second));
            Assert.NotNull(PixelHarness.Descendant<SizedBorder>(first));
            Assert.IsType<FluentLayoutPanel>(PixelHarness.Descendant<FluentLayoutPanel>(view));
            Assert.False(PixelHarness.Descendant<FluentLayoutPanel>(view) is IScrollInfo);
        });
    }

    [Fact]
    public void Layout_replacement_repositions_existing_containers()
    {
        _fixture.Run(() =>
        {
            var view = Host(["a", "b"]);
            var first = Choice(view, 0);
            var second = Choice(view, 1);
            view.Layout = new FluentStackLayout { Orientation = Orientation.Horizontal, Spacing = 7 };
            PixelHarness.Settle(4);

            Assert.Same(first, Choice(view, 0));
            Assert.Same(second, Choice(view, 1));
            Assert.True(second.TranslatePoint(new Point(), view).X > first.TranslatePoint(new Point(), view).X);
            Assert.Equal(first.TranslatePoint(new Point(), view).Y, second.TranslatePoint(new Point(), view).Y, 1);
        });
    }

    [Fact]
    public void Custom_ItemsPanel_replaces_the_FluentLayoutPanel_route()
    {
        _fixture.Run(() =>
        {
            var view = Host(["a", "b"]);
            var old = Choice(view, 0);
            view.ItemsPanel = new ItemsPanelTemplate { PanelType = typeof(StackPanel) };
            PixelHarness.Settle(4);

            var panel = Assert.IsType<StackPanel>(PixelHarness.Descendant<StackPanel>(view));
            Assert.NotSame(old, Choice(view, 0));
            Assert.Equal(2, panel.Children.Count);
        });
    }

    [Fact]
    public void Duplicate_items_are_selected_by_occurrence_and_synchronize_both_ways()
    {
        _fixture.Run(() =>
        {
            var view = Host(["same", "same", "third"], ItemsViewSelectionMode.Multiple);
            view.Select(0);
            view.Select(1);
            PixelHarness.Settle(4);

            Assert.Equal(0, view.SelectedIndex);
            Assert.Equal("same", view.SelectedItem);
            Assert.Equal(new object?[] { "same", "same" }, view.SelectedItems);
            Assert.True(Choice(view, 0).IsSelected);
            Assert.True(Choice(view, 1).IsSelected);

            Choice(view, 1).IsSelected = false;
            Assert.Equal(0, view.SelectedIndex);
            Assert.Single(view.SelectedItems);

            Choice(view, 1).IsSelected = true;
            Assert.Equal(new object?[] { "same", "same" }, view.SelectedItems);
            Choice(view, 0).IsSelected = false;
            Assert.Equal(1, view.SelectedIndex);
            Assert.True(Choice(view, 1).IsSelected);
            Assert.False(Choice(view, 0).IsSelected);
        });
    }

    [Fact]
    public void Selection_modes_enforce_their_invariants()
    {
        _fixture.Run(() =>
        {
            var single = Host(["a", "b", "c"]);
            single.Select(0);
            single.Select(2);
            Assert.Equal(new object?[] { "c" }, single.SelectedItems);

            // SelectionModel permits programmatic multi-selection in Single; it is user policy, not a model cap.
            single.SelectAll();
            Assert.Equal(3, single.SelectedItems.Count);
            single.SelectionMode = ItemsViewSelectionMode.Multiple;
            single.SelectionMode = ItemsViewSelectionMode.Single;
            Assert.Equal(new object?[] { "a" }, single.SelectedItems);

            var multiple = Host(["a", "b", "c"], ItemsViewSelectionMode.Multiple);
            multiple.Select(0);
            multiple.Select(2);
            Assert.Equal(new object?[] { "a", "c" }, multiple.SelectedItems);
            multiple.SelectionMode = ItemsViewSelectionMode.None;
            multiple.Select(1);
            multiple.SelectAll();
            multiple.InvertSelection();
            Assert.Empty(multiple.SelectedItems);
            Assert.All(Choices(multiple), container => Assert.False(container.IsSelected));
        });
    }

    [Fact]
    public void SelectedItem_and_SelectedIndex_setters_replace_selection()
    {
        _fixture.Run(() =>
        {
            var view = Host(["a", "b", "c"], ItemsViewSelectionMode.Multiple);
            view.SelectAll();
            view.SelectedIndex = 1;
            Assert.Equal(new object?[] { "b" }, view.SelectedItems);
            Assert.True(Choice(view, 1).IsSelected);

            view.SelectedItem = "c";
            Assert.Equal(2, view.SelectedIndex);
            Assert.Equal(new object?[] { "c" }, view.SelectedItems);
            Assert.True(Choice(view, 2).IsSelected);

            view.SelectedItem = null;
            Assert.Equal(-1, view.SelectedIndex);
            Assert.Empty(view.SelectedItems);
            view.SelectedIndex = 99;
            Assert.Empty(view.SelectedItems);
            Assert.Throws<ArgumentOutOfRangeException>(() => view.Select(99));
        });
    }

    [Fact]
    public void Selection_methods_raise_occurrence_aware_added_and_removed_items()
    {
        _fixture.Run(() =>
        {
            var view = Host(["same", "same", "third"], ItemsViewSelectionMode.Multiple);
            var changes = new List<(object?[] Added, object?[] Removed)>();
            view.SelectionChanged += (_, args) => changes.Add((args.AddedItems.Cast<object?>().ToArray(),
                args.RemovedItems.Cast<object?>().ToArray()));

            view.Select(0);
            view.Select(1);
            view.Deselect(0);
            view.SelectAll();
            view.InvertSelection();
            view.Select(0);
            view.DeselectAll();

            Assert.Equal(new[]
            {
                "added=same;removed=",
                "added=same;removed=",
                "added=;removed=same",
                "added=same,third;removed=",
                "added=;removed=same,same,third",
                "added=same;removed=",
                "added=;removed=same",
            }, changes.Select(change =>
                $"added={string.Join(",", change.Added)};removed={string.Join(",", change.Removed)}"));
        });
    }

    [Fact]
    public void Observable_changes_remap_selection_current_item_and_anchor()
    {
        _fixture.Run(() =>
        {
            var source = new ObservableCollection<string> { "a", "b", "c", "d" };
            var view = Host(source, ItemsViewSelectionMode.Extended);
            var changes = 0;
            view.SelectionChanged += (_, _) => changes++;
            view.Select(1);
            view.Select(3);
            Choice(view, 1).Focus();
            changes = 0;

            source.Insert(0, "zero");
            PixelHarness.Settle(4);
            Assert.Equal(2, view.SelectedIndex);
            Assert.Equal(new object?[] { "b", "d" }, view.SelectedItems);
            Assert.Equal(2, view.CurrentItemIndex);
            Assert.Equal(0, changes);

            source.RemoveAt(0);
            PixelHarness.Settle(4);
            Assert.Equal(1, view.SelectedIndex);
            Assert.Equal(new object?[] { "b", "d" }, view.SelectedItems);
            Assert.Equal(0, changes);

            source.Move(1, 3);
            PixelHarness.Settle(4);
            Assert.Equal(new[] { "a", "c", "d", "b" }, source);
            Assert.Equal(new object?[] { "d", "b" }, view.SelectedItems);
            Assert.Equal(new[] { 2, 3 }, Enumerable.Range(0, source.Count).Where(view.IsSelected));
            Assert.Equal(0, changes);

            // Move maps b from 1 to 3 and d from 3 to 2; replace the selected d occurrence.
            source[2] = "replacement";
            PixelHarness.Settle(4);
            Assert.Equal(new object?[] { "b" }, view.SelectedItems);
            Assert.Equal(1, changes);
            Assert.Equal(3, view.CurrentItemIndex);

            source.Clear();
            PixelHarness.Settle(4);
            Assert.Empty(view.SelectedItems);
            Assert.Equal(-1, view.SelectedIndex);
            Assert.Equal(-1, view.CurrentItemIndex);
            Assert.Equal(2, changes);
        });
    }

    [Fact]
    public void Extended_pointer_ranges_replace_toggle_and_preserve_selected_items()
    {
        _fixture.Run(() =>
        {
            var view = Host(["a", "b", "c", "d"], ItemsViewSelectionMode.Extended);
            Activate(Choice(view, 1), ModifierKeys.None);
            Activate(Choice(view, 3), ModifierKeys.Shift);
            Assert.Equal(new object?[] { "b", "c", "d" }, view.SelectedItems);

            Activate(Choice(view, 1), ModifierKeys.Control);
            Assert.Equal(new object?[] { "c", "d" }, view.SelectedItems);
            Activate(Choice(view, 0), ModifierKeys.Shift | ModifierKeys.Control);
            Assert.Equal(new object?[] { "a", "b", "c", "d" }, view.SelectedItems);

            // Normal interaction on an already-selected item preserves a multi-selection in Extended mode.
            Activate(Choice(view, 3), ModifierKeys.None);
            Assert.Equal(4, view.SelectedItems.Count);
        });
    }

    [Fact]
    public void Own_containers_import_preselection_and_release_their_host_on_removal()
    {
        _fixture.Run(() =>
        {
            var first = new FluentItemContainer
            {
                Child = new Border { Width = 20, Height = 10 },
                IsSelected = true,
            };
            var source = new ObservableCollection<FluentItemContainer> { first, new FluentItemContainer() };
            var view = Host(source, ItemsViewSelectionMode.Multiple);

            Assert.Same(first, Choice(view, 0));
            Assert.Equal(0, view.SelectedIndex);
            Assert.True(first.IsSelected);
            Assert.True(first.IsMultiSelect);
            Assert.Same(view, ItemsControl.ItemsControlFromItemContainer(first));

            source.Remove(first);
            PixelHarness.Settle(4);
            Assert.Null(ItemsControl.ItemsControlFromItemContainer(first));
            Assert.Null(first.Owner);
            Assert.False(first.IsSelected);
            Assert.False(first.IsMultiSelect);
            Assert.False(first.IsPointerPressed);

            first.IsSelected = true;
            Assert.Equal(-1, view.SelectedIndex);
            Assert.Empty(view.SelectedItems);
        });
    }

    [Fact]
    public void Full_refresh_detaches_old_containers_and_pushes_selection_to_new_ones()
    {
        _fixture.Run(() =>
        {
            var view = new TrackingItemsView { SelectionMode = ItemsViewSelectionMode.Single };
            AddStyles(view);
            view.ItemsSource = new object?[] { "a", "b", "c" };
            Build(view);
            view.Select(1);
            var old = Choice(view, 1);
            Assert.True(old.IsSelected);

            view.Rebuild();
            PixelHarness.Settle(4);
            var current = Choice(view, 1);
            Assert.NotSame(old, current);
            Assert.Null(old.Owner);
            Assert.False(old.IsSelected);
            Assert.True(current.IsSelected);
            Assert.Equal(1, view.SelectedIndex);

            old.IsSelected = true;
            Assert.Equal(new object?[] { "b" }, view.SelectedItems);
            Assert.True(current.IsSelected);
            Assert.True(view.PrepareCount >= 6);
        });
    }

    [Theory]
    [InlineData(PointerDeviceType.Mouse)]
    [InlineData(PointerDeviceType.Touch)]
    [InlineData(PointerDeviceType.Pen)]
    public void Pointer_press_release_selects_without_capture(PointerDeviceType device)
    {
        _fixture.Run(() =>
        {
            var view = Host(["a", "b"]);
            var container = Choice(view, 1);
            RaisePointer(container, UIElement.PointerDownEvent, device, inContact: true,
                PointerUpdateKind.LeftButtonPressed);
            Assert.True(container.IsPointerPressed);
            Assert.False(container.IsMouseCaptured);

            RaisePointer(container, UIElement.PointerUpEvent, device, inContact: device == PointerDeviceType.Mouse,
                PointerUpdateKind.LeftButtonReleased);
            Assert.False(container.IsPointerPressed);
            Assert.False(container.IsMouseCaptured);
            Assert.Equal(1, view.SelectedIndex);
            Assert.True(container.IsSelected);
            Assert.Equal(1, view.CurrentItemIndex);
        });
    }

    [Fact]
    public void Right_button_cancel_and_disabled_containers_do_not_activate()
    {
        _fixture.Run(() =>
        {
            var view = Host(["a", "b"]);
            var container = Choice(view, 0);
            RaisePointer(container, UIElement.PointerDownEvent, PointerDeviceType.Mouse, inContact: true,
                PointerUpdateKind.RightButtonPressed);
            RaisePointer(container, UIElement.PointerUpEvent, PointerDeviceType.Mouse, inContact: true,
                PointerUpdateKind.RightButtonReleased);
            Assert.Equal(-1, view.SelectedIndex);

            RaisePointer(container, UIElement.PointerDownEvent, PointerDeviceType.Touch, inContact: true,
                PointerUpdateKind.LeftButtonPressed);
            Assert.True(container.IsPointerPressed);
            RaisePointer(container, UIElement.PointerCancelEvent, PointerDeviceType.Touch, inContact: false,
                PointerUpdateKind.Other);
            Assert.False(container.IsPointerPressed);
            Assert.Equal(-1, view.SelectedIndex);

            container.IsEnabled = false;
            RaisePointer(container, UIElement.PointerDownEvent, PointerDeviceType.Mouse, inContact: true,
                PointerUpdateKind.LeftButtonPressed);
            RaisePointer(container, UIElement.PointerUpEvent, PointerDeviceType.Mouse, inContact: true,
                PointerUpdateKind.LeftButtonReleased);
            Assert.False(container.IsPointerPressed);
            Assert.Equal(-1, view.SelectedIndex);
        });
    }

    [Fact]
    public void Keyboard_navigation_moves_current_focus_and_selection()
    {
        _fixture.Run(() =>
        {
            var view = Host(["a", "b", "c", "d"]);
            var first = Choice(view, 0);
            Assert.True(first.Focus());
            Assert.Equal(0, view.CurrentItemIndex);
            Assert.Equal(-1, view.SelectedIndex);

            RaiseKey(first, Key.Down);
            var second = Choice(view, 1);
            Assert.True(second.IsKeyboardFocused);
            Assert.Equal(1, view.CurrentItemIndex);
            Assert.Equal(1, view.SelectedIndex);

            RaiseKey(second, Key.End);
            Assert.True(Choice(view, 3).IsKeyboardFocused);
            Assert.Equal(3, view.SelectedIndex);
            RaiseKey(Choice(view, 3), Key.Home);
            Assert.True(first.IsKeyboardFocused);
            Assert.Equal(0, view.SelectedIndex);
            RaiseKey(first, Key.PageDown);
            Assert.Equal(3, view.SelectedIndex);
            RaiseKey(Choice(view, 3), Key.PageUp);
            Assert.Equal(0, view.SelectedIndex);
        });
    }

    [Fact]
    public void Keyboard_focus_entry_moves_current_without_selecting_until_navigation()
    {
        _fixture.Run(() =>
        {
            var view = Host(["a", "b", "c", "d"], ItemsViewSelectionMode.Extended);
            var first = Choice(view, 0);
            Keyboard.ClearFocus();
            Assert.True(first.Focus());
            Assert.Equal(0, view.CurrentItemIndex);
            Assert.Empty(view.SelectedItems);

            RaiseKey(first, Key.Down);
            Assert.Equal(1, view.CurrentItemIndex);
            Assert.Equal(new object?[] { "b" }, view.SelectedItems);
            Assert.True(Choice(view, 1).IsKeyboardFocused);
        });
    }

    [Fact]
    public void Invocation_is_separate_from_selection_and_obeys_mode_and_enabled_gates()
    {
        _fixture.Run(() =>
        {
            var view = Host(["a", "b"]);
            var clicks = new List<FluentItemsViewItemInvokedEventArgs>();
            var invocations = new List<FluentItemsViewItemInvokedEventArgs>();
            view.ItemClick += (_, args) => clicks.Add(args);
            view.ItemInvoked += (_, args) => invocations.Add(args);
            var container = Choice(view, 0);

            Activate(container, ModifierKeys.None);
            RaiseKey(container, Key.Space);
            Assert.Empty(clicks);
            Assert.Empty(invocations);

            view.IsItemInvokedEnabled = true;
            RaiseKey(container, Key.Enter);
            Assert.Single(clicks);
            Assert.Single(invocations);
            Assert.Equal("a", clicks[0].InvokedItem);
            Assert.Equal(0, clicks[0].ItemIndex);
            RaiseKey(container, Key.Space);
            Assert.Single(clicks);

            var none = Host(["x", "y"], ItemsViewSelectionMode.None);
            none.IsItemInvokedEnabled = true;
            var noneClicks = 0;
            var noneInvocations = 0;
            none.ItemClick += (_, _) => noneClicks++;
            none.ItemInvoked += (_, _) => noneInvocations++;
            var target = Choice(none, 1);
            Activate(target, ModifierKeys.None);
            Assert.Equal(1, noneClicks);
            Assert.Equal(1, noneInvocations);
            Assert.Equal(1, none.CurrentItemIndex);
            Assert.Empty(none.SelectedItems);
        });
    }

    [Fact]
    public void Named_styles_parts_and_triggers_reach_realized_containers()
    {
        _fixture.Run(() =>
        {
            var view = Host(["a", "b"], ItemsViewSelectionMode.Multiple);
            Assert.Same(view.TryFindResource("AstraFluentItemsViewStyle"), view.Style);
            Assert.IsType<ScrollViewer>(PixelHarness.Named(view, "ScrollViewer"));
            Assert.False(Assert.IsType<ScrollViewer>(PixelHarness.Named(view, "ScrollViewer")).CanContentScroll);
            Assert.IsType<ItemsPresenter>(PixelHarness.Named(view, "ItemsPresenter"));

            var container = Choice(view, 0);
            Assert.IsType<Grid>(PixelHarness.Named(container, "ContainerRoot"));
            Assert.IsType<ContentPresenter>(PixelHarness.Named(container, "PART_ContentPresenter"));
            var indicator = Assert.IsType<Border>(PixelHarness.Named(container, "SelectionIndicator"));
            var glyph = Assert.IsType<ShapePath>(PixelHarness.Named(container, "SelectionGlyph"));
            Assert.Equal(0d, indicator.Opacity);

            container.IsSelected = true;
            PixelHarness.Settle(4);
            Assert.Equal(1d, indicator.Opacity);
            Assert.Equal(Visibility.Visible, glyph.Visibility);
            Assert.True(container.IsMultiSelect);
            Assert.Same(Application.Current!.TryFindResource("ListViewItemSelectionIndicatorBrush"), indicator.Background);
        });
    }

    [Fact]
    public void Application_style_and_explicit_null_are_not_replaced()
    {
        _fixture.Run(() =>
        {
            var applicationStyle = new Style(typeof(FluentItemsView));
            var styled = new FluentItemsView { Style = applicationStyle };
            AddStyles(styled);
            Build(styled);
            Assert.Same(applicationStyle, styled.Style);

            var unstyled = new FluentItemsView { Style = null };
            AddStyles(unstyled);
            Build(unstyled);
            Assert.Null(unstyled.Style);
        });
    }

    private static FluentItemsView Host(
        IEnumerable<object?>? items,
        ItemsViewSelectionMode mode = ItemsViewSelectionMode.Single,
        double width = 240,
        double height = 160)
    {
        var view = new FluentItemsView { SelectionMode = mode, Width = width, Height = height };
        AddStyles(view);
        view.ItemsSource = items;
        Build(view);
        return view;
    }

    private static void Build(FluentItemsView view) => PixelHarness.Build(view, 240, 160);

    private static void AddStyles(FluentItemsView view)
    {
        if (Application.Current?.TryFindResource("AstraFluentItemsViewStyle") is not null)
        {
            return;
        }

        using var stream = typeof(FluentThemeManager).Assembly.GetManifestResourceStream("Styles/ItemsView.jalxaml")
            ?? throw new InvalidOperationException("Missing Styles/ItemsView.jalxaml embedded resource.");
        var dictionary = XamlReader.Load(stream) as ResourceDictionary
            ?? throw new InvalidOperationException("ItemsView.jalxaml is not a ResourceDictionary.");
        view.Resources.MergedDictionaries.Add(dictionary);
    }

    private static FluentItemContainer Choice(FluentItemsView view, int index) =>
        view.ContainerFromIndex(index) ?? throw new InvalidOperationException($"No realized container for index {index}.");

    private static List<FluentItemContainer> Choices(FluentItemsView view) =>
        Enumerable.Range(0, view.Items.Count).Select(index => Choice(view, index)).ToList();

    private static void Activate(FluentItemContainer container, ModifierKeys modifiers)
    {
        RaisePointer(container, UIElement.PointerDownEvent, PointerDeviceType.Mouse, inContact: true,
            PointerUpdateKind.LeftButtonPressed, modifiers);
        RaisePointer(container, UIElement.PointerUpEvent, PointerDeviceType.Mouse, inContact: true,
            PointerUpdateKind.LeftButtonReleased, modifiers);
    }

    private static void RaisePointer(
        UIElement element,
        RoutedEvent routedEvent,
        PointerDeviceType device,
        bool inContact,
        PointerUpdateKind update,
        ModifierKeys modifiers = ModifierKeys.None)
    {
        var properties = new PointerPointProperties
        {
            IsLeftButtonPressed = update != PointerUpdateKind.LeftButtonReleased &&
                                   update != PointerUpdateKind.RightButtonReleased,
            IsRightButtonPressed = update is PointerUpdateKind.RightButtonPressed or PointerUpdateKind.RightButtonReleased,
            PointerUpdateKind = update,
            IsPrimary = true,
        };
        var point = new PointerPoint(7, new Point(10, 10), device, inContact, properties, 0) { SourceElement = element };
        PointerEventArgs args;
        if (ReferenceEquals(routedEvent, UIElement.PointerDownEvent))
        {
            args = new PointerDownEventArgs(point, modifiers, 0);
        }
        else if (ReferenceEquals(routedEvent, UIElement.PointerUpEvent))
        {
            args = new PointerUpEventArgs(point, modifiers, 0);
        }
        else if (ReferenceEquals(routedEvent, UIElement.PointerCancelEvent))
        {
            args = new PointerCancelEventArgs(point, modifiers, 0);
        }
        else
        {
            throw new ArgumentException("Unsupported pointer routed event.", nameof(routedEvent));
        }

        args.RoutedEvent = routedEvent;
        args.Source = element;
        element.RaiseEvent(args);
    }

    private static KeyEventArgs RaiseKey(UIElement element, Key key)
    {
        var args = new KeyEventArgs(Keyboard.PrimaryDevice, new TestPresentationSource(), 0, key)
        {
            RoutedEvent = Keyboard.KeyDownEvent,
            Source = element,
        };
        element.RaiseEvent(args);
        return args;
    }

    private sealed class TrackingItemsView : FluentItemsView
    {
        public int PrepareCount { get; private set; }

        protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
        {
            base.PrepareContainerForItemOverride(element, item);
            if (element is FluentItemContainer)
            {
                PrepareCount++;
            }
        }

        public void Rebuild() => RefreshItems();
    }

    private sealed class SizedBorder(double width, double height) : Border
    {
        protected override Size MeasureOverride(Size availableSize) => new Size(width, height);
    }

    private sealed class TestPresentationSource : PresentationSource
    {
        public override Visual? RootVisual { get; set; }
        public override bool IsDisposed => false;
        protected override Jalium.UI.Media.CompositionTarget? GetCompositionTargetCore() => null;
    }
}
