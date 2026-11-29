using System.Collections;
using System.Reflection;
using System.Windows.Input;
using FluentJalium.Controls;
using FluentJalium.Themes;
using FluentJalium.Tests.Pixel;
using Jalium.UI;
using Jalium.UI.Automation.Peers;
using Jalium.UI.Automation.Provider;
using Jalium.UI.Controls;
using Jalium.UI.Controls.Primitives;
using Jalium.UI.Input;
using Jalium.UI.Media;
using Xunit;

namespace FluentJalium.Tests;

/// <summary>
/// The independent Flyout and radio-menu leaves on Jalium.UI 26.11.0. Every input in this class is synthetic:
/// routed KeyDown, MouseDown or an automation-peer Invoke. None is hardware evidence.
/// </summary>
[Collection(AstraThemeRuntimeCollection.Name)]
public sealed class AstraFlyoutRadioMenuTests
{
    private readonly AstraThemeRuntimeFixture _fixture;

    public AstraFlyoutRadioMenuTests(AstraThemeRuntimeFixture fixture)
    {
        _fixture = fixture;
        _fixture.Run(() =>
        {
            FluentThemeManager.ApplyTheme(FluentThemeVariant.Light);
            FluentThemeManager.ApplyAccent(null);
        });
    }

    [Fact]
    public void Flyout_content_and_style_forward_to_one_private_native_presenter()
    {
        _fixture.Run(() =>
        {
            var first = new Border { Width = 80, Height = 30 };
            var second = new Border { Width = 100, Height = 40 };
            var presenterStyle = new Style(typeof(ContentControl));
            presenterStyle.Setters.Add(new Setter(FrameworkElement.TagProperty, "authored"));
            var flyout = new FluentFlyout { Content = first, FlyoutPresenterStyle = presenterStyle };
            var host = Mount(new Button { Content = "host" }, 140, 36);

            flyout.ShowAt(host);
            try
            {
                PixelHarness.Settle(10);
                Assert.True(flyout.IsOpen);
                var presenter = PresenterOf(first);
                Assert.Equal("FlyoutContentPresenter", presenter.GetType().Name);
                Assert.True(presenter.GetType().IsNestedPrivate);
                Assert.Same(presenterStyle, presenter.Style);
                Assert.Same(first, presenter.Content);
                Assert.Equal(1, CountAncestors(first, "PopupRoot"));
                Assert.DoesNotContain(typeof(FluentFlyout).GetProperties(BindingFlags.Public | BindingFlags.Instance),
                    static property => property.Name != nameof(FluentFlyout.FlyoutPresenterStyle) &&
                                       property.Name.Contains("Presenter", StringComparison.Ordinal));

                flyout.Content = second;
                flyout.FlyoutPresenterStyle = null;
                Assert.Same(second, presenter.Content);
                Assert.Null(presenter.Style);

                flyout.Hide();
                flyout.ShowAt(host);
                Assert.True(ReferenceEquals(presenter, PresenterOf(second)), "reopening created a second presenter");
                Assert.Equal(1, CountAncestors(second, "PopupRoot"));
            }
            finally
            {
                flyout.Hide();
            }
        });
    }

    [Fact]
    public void The_named_flyout_presenter_style_is_the_default_and_adds_no_surface()
    {
        _fixture.Run(() =>
        {
            var content = new Border { Width = 80, Height = 30 };
            var flyout = new FluentFlyout { Content = content };
            var host = Mount(new Button { Content = "host" }, 140, 36);
            flyout.ShowAt(host);
            try
            {
                PixelHarness.Settle(10);
                var presenter = PresenterOf(content);
                var style = FluentThemeManager.GetStyle("DefaultFluentFlyoutPresenterStyle");
                Assert.Same(style, presenter.Style);
                Assert.Equal(typeof(ContentControl), style.TargetType);
                Assert.Equal(HorizontalAlignment.Stretch, presenter.HorizontalContentAlignment);
                Assert.Equal(VerticalAlignment.Stretch, presenter.VerticalContentAlignment);
                Assert.Null(presenter.Template);
                Assert.Null(presenter.Background);
                Assert.Null(presenter.BorderBrush);
            }
            finally
            {
                flyout.Hide();
            }
        });
    }

    [Fact]
    public void Synthetic_escape_from_content_hides_through_the_native_flyout_path()
    {
        _fixture.Run(() =>
        {
            var content = new Button { Content = "inside", Width = 100, Height = 32 };
            var flyout = new FluentFlyout { Content = content };
            var host = Mount(new Button { Content = "host" }, 140, 36);
            var closing = 0;
            var closed = 0;
            flyout.Closing += (_, _) => closing++;
            flyout.Closed += (_, _) => closed++;

            flyout.ShowAt(host);
            try
            {
                PixelHarness.Settle(10);
                Assert.True(content.Focus());
                var escape = RaiseKey(content, Key.Escape);
                Assert.True(escape.Handled);
                Assert.False(flyout.IsOpen);
                Assert.Equal(1, closing);
                // Native 26.11.0 raises Closed from both Hide and the popup's Closed handler.
                Assert.Equal(2, closed);
            }
            finally
            {
                flyout.Hide();
            }
        });
    }

    [Fact]
    public void Radio_menu_items_are_forced_checkable_and_keep_groups_independent()
    {
        _fixture.Run(() =>
        {
            var first = new FluentRadioMenuItem { Header = "first", GroupName = "colors" };
            var second = new FluentRadioMenuItem { Header = "second", GroupName = "colors" };
            var other = new FluentRadioMenuItem { Header = "other", GroupName = "sizes" };
            first.IsCheckable = false;
            second.IsCheckable = false;
            other.IsCheckable = false;

            Assert.True(first.IsCheckable);
            Assert.True(second.IsCheckable);
            Assert.True(other.IsCheckable);
            Assert.False(first.IsChecked);
            Assert.False(second.IsChecked);

            RaiseKey(first, Key.Enter);
            Assert.True(first.IsChecked);
            RaiseKey(other, Key.Enter);
            Assert.True(first.IsChecked);
            Assert.True(other.IsChecked);
            RaiseKey(second, Key.Enter);

            Assert.False(first.IsChecked);
            Assert.True(second.IsChecked);
            Assert.True(other.IsChecked);
        });
    }

    [Fact]
    public void A_selected_radio_menu_item_keeps_its_state_through_native_click_and_command()
    {
        _fixture.Run(() =>
        {
            var first = new FluentRadioMenuItem { Header = "first", GroupName = "colors" };
            var second = new FluentRadioMenuItem { Header = "second", GroupName = "colors" };
            var clicks = 0;
            var commands = 0;
            var checkedEvents = 0;
            var uncheckedEvents = 0;
            first.Click += (_, _) =>
            {
                clicks++;
                Assert.True(first.IsChecked, "Click observed the selected radio item unchecked");
            };
            first.Command = new DelegateCommand(() =>
            {
                commands++;
                Assert.True(first.IsChecked, "Command observed the selected radio item unchecked");
            });
            first.Checked += (_, _) => checkedEvents++;
            first.Unchecked += (_, _) => uncheckedEvents++;

            RaiseKey(first, Key.Enter);
            RaiseKey(first, Key.Enter);
            Assert.True(first.IsChecked);
            Assert.Equal(2, clicks);
            Assert.Equal(2, commands);
            Assert.Equal(1, checkedEvents);
            Assert.Equal(0, uncheckedEvents);

            RaiseKey(second, Key.Enter);
            Assert.False(first.IsChecked);
            Assert.True(second.IsChecked);
            Assert.Equal(1, uncheckedEvents);
        });
    }

    [Fact]
    public void Radio_menu_item_keeps_native_context_menu_closure()
    {
        _fixture.Run(() =>
        {
            var menu = new ContextMenu();
            var item = new FluentRadioMenuItem { Header = "choice", GroupName = "context" };
            menu.Items.Add(item);
            menu.Open(new Point(120, 120));
            try
            {
                Assert.True(menu.IsOpen);
                RaiseKey(item, Key.Enter);
                Assert.True(item.IsChecked);
                Assert.False(menu.IsOpen, "the derived item bypassed native menu closure");
            }
            finally
            {
                menu.IsOpen = false;
            }
        });
    }

    [Fact]
    public void Radio_flyout_items_group_and_reject_user_unchecking_without_losing_click_or_command()
    {
        _fixture.Run(() =>
        {
            var first = new FluentRadioMenuFlyoutItem { Text = "first", GroupName = "colors" };
            var second = new FluentRadioMenuFlyoutItem { Text = "second", GroupName = "colors" };
            var other = new FluentRadioMenuFlyoutItem { Text = "other", GroupName = "sizes" };
            var clicks = 0;
            var commands = 0;
            second.Click += (_, _) =>
            {
                clicks++;
                Assert.True(second.IsChecked);
            };
            second.Command = new DelegateCommand(() =>
            {
                commands++;
                Assert.True(second.IsChecked);
            });

            Invoke(first);
            Invoke(other);
            Invoke(second);
            Assert.False(first.IsChecked);
            Assert.True(second.IsChecked);
            Assert.True(other.IsChecked);

            Invoke(second);
            Assert.True(second.IsChecked, "invoking the selected radio item unchecked it");
            Assert.Equal(2, clicks);
            Assert.Equal(2, commands);

            // WinUI's public IsChecked remains writable; only the user-invocation path rejects unchecking.
            second.IsChecked = false;
            Assert.False(second.IsChecked);
            second.IsChecked = true;
            Assert.True(second.IsChecked);
        });
    }

    [Fact]
    public void Radio_flyout_programmatic_checks_and_group_changes_keep_one_selection()
    {
        _fixture.Run(() =>
        {
            var first = new FluentRadioMenuFlyoutItem { GroupName = "colors" };
            var second = new FluentRadioMenuFlyoutItem { GroupName = "colors" };
            var other = new FluentRadioMenuFlyoutItem { GroupName = "sizes" };

            first.IsChecked = true;
            second.IsChecked = true;
            Assert.False(first.IsChecked);
            Assert.True(second.IsChecked);

            second.GroupName = "sizes";
            other.IsChecked = true;
            Assert.False(second.IsChecked);
            Assert.True(other.IsChecked);
        });
    }

    [Fact]
    public void Radio_flyout_item_keeps_native_keyboard_navigation()
    {
        _fixture.Run(() =>
        {
            var first = new FluentRadioMenuFlyoutItem { Text = "first", GroupName = "navigation" };
            var second = new FluentRadioMenuFlyoutItem { Text = "second", GroupName = "navigation" };
            var third = new FluentRadioMenuFlyoutItem { Text = "third", GroupName = "navigation" };
            var panel = new StackPanel();
            panel.Children.Add(first);
            panel.Children.Add(second);
            panel.Children.Add(third);
            PixelHarness.Build(panel, 240, 120);
            PixelHarness.Settle(10);

            Assert.True(first.Focus());
            Assert.True(RaiseKey(first, Key.Down).Handled);
            Assert.True(second.IsKeyboardFocused);
            Assert.True(RaiseKey(second, Key.End).Handled);
            Assert.True(third.IsKeyboardFocused);
            Assert.True(RaiseKey(third, Key.Home).Handled);
            Assert.True(first.IsKeyboardFocused);
            Assert.True(RaiseKey(first, Key.Space).Handled);
            Assert.True(first.IsChecked);
        });
    }

    [Fact]
    public void Radio_flyout_item_keeps_native_click_command_and_popup_closure()
    {
        _fixture.Run(() =>
        {
            var first = new FluentRadioMenuFlyoutItem { Text = "first", GroupName = "popup", IsChecked = true };
            var second = new FluentRadioMenuFlyoutItem { Text = "second", GroupName = "popup" };
            var flyout = new MenuFlyout();
            flyout.Items.Add(first);
            flyout.Items.Add(second);
            var clicks = 0;
            var commands = 0;
            second.Click += (_, _) => clicks++;
            second.Command = new DelegateCommand(() => commands++);
            var host = Mount(new Button { Content = "host" }, 140, 36);

            flyout.ShowAt(host);
            try
            {
                Assert.True(flyout.IsOpen);
                Invoke(second);
                Assert.False(first.IsChecked);
                Assert.True(second.IsChecked);
                Assert.Equal(1, clicks);
                Assert.Equal(1, commands);
                Assert.False(flyout.IsOpen, "the radio item bypassed native popup-chain closure");
            }
            finally
            {
                flyout.Hide();
            }
        });
    }

    [Fact]
    public void Both_radio_group_maps_hold_weak_references_only()
    {
        _fixture.Run(() =>
        {
            var menuItem = new FluentRadioMenuItem { GroupName = "weak-menu" };
            RaiseKey(menuItem, Key.Enter);
            var flyoutItem = new FluentRadioMenuFlyoutItem { GroupName = "weak-flyout" };
            Invoke(flyoutItem);

            AssertWeakSelection<FluentRadioMenuItem>("weak-menu");
            AssertWeakSelection<FluentRadioMenuFlyoutItem>("weak-flyout");
        });
    }

    [Fact]
    public void Radio_styles_inherit_the_native_rows_without_a_second_content_painter()
    {
        _fixture.Run(() =>
        {
            var menuStyle = FluentThemeManager.GetStyle("DefaultFluentRadioMenuItemStyle");
            var flyoutStyle = FluentThemeManager.GetStyle("DefaultFluentRadioMenuFlyoutItemStyle");
            Assert.Equal(typeof(FluentRadioMenuItem), menuStyle.TargetType);
            Assert.Same(FluentThemeManager.GetStyle("DefaultMenuItemStyle"), menuStyle.BasedOn);
            Assert.Equal(typeof(FluentRadioMenuFlyoutItem), flyoutStyle.TargetType);
            Assert.Same(FluentThemeManager.GetStyle("DefaultToggleMenuFlyoutItemStyle"), flyoutStyle.BasedOn);

            var menuItem = new FluentRadioMenuItem { Header = "menu" };
            Assert.Same(menuStyle, menuItem.Style);
            Assert.Null(menuItem.Template);

            var flyoutItem = Mount(new FluentRadioMenuFlyoutItem { Text = "flyout" }, 240, 38);
            Assert.Same(flyoutStyle, flyoutItem.Style);
            Assert.NotNull(PixelHarness.Named(flyoutItem, "LayoutRoot"));
            Assert.Null(PixelHarness.Named(flyoutItem, "TextBlock"));
            Assert.Null(PixelHarness.Named(flyoutItem, "CheckGlyph"));
        });
    }

    [Fact]
    public void Missing_split_scroller_and_suggestion_types_remain_documented_substitutions()
    {
        _fixture.Run(() =>
        {
            var native = typeof(MenuItem).Assembly;
            var product = typeof(FluentThemeManager).Assembly;
            foreach (var name in new[] { "SplitMenuFlyoutItem", "MenuScroller", "MenuScrollViewer", "AutoSuggestBox" })
            {
                Assert.Null(native.GetType($"Jalium.UI.Controls.{name}", throwOnError: false));
                Assert.Null(product.GetType($"FluentJalium.Controls.{name}", throwOnError: false));
            }

            Assert.Null(Application.Current!.TryFindResource("SplitMenuFlyoutItemButtonDividerBrush"));
            Assert.NotNull(FluentThemeManager.GetStyle("DefaultAutoCompleteBoxStyle"));
        });
    }

    private static void AssertWeakSelection<T>(string groupName) where T : class
    {
        var field = typeof(T).GetField("SelectionMap", BindingFlags.NonPublic | BindingFlags.Static)
            ?? throw new InvalidOperationException($"{typeof(T).Name} has no selection map.");
        var map = Assert.IsAssignableFrom<IDictionary>(field.GetValue(null));
        Assert.IsType<WeakReference<T>>(map[groupName]);
    }

    private static ContentControl PresenterOf(UIElement content)
    {
        for (Visual? current = content.VisualParent; current is not null; current = current.VisualParent)
        {
            if (current is ContentControl presenter && current.GetType().Name == "FlyoutContentPresenter")
            {
                return presenter;
            }
        }

        throw new InvalidOperationException("The flyout content has no private presenter above it.");
    }

    private static int CountAncestors(UIElement element, string typeName)
    {
        var count = 0;
        for (Visual? current = element.VisualParent; current is not null; current = current.VisualParent)
        {
            if (current.GetType().Name == typeName)
            {
                count++;
            }
        }

        return count;
    }

    private static T Mount<T>(T element, int width, int height) where T : FrameworkElement
    {
        PixelHarness.Build(element, width, height);
        PixelHarness.Settle(10);
        return element;
    }

    private static void Invoke(MenuFlyoutItem item) =>
        ((IInvokeProvider)new MenuFlyoutItemAutomationPeer(item)).Invoke();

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

    private sealed class DelegateCommand(Action action) : ICommand
    {
        public event EventHandler? CanExecuteChanged
        {
            add { }
            remove { }
        }

        public bool CanExecute(object? parameter) => true;
        public void Execute(object? parameter) => action();
    }

    private sealed class TestPresentationSource : PresentationSource
    {
        public override Visual? RootVisual { get; set; }
        public override bool IsDisposed => false;
        protected override Jalium.UI.Media.CompositionTarget? GetCompositionTargetCore() => null;
    }
}
