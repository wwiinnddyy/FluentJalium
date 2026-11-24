using System.Reflection;
using FluentJalium.Controls.Navigation;
using FluentJalium.Gallery;
using FluentJalium.Localization;
using FluentJalium.Tests.Pixel;
using FluentJalium.Themes;
using Jalium.UI;
using Jalium.UI.Automation;
using Jalium.UI.Automation.Peers;
using Jalium.UI.Automation.Provider;
using Jalium.UI.Controls;
using Jalium.UI.Input;
using Jalium.UI.Markup;
using Jalium.UI.Media;
using Rectangle = Jalium.UI.Shapes.Rectangle;

namespace FluentJalium.Tests;

[Collection(AstraThemeRuntimeCollection.Name)]
public sealed class AstraSelectorBarTests : IDisposable
{
    private static readonly Color White = Color.FromRgb(0xFF, 0xFF, 0xFF);
    private readonly AstraThemeRuntimeFixture _fixture;
    private readonly List<FluentSelectorBarItem> _inputItems = [];
    private readonly List<TouchDevice> _touchDevices = [];

    public AstraSelectorBarTests(AstraThemeRuntimeFixture fixture)
    {
        _fixture = fixture;
        _fixture.Run(() =>
        {
            FluentThemeManager.ApplyTheme(FluentThemeVariant.Light);
            FluentThemeManager.ApplyAccent(null);
        });
    }

    public void Dispose()
    {
        _fixture.Run(() =>
        {
            foreach (var item in _inputItems)
            {
                if (item.IsMouseCaptured) item.ReleaseMouseCapture();
                FocusManager.SetFocusedElement(item, null);
            }

            foreach (var touch in _touchDevices)
            {
                if (!touch.IsActive) continue;
                var deactivate = typeof(TouchDevice).GetMethod(
                    "DeactivateForManager", BindingFlags.Instance | BindingFlags.NonPublic)
                    ?? throw new InvalidOperationException("The runtime touch device no longer exposes manager deactivation.");
                deactivate.Invoke(touch, null);
            }

            Keyboard.ClearFocus();

            // Synthetic keyboard input changes process-wide focus cues. A mouse preview restores pointer mode
            // without activating a selector item or leaving the last test's selection behind.
            RaiseMouse(new Button(), UIElement.PreviewMouseDownEvent);
        });
    }

    [Theory]
    [InlineData(FluentThemeVariant.Light)]
    [InlineData(FluentThemeVariant.Dark)]
    public void Both_themes_publish_the_selector_surface_and_metric_rows(FluentThemeVariant variant)
    {
        _fixture.Run(() =>
        {
            FluentThemeManager.ApplyTheme(variant);
            foreach (var key in new[]
                     {
                         "SelectorBarBackground", "SelectorBarItemPillFill", "SelectorBarItemDisabledPillFill",
                         "SelectorBarItemBorderBrush", "SelectorBarItemBorderBrushPointerOver", "SelectorBarItemBorderBrushSelected",
                         "SelectorBarItemBorderBrushPressed", "SelectorBarItemBorderBrushDisabled", "SelectorBarItemForeground",
                         "SelectorBarItemForegroundPointerOver", "SelectorBarItemForegroundSelected", "SelectorBarItemForegroundPressed",
                         "SelectorBarItemForegroundDisabled", "SelectorBarItemBackground", "SelectorBarItemBackgroundPointerOver",
                         "SelectorBarItemBackgroundSelected", "SelectorBarItemBackgroundPressed", "SelectorBarItemBackgroundDisabled",
                     })
            {
                Assert.IsType<SolidColorBrush>(Resource(key));
            }

            Assert.Equal(new Thickness(0, 4), Resource("SelectorBarPadding"));
            Assert.Equal(new Thickness(12, 10, 12, 7), Resource("SelectorBarItemPadding"));
            Assert.Equal(new Thickness(-2, 0), Resource("SelectorBarItemIconVisualMargin"));
        });
    }

    [Fact]
    public void The_implicit_styles_realize_the_host_and_direct_item_containers()
    {
        _fixture.Run(() =>
        {
            var first = new FluentSelectorBarItem { Text = "First" };
            var second = new FluentSelectorBarItem { Text = "Second" };
            var bar = Bar(first, second);

            Assert.Same(Resource("DefaultSelectorBarStyle"), bar.Style);
            Assert.Same(Resource("DefaultSelectorBarItemStyle"), first.Style);
            Assert.IsType<Border>(Part(bar, "PART_Root"));
            Assert.IsType<ScrollViewer>(PixelHarness.Descendant<ScrollViewer>(bar));
            Assert.NotNull(bar.ItemsView);
            Assert.Equal(2, bar.ItemsView.Items.Count);
            Assert.Same(first, PixelHarness.Descendant<FluentSelectorBarItem>(bar.ItemsView));
            Assert.IsType<Grid>(Part(first, "PART_ContainerRoot"));
            Assert.IsType<Rectangle>(Part(first, "PART_CommonVisual"));
            Assert.IsType<ContentControl>(Part(first, "PART_IconVisual"));
            Assert.IsType<TextBlock>(Part(first, "PART_TextVisual"));
            Assert.IsType<ContentPresenter>(Part(first, "PART_ChildVisual"));
            Assert.IsType<Rectangle>(Part(first, "PART_SelectionVisual"));
            Assert.Equal(2, VisualChildren(bar.ItemsView).OfType<FluentSelectorBarItem>().Count());
        });
    }

    [Fact]
    public void An_app_style_and_an_explicit_null_are_not_replaced()
    {
        _fixture.Run(() =>
        {
            var appStyle = new Style(typeof(FluentSelectorBar));
            var styled = new FluentSelectorBar { Style = appStyle };
            Mount(styled);
            Assert.Same(appStyle, styled.Style);

            var unstyled = new FluentSelectorBar { Style = null };
            Mount(unstyled);
            Assert.Null(unstyled.Style);
            Assert.NotSame(Resource("DefaultSelectorBarStyle"), unstyled.Style);
        });
    }

    [Fact]
    public void Icon_text_and_child_have_independent_visibility_and_content()
    {
        _fixture.Run(() =>
        {
            var child = new Border { Width = 20, Height = 10, Background = new SolidColorBrush(Color.FromRgb(0x12, 0x34, 0x56)) };
            var item = new FluentSelectorBarItem { Child = child };
            Bar(item);

            Assert.False(item.HasIcon);
            Assert.False(item.HasText);
            Assert.True(item.HasChild);
            Assert.Equal(Visibility.Collapsed, Part(item, "PART_IconVisual").Visibility);
            Assert.Equal(Visibility.Collapsed, Part(item, "PART_TextVisual").Visibility);
            Assert.Equal(Visibility.Visible, Part(item, "PART_ChildVisual").Visibility);
            Assert.Same(child, ((ContentPresenter)Part(item, "PART_ChildVisual")).Content);
            Assert.Same(child, PixelHarness.Descendant<Border>(Part(item, "PART_ChildVisual")));
            Assert.Equal(new Thickness(0), ((ContentPresenter)Part(item, "PART_ChildVisual")).Margin);

            item.Icon = new SymbolIcon { Symbol = Symbol.Home };
            item.Text = "Home";
            PixelHarness.Settle(20);

            Assert.True(item.HasIcon);
            Assert.True(item.HasText);
            Assert.Equal(Visibility.Visible, Part(item, "PART_IconVisual").Visibility);
            Assert.Equal(Visibility.Visible, Part(item, "PART_TextVisual").Visibility);
            Assert.Equal(new Thickness(8, 0, 0, 0), ((TextBlock)Part(item, "PART_TextVisual")).Margin);
            Assert.Equal(new Thickness(8, 0, 0, 0), ((ContentPresenter)Part(item, "PART_ChildVisual")).Margin);
        });
    }

    [Fact]
    public void A_foreign_child_or_icon_cannot_replace_an_owned_logical_child()
    {
        _fixture.Run(() =>
        {
            var originalChild = new Border();
            var item = new FluentSelectorBarItem { Child = originalChild };
            var foreignChildHost = new StackPanel();
            var foreignChild = new Border();
            foreignChildHost.Children.Add(foreignChild);

            item.Child = foreignChild;

            Assert.Same(originalChild, item.Child);
            Assert.Same(item, LogicalTreeHelper.GetParent(originalChild));
            Assert.Same(foreignChildHost, LogicalTreeHelper.GetParent(foreignChild));

            var originalIcon = new SymbolIcon { Symbol = Symbol.Home };
            item.Icon = originalIcon;
            var foreignIconHost = new StackPanel();
            var foreignIcon = new SymbolIcon { Symbol = Symbol.Setting };
            foreignIconHost.Children.Add(foreignIcon);

            item.Icon = foreignIcon;

            Assert.Same(originalIcon, item.Icon);
            Assert.Same(item, LogicalTreeHelper.GetParent(originalIcon));
            Assert.Same(foreignIconHost, LogicalTreeHelper.GetParent(foreignIcon));
        });
    }

    [Fact]
    public void An_owned_child_or_icon_can_be_cleared()
    {
        _fixture.Run(() =>
        {
            var child = new Border();
            var icon = new SymbolIcon { Symbol = Symbol.Home };
            var item = new FluentSelectorBarItem { Child = child, Icon = icon };

            item.Child = null;
            item.Icon = null;

            Assert.Null(item.Child);
            Assert.Null(item.Icon);
            Assert.Null(LogicalTreeHelper.GetParent(child));
            Assert.Null(LogicalTreeHelper.GetParent(icon));
            Assert.False(item.HasChild);
            Assert.False(item.HasIcon);
        });
    }

    [Fact]
    public void Mounted_items_keep_their_logical_owner_across_move_and_template_replacement()
    {
        _fixture.Run(() =>
        {
            var content = new TextBlock { Text = "Content" };
            var child = new TextBlock { Text = "Child" };
            var icon = new SymbolIcon { Symbol = Symbol.Home };
            var first = new FluentSelectorBarItem { Content = content, Child = child, Icon = icon };
            var second = new FluentSelectorBarItem { Text = "Second" };
            var bar = Bar(first, second);

            Assert.Same(bar, LogicalTreeHelper.GetParent(first));
            Assert.Same(first, LogicalTreeHelper.GetParent(content));
            Assert.Same(first, LogicalTreeHelper.GetParent(child));
            Assert.Same(first, LogicalTreeHelper.GetParent(icon));

            bar.Items.Move(0, 1);
            PixelHarness.Settle(20);
            Assert.Same(bar, LogicalTreeHelper.GetParent(first));
            Assert.Same(first, LogicalTreeHelper.GetParent(content));
            Assert.Same(first, LogicalTreeHelper.GetParent(child));
            Assert.Same(first, LogicalTreeHelper.GetParent(icon));

            bar.Template = (ControlTemplate)XamlReader.Parse("""
                <ControlTemplate xmlns="http://schemas.jalium.ui/2024"
                                 xmlns:local="clr-namespace:FluentJalium.Controls.Navigation;assembly=FluentJalium"
                                 TargetType="local:FluentSelectorBar">
                  <local:FluentSelectorBarItemsControl x:Name="PART_ItemsView">
                    <local:FluentSelectorBarItemsControl.ItemsPanel>
                      <ItemsPanelTemplate>
                        <local:FluentSelectorBarPanel Orientation="Horizontal" />
                      </ItemsPanelTemplate>
                    </local:FluentSelectorBarItemsControl.ItemsPanel>
                  </local:FluentSelectorBarItemsControl>
                </ControlTemplate>
                """)!;
            PixelHarness.Settle(20);

            Assert.Same(bar, LogicalTreeHelper.GetParent(first));
            Assert.Same(first, LogicalTreeHelper.GetParent(content));
            Assert.Same(first, LogicalTreeHelper.GetParent(child));
            Assert.Same(first, LogicalTreeHelper.GetParent(icon));
            var nodes = LogicalTreeWalker.DescendantsAndSelf(bar).ToArray();
            Assert.Contains(first, nodes);
            Assert.Contains(content, nodes);
            Assert.Contains(child, nodes);
            Assert.Contains(icon, nodes);

            first.Child = null;
            first.Icon = null;
            Assert.Null(LogicalTreeHelper.GetParent(child));
            Assert.Null(LogicalTreeHelper.GetParent(icon));
        });
    }

    [Fact]
    public void A_mounted_selector_bar_still_sweeps_its_item_content()
    {
        UiText.Add("Mounted child", "挂载子内容");
        UiText.SetLanguage(UiLanguage.English);
        try
        {
            _fixture.Run(() =>
            {
                var child = new TextBlock { Text = "Mounted child" };
                var bar = Bar(new FluentSelectorBarItem { Child = child });
                var sweeper = new TextSweeper();

                UiText.SetLanguage(UiLanguage.ZhHans);
                sweeper.Apply(bar);
                Assert.Equal("挂载子内容", child.Text);

                UiText.SetLanguage(UiLanguage.English);
                sweeper.Apply(bar);
                Assert.Equal("Mounted child", child.Text);
            });
        }
        finally
        {
            UiText.SetLanguage(UiLanguage.English);
        }
    }

    [Fact]
    public void Replacing_content_moves_logical_ownership_once()
    {
        _fixture.Run(() =>
        {
            var original = new TextBlock { Text = "Original" };
            var replacement = new TextBlock { Text = "Replacement" };
            var item = new FluentSelectorBarItem { Content = original };

            item.Content = replacement;

            Assert.Null(LogicalTreeHelper.GetParent(original));
            Assert.Same(item, LogicalTreeHelper.GetParent(replacement));
            Assert.Equal([replacement], LogicalTreeHelper.GetChildren(item).Cast<object>().ToArray());
            Assert.True(item.HasContent);
        });
    }

    [Fact]
    public void Foreign_or_self_content_cannot_replace_an_owned_logical_child()
    {
        _fixture.Run(() =>
        {
            var original = new Border();
            var item = new FluentSelectorBarItem { Content = original };
            var foreignHost = new StackPanel();
            var foreign = new Border();
            foreignHost.Children.Add(foreign);

            item.Content = foreign;
            Assert.Same(original, item.Content);
            Assert.Same(item, LogicalTreeHelper.GetParent(original));
            Assert.Same(foreignHost, LogicalTreeHelper.GetParent(foreign));
            Assert.True(item.HasContent);

            item.Content = item;
            Assert.Same(original, item.Content);
            Assert.Same(item, LogicalTreeHelper.GetParent(original));
            Assert.Null(LogicalTreeHelper.GetParent(item));
            Assert.True(item.HasContent);
        });
    }

    [Fact]
    public void A_template_descendant_cannot_replace_an_owned_content_slot()
    {
        _fixture.Run(() =>
        {
            var originalContent = new Border();
            var originalChild = new Border();
            var item = new FluentSelectorBarItem { Content = originalContent, Child = originalChild };
            Bar(item);
            var templatePart = Part(item, "PART_IconVisual");
            var templateParent = LogicalTreeHelper.GetParent(templatePart);
            Assert.NotNull(templateParent);

            item.Content = templatePart;
            Assert.Same(originalContent, item.Content);
            Assert.Same(item, LogicalTreeHelper.GetParent(originalContent));
            Assert.Same(templateParent, LogicalTreeHelper.GetParent(templatePart));

            item.Child = templatePart;
            Assert.Same(originalChild, item.Child);
            Assert.Same(item, LogicalTreeHelper.GetParent(originalChild));
            Assert.Same(templateParent, LogicalTreeHelper.GetParent(templatePart));
            Assert.Equal([originalContent, originalChild], LogicalTreeHelper.GetChildren(item).Cast<object>().ToArray());
        });
    }

    [Fact]
    public void Content_authored_inside_a_template_cannot_replace_an_owned_content_slot()
    {
        _fixture.Run(() =>
        {
            var originalContent = new Border();
            var originalChild = new Border();
            var item = new FluentSelectorBarItem { Content = originalContent, Child = originalChild };
            Bar(item);
            item.Template = (ControlTemplate)XamlReader.Parse("""
                <ControlTemplate xmlns="http://schemas.jalium.ui/2024"
                                 xmlns:local="clr-namespace:FluentJalium.Controls.Navigation;assembly=FluentJalium"
                                 TargetType="local:FluentSelectorBarItem">
                  <StackPanel>
                    <ContentControl x:Name="AuthoredHost">
                      <Border x:Name="AuthoredContent" />
                    </ContentControl>
                    <ContentControl x:Name="PART_IconVisual" Content="{TemplateBinding Icon}" />
                    <ContentPresenter x:Name="PART_ChildVisual" Content="{TemplateBinding Child}" />
                  </StackPanel>
                </ControlTemplate>
                """)!;
            PixelHarness.Settle(20);
            var authoredContent = Part(item, "AuthoredContent");
            var authoredHost = (ContentControl)Part(item, "AuthoredHost");
            Assert.Same(authoredHost, LogicalTreeHelper.GetParent(authoredContent));

            item.Content = authoredContent;
            Assert.Same(originalContent, item.Content);
            Assert.Same(item, LogicalTreeHelper.GetParent(originalContent));
            Assert.Same(authoredHost, LogicalTreeHelper.GetParent(authoredContent));

            item.Child = authoredContent;
            Assert.Same(originalChild, item.Child);
            Assert.Same(item, LogicalTreeHelper.GetParent(originalChild));
            Assert.Same(authoredHost, LogicalTreeHelper.GetParent(authoredContent));
            Assert.Equal([originalContent, originalChild], LogicalTreeHelper.GetChildren(item).Cast<object>().ToArray());
        });
    }

    [Fact]
    public void A_throwing_loaded_handler_rolls_back_the_content_publication()
    {
        _fixture.Run(() =>
        {
            var item = new FluentSelectorBarItem();
            Bar(item);
            var content = new Border();
            content.Loaded += (_, _) => throw new InvalidOperationException("Loaded failed.");

            Assert.Throws<InvalidOperationException>(() => item.Content = content);

            Assert.Null(item.Content);
            Assert.False(item.HasContent);
            Assert.Null(LogicalTreeHelper.GetParent(content));
            Assert.Empty(LogicalTreeHelper.GetChildren(item).Cast<object>());
        });
    }

    [Fact]
    public void A_throwing_unloaded_handler_keeps_the_previous_child_publication_consistent()
    {
        _fixture.Run(() =>
        {
            var original = new Border();
            var replacement = new Border();
            var item = new FluentSelectorBarItem { Child = original };
            Bar(item);
            void ThrowUnloaded(object sender, RoutedEventArgs args) => throw new InvalidOperationException("Unloaded failed.");
            original.Unloaded += ThrowUnloaded;

            try
            {
                Assert.Throws<InvalidOperationException>(() => item.Child = replacement);

                Assert.Same(original, item.Child);
                Assert.True(item.HasChild);
                Assert.Same(item, LogicalTreeHelper.GetParent(original));
                Assert.Null(LogicalTreeHelper.GetParent(replacement));
                Assert.Equal([original], LogicalTreeHelper.GetChildren(item).Cast<object>().ToArray());
            }
            finally
            {
                original.Unloaded -= ThrowUnloaded;
                item.Child = null;
            }
        });
    }

    [Fact]
    public void A_secondary_unloaded_exception_does_not_mask_the_loaded_failure_or_leave_content_attached()
    {
        _fixture.Run(() =>
        {
            var item = new FluentSelectorBarItem();
            Bar(item);
            var content = new Border();
            void ThrowLoaded(object sender, RoutedEventArgs args) => throw new InvalidOperationException("Loaded failed.");
            void ThrowUnloaded(object sender, RoutedEventArgs args) => throw new InvalidOperationException("Rollback unloaded failed.");
            content.Loaded += ThrowLoaded;
            content.Unloaded += ThrowUnloaded;

            try
            {
                var failure = Assert.Throws<InvalidOperationException>(() => item.Content = content);

                Assert.Equal("Loaded failed.", failure.Message);
                Assert.Null(item.Content);
                Assert.False(item.HasContent);
                Assert.Null(LogicalTreeHelper.GetParent(content));
                Assert.Empty(LogicalTreeHelper.GetChildren(item).Cast<object>());
            }
            finally
            {
                content.Loaded -= ThrowLoaded;
                content.Unloaded -= ThrowUnloaded;
                item.Content = null;
            }
        });
    }

    [Fact]
    public void A_secondary_loaded_exception_does_not_mask_the_unloaded_failure_or_lose_the_previous_child()
    {
        _fixture.Run(() =>
        {
            var original = new Border();
            var replacement = new Border();
            var item = new FluentSelectorBarItem { Child = original };
            Bar(item);
            void ThrowUnloaded(object sender, RoutedEventArgs args) => throw new InvalidOperationException("Unloaded failed.");
            void ThrowLoaded(object sender, RoutedEventArgs args) => throw new InvalidOperationException("Rollback loaded failed.");
            original.Unloaded += ThrowUnloaded;
            original.Loaded += ThrowLoaded;

            try
            {
                var failure = Assert.Throws<InvalidOperationException>(() => item.Child = replacement);

                Assert.Equal("Unloaded failed.", failure.Message);
                Assert.Same(original, item.Child);
                Assert.True(item.HasChild);
                Assert.Same(item, LogicalTreeHelper.GetParent(original));
                Assert.Null(LogicalTreeHelper.GetParent(replacement));
                Assert.Equal([original], LogicalTreeHelper.GetChildren(item).Cast<object>());
            }
            finally
            {
                original.Unloaded -= ThrowUnloaded;
                original.Loaded -= ThrowLoaded;
                item.Child = null;
            }
        });
    }

    [Fact]
    public void A_standalone_item_keeps_one_coherent_publication_when_both_lifecycle_handlers_throw()
    {
        _fixture.Run(() =>
        {
            var item = new FluentSelectorBarItem();
            Mount(item);
            var content = new Border();
            void ThrowLoaded(object sender, RoutedEventArgs args) => throw new InvalidOperationException("Loaded failed.");
            void ThrowUnloaded(object sender, RoutedEventArgs args) => throw new InvalidOperationException("Rollback unloaded failed.");
            content.Loaded += ThrowLoaded;
            content.Unloaded += ThrowUnloaded;

            try
            {
                var failure = Assert.Throws<InvalidOperationException>(() => item.Content = content);

                Assert.Equal("Loaded failed.", failure.Message);
                if (item.Content is null)
                {
                    Assert.Null(LogicalTreeHelper.GetParent(content));
                }
                else
                {
                    Assert.Same(content, item.Content);
                    Assert.Same(item, LogicalTreeHelper.GetParent(content));
                }
                Assert.Equal(item.Content is null ? [] : [content], LogicalTreeHelper.GetChildren(item).Cast<object>().ToArray());
                Assert.Equal(item.Content is not null, item.HasContent);
            }
            finally
            {
                content.Loaded -= ThrowLoaded;
                content.Unloaded -= ThrowUnloaded;
                item.Content = null;
            }
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Collection_changes_during_item_rollback_are_not_overwritten(bool readd)
    {
        _fixture.Run(() =>
        {
            var original = new Border();
            var replacement = new Border();
            var item = new FluentSelectorBarItem { Child = original };
            var bar = Bar(item);
            void ChangeMembership(object sender, RoutedEventArgs args)
            {
                bar.Items.Remove(item);
                if (readd) bar.Items.Add(item);
            }
            void ThrowUnloaded(object sender, RoutedEventArgs args) => throw new InvalidOperationException("Unloaded failed.");
            item.Unloaded += ChangeMembership;
            original.Unloaded += ThrowUnloaded;

            try
            {
                var failure = Assert.Throws<InvalidOperationException>(() => item.Child = replacement);

                Assert.Equal("Unloaded failed.", failure.Message);
                Assert.Equal(readd, bar.Items.Contains(item));
                Assert.Equal(readd, ReferenceEquals(bar, item.Owner));
                Assert.Equal(readd, ReferenceEquals(bar, LogicalTreeHelper.GetParent(item)));
                Assert.Equal(readd, LogicalTreeHelper.GetChildren(bar).Cast<object>().Contains(item));
                Assert.Same(original, item.Child);
                Assert.Same(item, LogicalTreeHelper.GetParent(original));
                Assert.Equal([original], LogicalTreeHelper.GetChildren(item).Cast<object>().ToArray());
            }
            finally
            {
                item.Unloaded -= ChangeMembership;
                original.Unloaded -= ThrowUnloaded;
                item.Child = null;
                bar.Items.Clear();
            }
        });
    }

    [Fact]
    public void Content_then_child_cannot_alias_and_clearing_content_detaches_once()
    {
        _fixture.Run(() =>
        {
            var child = new SymbolIcon { Symbol = Symbol.Home };
            var item = new FluentSelectorBarItem { Content = child };

            item.Child = child;
            item.Icon = child;
            Assert.Null(item.Child);
            Assert.Null(item.Icon);
            Assert.Same(child, item.Content);
            Assert.Same(item, LogicalTreeHelper.GetParent(child));

            item.Content = null;
            Assert.Null(LogicalTreeHelper.GetParent(child));
            Assert.False(item.HasContent);
        });
    }

    [Fact]
    public void Loaded_handlers_can_clear_a_slot_without_the_outer_publish_restoring_it()
    {
        _fixture.Run(() =>
        {
            var item = new FluentSelectorBarItem();
            Bar(item);
            var content = new TextBlock { Text = "Content" };
            var child = new Border();
            var icon = new SymbolIcon { Symbol = Symbol.Home };
            content.Loaded += (_, _) => item.Content = null;
            child.Loaded += (_, _) => item.Child = null;
            icon.Loaded += (_, _) => item.Icon = null;

            item.Content = content;
            Assert.Null(item.Content);
            Assert.False(item.HasContent);
            Assert.Null(LogicalTreeHelper.GetParent(content));

            item.Child = child;
            Assert.Null(item.Child);
            Assert.False(item.HasChild);
            Assert.Null(LogicalTreeHelper.GetParent(child));

            item.Icon = icon;
            Assert.Null(item.Icon);
            Assert.False(item.HasIcon);
            Assert.Null(LogicalTreeHelper.GetParent(icon));
            Assert.Empty(LogicalTreeHelper.GetChildren(item).Cast<object>());
        });
    }

    [Fact]
    public void An_unloaded_handler_can_replace_a_child_without_the_outer_publish_winning()
    {
        _fixture.Run(() =>
        {
            var original = new Border();
            var replacement = new Border();
            var outer = new Border();
            var item = new FluentSelectorBarItem { Child = original };
            Bar(item);
            original.Unloaded += (_, _) => item.Child = replacement;

            item.Child = outer;

            Assert.Same(replacement, item.Child);
            Assert.Null(LogicalTreeHelper.GetParent(original));
            Assert.Null(LogicalTreeHelper.GetParent(outer));
            Assert.Same(item, LogicalTreeHelper.GetParent(replacement));
            Assert.Equal([replacement], LogicalTreeHelper.GetChildren(item).Cast<object>().ToArray());
        });
    }

    [Fact]
    public void An_unloaded_handler_can_restore_the_same_child_without_losing_its_parent()
    {
        _fixture.Run(() =>
        {
            var original = new Border();
            var outer = new Border();
            var item = new FluentSelectorBarItem { Child = original };
            Bar(item);
            original.Unloaded += (_, _) => item.Child = original;

            item.Child = outer;

            Assert.Same(original, item.Child);
            Assert.Null(LogicalTreeHelper.GetParent(outer));
            Assert.Same(item, LogicalTreeHelper.GetParent(original));
            Assert.Equal([original], LogicalTreeHelper.GetChildren(item).Cast<object>().ToArray());
        });
    }

    [Fact]
    public void A_loaded_handler_can_clear_and_restore_a_child_without_duplicating_it()
    {
        _fixture.Run(() =>
        {
            var child = new Border();
            var item = new FluentSelectorBarItem();
            Bar(item);
            child.Loaded += (_, _) =>
            {
                item.Child = null;
                item.Child = child;
            };

            item.Child = child;

            Assert.Same(child, item.Child);
            Assert.Same(item, LogicalTreeHelper.GetParent(child));
            Assert.Equal([child], LogicalTreeHelper.GetChildren(item).Cast<object>().ToArray());
        });
    }

    [Fact]
    public void An_unloaded_handler_can_move_a_child_to_the_icon_slot_in_order()
    {
        _fixture.Run(() =>
        {
            var original = new SymbolIcon { Symbol = Symbol.Home };
            var outer = new Border();
            var item = new FluentSelectorBarItem { Child = original };
            Bar(item);
            original.Unloaded += (_, _) =>
            {
                item.Child = null;
                item.Icon = original;
            };

            item.Child = outer;

            Assert.Null(item.Child);
            Assert.Same(original, item.Icon);
            Assert.Null(LogicalTreeHelper.GetParent(outer));
            Assert.Same(item, LogicalTreeHelper.GetParent(original));
            Assert.Equal([original], LogicalTreeHelper.GetChildren(item).Cast<object>().ToArray());
        });
    }

    [Fact]
    public void An_unloaded_content_handler_can_move_an_icon_to_child_before_icon_detachment()
    {
        _fixture.Run(() =>
        {
            var originalContent = new Border();
            var icon = new SymbolIcon { Symbol = Symbol.Home };
            var replacement = new Border();
            var item = new FluentSelectorBarItem { Content = originalContent, Icon = icon };
            Bar(item);
            originalContent.Unloaded += (_, _) =>
            {
                item.Icon = null;
                item.Child = icon;
            };

            item.Content = replacement;

            Assert.Same(replacement, item.Content);
            Assert.Null(item.Icon);
            Assert.Same(icon, item.Child);
            Assert.Same(item, LogicalTreeHelper.GetParent(icon));
            Assert.Equal([replacement, icon], LogicalTreeHelper.GetChildren(item).Cast<object>().ToArray());
        });
    }

    [Fact]
    public void A_rejected_child_alias_does_not_survive_clearing_content()
    {
        _fixture.Run(() =>
        {
            var child = new SymbolIcon { Symbol = Symbol.Home };
            var item = new FluentSelectorBarItem { Content = child };

            item.Child = child;
            Assert.Null(item.Child);
            Assert.False(item.HasChild);

            item.Content = null;
            Assert.Null(item.Child);
            Assert.False(item.HasChild);
            Assert.Null(LogicalTreeHelper.GetParent(child));
        });
    }

    [Fact]
    public void A_rejected_foreign_child_cannot_leave_the_previous_child_logically_attached()
    {
        _fixture.Run(() =>
        {
            var original = new Border();
            var item = new FluentSelectorBarItem { Child = original };
            var foreignHost = new StackPanel();
            var foreign = new Border();
            foreignHost.Children.Add(foreign);

            item.Child = foreign;
            Assert.Same(original, item.Child);
            foreignHost.Children.Remove(foreign);

            var replacement = new Border();
            item.Child = replacement;
            Assert.Null(LogicalTreeHelper.GetParent(original));
            Assert.Same(item, LogicalTreeHelper.GetParent(replacement));
            Assert.Equal([replacement], LogicalTreeHelper.GetChildren(item).Cast<object>().ToArray());
        });
    }

    [Fact]
    public void Child_then_content_cannot_alias_and_clearing_child_leaves_no_dangling_content()
    {
        _fixture.Run(() =>
        {
            var child = new SymbolIcon { Symbol = Symbol.Home };
            var item = new FluentSelectorBarItem { Child = child };

            item.Content = child;
            item.Icon = child;
            Assert.Same(child, item.Child);
            Assert.Null(item.Content);
            Assert.Null(item.Icon);
            Assert.Same(item, LogicalTreeHelper.GetParent(child));

            item.Child = null;
            Assert.Null(item.Content);
            Assert.Null(LogicalTreeHelper.GetParent(child));
            Assert.False(item.HasContent);
        });
    }

    [Fact]
    public void Metrics_changed_after_template_application_reach_the_items_view()
    {
        _fixture.Run(() =>
        {
            var bar = Bar(new FluentSelectorBarItem { Text = "First" });
            var padding = new Thickness(3, 5, 7, 11);

            bar.MaxWidth = 240;
            bar.MaxHeight = 60;
            bar.Padding = padding;
            PixelHarness.Settle(20);

            Assert.Equal(240d, bar.ItemsView!.MaxWidth);
            Assert.Equal(60d, bar.ItemsView.MaxHeight);
            Assert.Equal(padding, bar.ItemsView.Padding);
        });
    }

    [Fact]
    public void Programmatic_selection_synchronizes_items_and_raises_once()
    {
        _fixture.Run(() =>
        {
            var first = new FluentSelectorBarItem { Text = "First" };
            var second = new FluentSelectorBarItem { Text = "Second" };
            var bar = Bar(first, second);
            var changes = 0;
            bar.SelectionChanged += (_, _) => changes++;

            bar.SelectedItem = second;

            Assert.Same(second, bar.SelectedItem);
            Assert.False(first.IsSelected);
            Assert.True(second.IsSelected);
            Assert.Equal(1, changes);
            Assert.Equal(1d, ((Rectangle)Part(second, "PART_SelectionVisual")).Opacity);
            Assert.Equal(0d, ((Rectangle)Part(first, "PART_SelectionVisual")).Opacity);
        });
    }

    [Fact]
    public void Item_originated_selection_and_clearing_move_the_host_selection()
    {
        _fixture.Run(() =>
        {
            var first = new FluentSelectorBarItem();
            var second = new FluentSelectorBarItem();
            var bar = Bar(first, second);

            second.IsSelected = true;
            Assert.Same(second, bar.SelectedItem);
            Assert.False(first.IsSelected);

            second.IsSelected = false;
            Assert.Null(bar.SelectedItem);
        });
    }

    [Fact]
    public void Removing_or_clearing_items_clears_selection_and_detaches_owners()
    {
        _fixture.Run(() =>
        {
            var first = new FluentSelectorBarItem();
            var second = new FluentSelectorBarItem();
            var bar = Bar(first, second);
            bar.SelectedItem = first;

            bar.Items.Remove(first);
            Assert.Null(bar.SelectedItem);
            Assert.Null(first.Owner);

            bar.SelectedItem = second;
            bar.Items.Clear();
            Assert.Null(bar.SelectedItem);
            Assert.Null(second.Owner);
            Assert.Empty(bar.ItemsView!.Items);
        });
    }

    [Fact]
    public void A_preselected_item_is_discovered_when_it_is_added()
    {
        _fixture.Run(() =>
        {
            var bar = new FluentSelectorBar();
            var item = new FluentSelectorBarItem { IsSelected = true };
            bar.Items.Add(item);

            Assert.Same(item, bar.SelectedItem);
            Assert.True(item.IsSelected);
            Assert.Same(bar, item.Owner);
        });
    }

    [Fact]
    public void Replacing_the_selected_item_discovers_a_preselected_replacement()
    {
        _fixture.Run(() =>
        {
            var first = new FluentSelectorBarItem();
            var replacement = new FluentSelectorBarItem { IsSelected = true };
            var bar = Bar(first);
            bar.SelectedItem = first;

            bar.Items[0] = replacement;

            Assert.Same(replacement, bar.SelectedItem);
            Assert.True(replacement.IsSelected);
            Assert.Null(first.Owner);
            Assert.Same(bar, replacement.Owner);
        });
    }

    [Fact]
    public void Focus_selects_the_first_focusable_item_like_upstream()
    {
        _fixture.Run(() =>
        {
            var disabled = new FluentSelectorBarItem { Text = "Disabled", IsEnabled = false };
            var first = new FluentSelectorBarItem { Text = "First" };
            var bar = Bar(disabled, first);

            Assert.True(first.Focus());
            Assert.Same(first, bar.SelectedItem);
            Assert.True(first.IsFocused);
        });
    }

    [Fact]
    public void A_foreign_item_cannot_become_the_selected_item()
    {
        _fixture.Run(() =>
        {
            var bar = new FluentSelectorBar();
            Assert.Throws<ArgumentException>(() => bar.SelectedItem = new FluentSelectorBarItem());
        });
    }

    [Fact]
    public void A_foreign_item_is_rejected_before_an_add_or_replace_mutates_the_collection()
    {
        _fixture.Run(() =>
        {
            var item = new FluentSelectorBarItem();
            var original = Bar(item);
            var other = new FluentSelectorBar();
            var replacement = new FluentSelectorBarItem();
            other.Items.Add(replacement);

            Assert.Throws<InvalidOperationException>(() => other.Items.Add(item));
            Assert.DoesNotContain(item, other.Items);
            Assert.Same(original, item.Owner);

            Assert.Throws<InvalidOperationException>(() => other.Items[0] = item);
            Assert.Same(replacement, other.Items[0]);
            Assert.Same(other, replacement.Owner);
            Assert.Same(original, item.Owner);
        });
    }

    [Fact]
    public void Dependency_property_writes_cannot_bypass_selected_item_membership()
    {
        _fixture.Run(() =>
        {
            var owned = new FluentSelectorBarItem();
            var foreign = new FluentSelectorBarItem();
            var bar = Bar(owned);
            var changes = 0;
            bar.SelectionChanged += (_, _) => changes++;

            bar.SetValue(FluentSelectorBar.SelectedItemProperty, foreign);

            Assert.Null(bar.SelectedItem);
            Assert.False(foreign.IsSelected);
            Assert.Equal(0, changes);

            bar.SetCurrentValue(FluentSelectorBar.SelectedItemProperty, owned);
            Assert.Same(owned, bar.SelectedItem);
            Assert.True(owned.IsSelected);
            Assert.Equal(1, changes);
        });
    }

    [Fact]
    public void Reapplying_or_removing_the_template_detaches_the_old_items_view()
    {
        _fixture.Run(() =>
        {
            var bar = Bar(new FluentSelectorBarItem { Text = "First" });
            var previous = bar.ItemsView!;
            var template = Template((Style)Resource("DefaultSelectorBarStyle")!);

            bar.Template = null;

            Assert.Null(bar.ItemsView);
            Assert.Null(previous.ItemsSource);

            bar.Template = template;

            Assert.NotNull(bar.ItemsView);
            Assert.NotSame(previous, bar.ItemsView);
            Assert.Same(bar.Items, bar.ItemsView.ItemsSource);
            Assert.Single(bar.ItemsView.Items);
        });
    }

    [Fact]
    public void Enter_and_arrows_select_and_move_focus_while_skipping_disabled_items()
    {
        _fixture.Run(() =>
        {
            var first = new FluentSelectorBarItem { Text = "First" };
            var disabled = new FluentSelectorBarItem { Text = "Disabled", IsEnabled = false };
            var last = new FluentSelectorBarItem { Text = "Last" };
            var bar = Bar(first, disabled, last);
            Assert.True(first.Focus());
            bar.SelectedItem = null;

            var enter = RaiseKey(first, Key.Enter);
            Assert.True(enter.Handled, $"Enter was not handled; owner={first.Owner is not null}, enabled={first.IsEnabled}, selected={bar.SelectedItem is not null}");
            Assert.Same(first, bar.SelectedItem);
            Assert.True(first.IsFocused);

            RaiseKey(first, Key.Right);
            Assert.True(last.IsFocused);
            Assert.Same(last, bar.SelectedItem);

            RaiseKey(last, Key.Space);
            Assert.Same(last, bar.SelectedItem);

            RaiseMouse(last, UIElement.PreviewMouseDownEvent);
        });
    }

    [Fact]
    public void Escape_cancels_a_synthetic_mouse_press_without_activating()
    {
        _fixture.Run(() =>
        {
            var item = new FluentSelectorBarItem { Text = "First" };
            var bar = Bar(item);
            Assert.True(item.Focus());
            bar.SelectedItem = null;

            Assert.True(item.CaptureMouse(), "the shown item cannot take synthetic mouse capture");
            item.ReleaseMouseCapture();
            RaiseMouse(item, UIElement.PreviewMouseLeftButtonDownEvent);
            Assert.True(item.IsPointerPressed);
            Assert.True(item.IsMouseCaptured);

            RaiseKey(item, Key.Escape);
            Assert.False(item.IsPointerPressed);
            Assert.False(item.IsMouseCaptured);

            RaiseMouse(item, UIElement.PreviewMouseLeftButtonUpEvent);
            Assert.Null(bar.SelectedItem);
        });
    }

    [Fact]
    public void Pointer_cancel_releases_a_synthetic_mouse_press_without_activating()
    {
        _fixture.Run(() =>
        {
            var item = new FluentSelectorBarItem { Text = "First" };
            var bar = Bar(item);
            Assert.True(item.Focus());
            bar.SelectedItem = null;

            Assert.True(item.CaptureMouse(), "the shown item cannot take synthetic mouse capture");
            item.ReleaseMouseCapture();
            RaiseMouse(item, UIElement.PreviewMouseLeftButtonDownEvent);
            Assert.True(item.IsPointerPressed);
            Assert.True(item.IsMouseCaptured);

            RaisePointerCancel(item);
            Assert.False(item.IsPointerPressed);
            Assert.False(item.IsMouseCaptured);

            RaiseMouse(item, UIElement.PreviewMouseLeftButtonUpEvent);
            Assert.Null(bar.SelectedItem);
        });
    }

    [Fact]
    public void Synthetic_touch_release_selects_only_inside_the_item()
    {
        _fixture.Run(() =>
        {
            var item = new FluentSelectorBarItem { Text = "First" };
            var bar = Bar(item);
            var touch = NewTouchDevice(17, item);
            Assert.True(item.Focus());
            bar.SelectedItem = null;

            touch.UpdatePosition(ToRoot(item, new Point(10, 10)));
            RaiseTouch(item, UIElement.PreviewTouchDownEvent, touch);
            Assert.True(item.IsPointerPressed);
            Assert.Same(item, touch.Captured);

            touch.UpdatePosition(ToRoot(item, new Point(-10, -10)));
            RaiseTouch(item, UIElement.PreviewTouchUpEvent, touch);
            Assert.False(item.IsPointerPressed);
            Assert.Null(bar.SelectedItem);

            touch.UpdatePosition(ToRoot(item, new Point(10, 10)));
            RaiseTouch(item, UIElement.PreviewTouchDownEvent, touch);
            Assert.True(item.IsPointerPressed, $"second press failed: capture={ReferenceEquals(item, touch.Captured)}, size={item.ActualWidth}x{item.ActualHeight}, point={touch.GetTouchPoint(item).Position}");
            Assert.Same(item, touch.Captured);
            RaiseTouch(item, UIElement.PreviewTouchUpEvent, touch);
            Assert.Same(item, bar.SelectedItem);
        });
    }

    [Fact]
    public void A_disabled_or_collapsed_selected_item_stays_selected()
    {
        _fixture.Run(() =>
        {
            var item = new FluentSelectorBarItem();
            var bar = Bar(item);
            bar.SelectedItem = item;

            item.IsEnabled = false;
            item.Visibility = Visibility.Collapsed;

            Assert.Same(item, bar.SelectedItem);
            Assert.True(item.IsSelected);
        });
    }

    [Fact]
    public void Automation_names_follow_the_upstream_priority_and_selection_patterns_work()
    {
        _fixture.Run(() =>
        {
            var first = new FluentSelectorBarItem { Text = "First" };
            var second = new FluentSelectorBarItem { Text = "Second" };
            var bar = Bar(first, second);
            var firstPeer = Assert.IsType<FluentSelectorBarItemAutomationPeer>(first.GetAutomationPeer());
            var secondPeer = Assert.IsType<FluentSelectorBarItemAutomationPeer>(second.GetAutomationPeer());

            Assert.Equal("First", firstPeer.GetName());
            AutomationProperties.SetName(second, "Explicit");
            Assert.Equal("Explicit", secondPeer.GetName());
            AutomationProperties.SetName(second, "");
            second.Text = "";
            second.Child = new TextBlock { Text = "Child name" };
            Assert.Equal("Child name", secondPeer.GetName());

            var selectionItem = Assert.IsType<FluentSelectorBarItemAutomationPeer>(firstPeer.GetPattern(PatternInterface.SelectionItem));
            ((ISelectionItemProvider)selectionItem).Select();
            Assert.Same(first, bar.SelectedItem);
            Assert.True(((ISelectionItemProvider)selectionItem).IsSelected);
            Assert.NotNull(((ISelectionItemProvider)selectionItem).SelectionContainer);
            ((ISelectionItemProvider)selectionItem).RemoveFromSelection();
            Assert.Null(bar.SelectedItem);

            var barPeer = Assert.IsType<FluentSelectorBarAutomationPeer>(bar.GetAutomationPeer());
            var selection = Assert.IsType<FluentSelectorBarAutomationPeer>(barPeer.GetPattern(PatternInterface.Selection));
            Assert.Empty(((ISelectionProvider)selection).GetSelection());
            bar.SelectedItem = second;
            Assert.Single(((ISelectionProvider)selection).GetSelection());

            var itemsPeer = Assert.IsType<FluentSelectorBarItemsControlAutomationPeer>(bar.ItemsView!.GetAutomationPeer());
            var itemsSelection = Assert.IsType<FluentSelectorBarItemsControlAutomationPeer>(itemsPeer.GetPattern(PatternInterface.Selection));
            Assert.Single(((ISelectionProvider)itemsSelection).GetSelection());
            Assert.Equal(AutomationControlType.List, itemsPeer.GetAutomationControlType());
            Assert.Equal(AutomationControlType.ListItem, secondPeer.GetAutomationControlType());
        });
    }

    [Fact]
    public void The_selected_pill_token_reaches_composited_pixels()
    {
        _fixture.Run(() =>
        {
            var item = new FluentSelectorBarItem { Text = "Selected", IsSelected = true, Width = 120, Height = 48 };
            var plate = PixelHarness.Backdrop(item, White);
            PixelHarness.Build(plate, 160, 80);
            var sample = PixelHarness.Render(plate, 160, 80);
            var pill = ColorOf("SelectorBarItemPillFill");

            Assert.True(sample.Stable, $"capture never settled: {sample.Top(6)}");
            Assert.Equal(4d, ((Rectangle)Part(item, "PART_SelectionVisual")).Width);
            Assert.Equal(3d, ((Rectangle)Part(item, "PART_SelectionVisual")).Height);
            Assert.True(sample.Count(pill) >= 2, $"the selected pill token did not land: {sample.Top(6)}");
        });
    }

    [Fact]
    public void Gallery_selector_bar_text_switches_language_and_restores_english()
    {
        _fixture.Run(() =>
        {
            GalleryText.Register();
            UiText.SetLanguage(UiLanguage.English);
            var window = new MainWindow();
            try
            {
                var field = typeof(MainWindow).GetField(
                    "SampleSelectorBar", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                    ?? throw new InvalidOperationException("The Gallery selector bar field was not generated.");
                var bar = (FluentSelectorBar)field.GetValue(window)!;
                var attachedHeader = LogicalTreeWalker.DescendantsAndSelf(window).OfType<TextBlock>()
                    .Single(static text => text.Text == "FluentJalium  /  Gallery");
                var motionPage = (StackPanel)(typeof(MainWindow).GetField(
                    "MotionPage", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                    ?? throw new InvalidOperationException("The detached Motion page field was not generated."))
                    .GetValue(window)!;
                var detachedTitle = motionPage.Children.OfType<TextBlock>().First();
                Assert.Equal(["Home", "Documents", "Settings", "Archive"], bar.Items.Select(static item => item.Text));

                UiText.SetLanguage(UiLanguage.ZhHans);
                Assert.Equal(["主页", "文档", "设置", "归档"], bar.Items.Select(static item => item.Text));
                Assert.Equal("FluentJalium  /  画廊", attachedHeader.Text);
                Assert.Equal("动效", detachedTitle.Text);

                UiText.SetLanguage(UiLanguage.English);
                Assert.Equal(["Home", "Documents", "Settings", "Archive"], bar.Items.Select(static item => item.Text));
                Assert.Equal("FluentJalium  /  Gallery", attachedHeader.Text);
                Assert.Equal("Motion", detachedTitle.Text);
            }
            finally
            {
                UiText.SetLanguage(UiLanguage.English);
                window.Close();
            }

            var next = new Button { Width = 40, Height = 20 };
            PixelHarness.Build(next, 40, 20);
            Assert.Equal(40d, next.ActualWidth);
        });
    }

    [Fact]
    public void The_file_uses_triggers_and_withholds_unparsable_metric_rows()
    {
        var root = RepositoryRoot();
        var resources = File.ReadAllText(Path.Combine(root, "src", "FluentJalium", "ThemeResources", "SelectorBar.jalxaml"));
        var style = File.ReadAllText(Path.Combine(root, "src", "FluentJalium", "Styles", "SelectorBar.jalxaml"));

        Assert.DoesNotContain("<x:Double", resources, StringComparison.Ordinal);
        Assert.DoesNotContain("<sys:Double", resources, StringComparison.Ordinal);
        Assert.DoesNotContain("SelectorBarSelectedInnerThickness", resources, StringComparison.Ordinal);
        Assert.DoesNotContain("VisualStateManager", style, StringComparison.Ordinal);
        Assert.Contains("Property=\"IsPointerPressed\"", style, StringComparison.Ordinal);
        Assert.Contains("Property=\"IsSelected\" Value=\"True\"", style, StringComparison.Ordinal);
        Assert.Contains("Property=\"IsEnabled\" Value=\"False\"", style, StringComparison.Ordinal);
    }

    private FluentSelectorBar Bar(params FluentSelectorBarItem[] items)
    {
        var bar = new FluentSelectorBar();
        foreach (var item in items)
        {
            bar.Items.Add(item);
            _inputItems.Add(item);
        }

        Mount(bar);
        return bar;
    }

    private static void Mount(FrameworkElement element)
    {
        PixelHarness.Build(element, 320, 100);
        PixelHarness.Settle(20);
    }

    private static FrameworkElement Part(DependencyObject root, string name) =>
        PixelHarness.Named(root, name) ?? throw new InvalidOperationException($"No part named {name}.");

    private static IEnumerable<DependencyObject> VisualChildren(DependencyObject root)
    {
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(root); index++)
        {
            var child = VisualTreeHelper.GetChild(root, index) ?? throw new InvalidOperationException("A visual child was null.");
            yield return child;
            if (child is not null)
            {
                foreach (var nested in VisualChildren(child)) yield return nested;
            }
        }
    }

    private static object? Resource(string key) => Application.Current!.TryFindResource(key);

    private static Color ColorOf(string key) => Assert.IsType<SolidColorBrush>(Resource(key)).Color;

    private static void RaiseMouse(UIElement item, RoutedEvent routedEvent) =>
        item.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
        {
            RoutedEvent = routedEvent,
            Source = item,
        });

    private static void RaisePointerCancel(UIElement item) =>
        item.RaiseEvent(new PointerEventArgs(
            new PointerPoint(1, default, PointerDeviceType.Mouse, false, new PointerPointProperties(), 0),
            ModifierKeys.None, 0)
        {
            RoutedEvent = UIElement.PreviewPointerCancelEvent,
            Source = item,
        });

    private static KeyEventArgs RaiseKey(FluentSelectorBarItem item, Key key)
    {
        var args = new KeyEventArgs(Keyboard.PrimaryDevice, new TestPresentationSource(), 0, key)
        {
            RoutedEvent = Keyboard.PreviewKeyDownEvent,
            Source = item,
        };
        item.RaiseEvent(args);
        return args;
    }

    private static Point ToRoot(UIElement element, Point point)
    {
        Visual? current = element;
        while (current?.VisualParent is Visual parent)
        {
            if (current is FrameworkElement framework)
            {
                point = new Point(point.X + framework.VisualBounds.X, point.Y + framework.VisualBounds.Y);
            }
            current = parent;
        }
        return point;
    }

    private TouchDevice NewTouchDevice(int id, UIElement target)
    {
        var type = typeof(TouchDevice).Assembly.GetType("Jalium.UI.Input.PointerTouchDevice", throwOnError: true)!;
        var touch = (TouchDevice)Activator.CreateInstance(type, BindingFlags.Instance | BindingFlags.NonPublic, null, [id, target], null)!;
        _touchDevices.Add(touch);
        return touch;
    }

    private static ControlTemplate Template(Style style) =>
        (ControlTemplate)style.Setters.Cast<object>().OfType<Setter>()
            .First(static setter => (setter.Property?.Name ?? setter.PropertyName) == "Template").Value!;

    private static void RaiseTouch(FluentSelectorBarItem item, RoutedEvent routedEvent, TouchDevice touch) =>
        item.RaiseEvent(new TouchEventArgs(touch, 0)
        {
            RoutedEvent = routedEvent,
            Source = item,
        });

    private sealed class TestPresentationSource : PresentationSource
    {
        public override Visual? RootVisual { get; set; }
        public override bool IsDisposed => false;
        protected override Jalium.UI.Media.CompositionTarget? GetCompositionTargetCore() => null;
    }

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "FluentJalium.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("Cannot locate the repository root.");
    }
}
