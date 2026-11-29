using FluentJalium.Controls.Navigation;
using FluentJalium.Tests.Pixel;
using Jalium.UI;
using Jalium.UI.Controls;

namespace FluentJalium.Tests;

[Collection(AstraThemeRuntimeCollection.Name)]
public sealed class AstraTwoPaneViewTests
{
    private readonly AstraThemeRuntimeFixture _fixture;

    public AstraTwoPaneViewTests(AstraThemeRuntimeFixture fixture) => _fixture = fixture;

    [Fact]
    public void Defaults_and_exact_thresholds_match_the_pinned_contract()
    {
        _fixture.Run(() =>
        {
            var view = new FluentTwoPaneView();
            Assert.Null(view.Pane1);
            Assert.Null(view.Pane2);
            Assert.Equal(new GridLength(1, GridUnitType.Auto), view.Pane1Length);
            Assert.Equal(new GridLength(1, GridUnitType.Star), view.Pane2Length);
            Assert.Equal(FluentTwoPaneViewPriority.Pane1, view.PanePriority);
            Assert.Equal(FluentTwoPaneViewMode.SinglePane, view.Mode);
            Assert.Equal(FluentTwoPaneViewWideModeConfiguration.LeftRight, view.WideModeConfiguration);
            Assert.Equal(FluentTwoPaneViewTallModeConfiguration.TopBottom, view.TallModeConfiguration);
            Assert.Equal(641d, view.MinWideModeWidth);
            Assert.Equal(641d, view.MinTallModeHeight);

            view.Pane1 = new Border { Width = 100, Height = 20 };
            view.Pane2 = new Border { Width = 100, Height = 20 };
            PixelHarness.Build(view, 641, 641);
            PixelHarness.Settle(4);
            Assert.Equal(FluentTwoPaneViewMode.SinglePane, view.Mode);
            Assert.Equal(Visibility.Visible, Pane(view, "PART_Pane1ScrollViewer").Visibility);
            Assert.Equal(Visibility.Collapsed, Pane(view, "PART_Pane2ScrollViewer").Visibility);

            PixelHarness.Build(view, 642, 641);
            PixelHarness.Settle(4);
            Assert.Equal(FluentTwoPaneViewMode.Wide, view.Mode);
            Assert.Equal(Visibility.Visible, Pane(view, "PART_Pane2ScrollViewer").Visibility);
        });
    }

    [Fact]
    public void Wide_mode_uses_auto_and_star_lengths_in_the_configured_order()
    {
        _fixture.Run(() =>
        {
            var view = Host();
            view.MinWideModeWidth = 0;
            PixelHarness.Build(view, 300, 200);
            PixelHarness.Settle(4);
            Assert.Equal(FluentTwoPaneViewMode.Wide, view.Mode);
            var root = Assert.IsType<Grid>(PixelHarness.Named(view, "PART_RootGrid"));
            Assert.Equal(300d, root.ActualWidth, 1);
            Assert.Equal(new GridLength(1, GridUnitType.Auto), root.ColumnDefinitions[0].Width);
            Assert.Equal(new GridLength(1, GridUnitType.Star), root.ColumnDefinitions[2].Width);
            var pane1 = Pane(view, "PART_Pane1ScrollViewer");
            Assert.Equal(Visibility.Visible, pane1.Visibility);
            Assert.Equal(0, Grid.GetColumn(pane1));
            Assert.True(root.Children.Contains(pane1));
            Assert.Equal(120d, pane1.DesiredSize.Width, 1);
            Assert.Equal(120d, pane1.RenderSize.Width, 1);
            Assert.Equal(120d, pane1.ActualWidth, 1);
            Assert.Equal(180d, Pane(view, "PART_Pane2ScrollViewer").ActualWidth, 1);
            Assert.Equal(120d, Pane(view, "PART_Pane2ScrollViewer").TranslatePoint(new Point(), view).X, 1);

            view.WideModeConfiguration = FluentTwoPaneViewWideModeConfiguration.RightLeft;
            view.Pane1Length = new GridLength(2, GridUnitType.Star);
            view.Pane2Length = new GridLength(1, GridUnitType.Star);
            PixelHarness.Settle(4);
            Assert.Equal(new GridLength(1, GridUnitType.Star), root.ColumnDefinitions[0].Width);
            Assert.Equal(new GridLength(2, GridUnitType.Star), root.ColumnDefinitions[2].Width);
            Assert.Equal(100d, root.ColumnDefinitions[0].ActualWidth, 1);
            Assert.Equal(200d, root.ColumnDefinitions[2].ActualWidth, 1);
            Assert.Equal(100d, Pane(view, "PART_Pane2ScrollViewer").ActualWidth, 1);
            Assert.Equal(200d, Pane(view, "PART_Pane1ScrollViewer").ActualWidth, 1);
            Assert.Equal(100d, Pane(view, "PART_Pane1ScrollViewer").TranslatePoint(new Point(), view).X, 1);
        });
    }

    [Fact]
    public void Tall_mode_and_width_precedence_follow_available_size()
    {
        _fixture.Run(() =>
        {
            var view = Host();
            PixelHarness.Build(view, 641, 642);
            PixelHarness.Settle(4);
            Assert.Equal(FluentTwoPaneViewMode.Tall, view.Mode);
            Assert.Equal(20d, Pane(view, "PART_Pane1ScrollViewer").ActualHeight, 1);
            Assert.Equal(622d, Pane(view, "PART_Pane2ScrollViewer").ActualHeight, 1);
            Assert.Equal(20d, Pane(view, "PART_Pane2ScrollViewer").TranslatePoint(new Point(), view).Y, 1);

            PixelHarness.Build(view, 642, 642);
            PixelHarness.Settle(4);
            Assert.Equal(FluentTwoPaneViewMode.Wide, view.Mode);

            view.WideModeConfiguration = FluentTwoPaneViewWideModeConfiguration.SinglePane;
            PixelHarness.Settle(4);
            Assert.Equal(FluentTwoPaneViewMode.Tall, view.Mode);
        });
    }

    [Fact]
    public void Priority_and_minimum_updates_rearrange_without_spurious_mode_events()
    {
        _fixture.Run(() =>
        {
            var view = Host();
            var changes = 0;
            view.ModeChanged += (_, _) => changes++;
            PixelHarness.Build(view, 100, 100);
            PixelHarness.Settle(4);
            Assert.Equal(FluentTwoPaneViewMode.SinglePane, view.Mode);

            view.PanePriority = FluentTwoPaneViewPriority.Pane2;
            PixelHarness.Settle(4);
            Assert.Equal(0, changes);
            Assert.Equal(Visibility.Collapsed, Pane(view, "PART_Pane1ScrollViewer").Visibility);
            Assert.Equal(Visibility.Visible, Pane(view, "PART_Pane2ScrollViewer").Visibility);

            view.MinWideModeWidth = -50;
            view.MinTallModeHeight = -20;
            PixelHarness.Settle(4);
            Assert.Equal(0d, view.MinWideModeWidth);
            Assert.Equal(0d, view.MinTallModeHeight);
            Assert.Equal(FluentTwoPaneViewMode.Wide, view.Mode);
            Assert.Equal(1, changes);

            view.WideModeConfiguration = FluentTwoPaneViewWideModeConfiguration.RightLeft;
            PixelHarness.Settle(4);
            Assert.Equal(1, changes);

            view.WideModeConfiguration = FluentTwoPaneViewWideModeConfiguration.SinglePane;
            PixelHarness.Build(view, 100, 101);
            PixelHarness.Settle(4);
            Assert.Equal(FluentTwoPaneViewMode.Tall, view.Mode);
            Assert.Equal(2, changes);

            view.TallModeConfiguration = FluentTwoPaneViewTallModeConfiguration.SinglePane;
            PixelHarness.Build(view, 100, 100);
            PixelHarness.Settle(4);
            Assert.Equal(FluentTwoPaneViewMode.SinglePane, view.Mode);
            Assert.Equal(3, changes);
        });
    }

    [Fact]
    public void Nullable_panes_and_tall_reverse_order_keep_the_content_paths()
    {
        _fixture.Run(() =>
        {
            var view = new FluentTwoPaneView
            {
                PanePriority = FluentTwoPaneViewPriority.Pane2,
                TallModeConfiguration = FluentTwoPaneViewTallModeConfiguration.SinglePane
            };
            PixelHarness.Build(view, 100, 300);
            PixelHarness.Settle(4);
            Assert.Equal(FluentTwoPaneViewMode.SinglePane, view.Mode);
            Assert.Equal(Visibility.Visible, Pane(view, "PART_Pane2ScrollViewer").Visibility);

            view.MinTallModeHeight = 0;
            view.TallModeConfiguration = FluentTwoPaneViewTallModeConfiguration.BottomTop;
            view.Pane1 = new Border { Width = 80, Height = 30 };
            view.Pane2 = new Border { Width = 80, Height = 40 };
            Assert.True(PixelHarness.SettleFrames(4) >= 4, "the render pump stalled before the tall panes were arranged.");
            Assert.Equal(FluentTwoPaneViewMode.Tall, view.Mode);
            Assert.Equal(0d, Pane(view, "PART_Pane2ScrollViewer").TranslatePoint(new Point(), view).Y, 1);
            Assert.Equal(30d, Pane(view, "PART_Pane1ScrollViewer").ActualHeight, 1);
            Assert.Equal(270d, Pane(view, "PART_Pane1ScrollViewer").TranslatePoint(new Point(), view).Y, 1);
            Assert.Same(view.Pane1, Pane(view, "PART_Pane1ScrollViewer").Content);
            Assert.Same(view.Pane2, Pane(view, "PART_Pane2ScrollViewer").Content);

            view.Pane1 = null;
            view.Pane2 = null;
            PixelHarness.Settle(4);
            Assert.Null(Pane(view, "PART_Pane1ScrollViewer").Content);
            Assert.Null(Pane(view, "PART_Pane2ScrollViewer").Content);
        });
    }

    private static FluentTwoPaneView Host() => new()
    {
        Pane1 = new Border { Width = 120, Height = 20 },
        Pane2 = new Border { Width = 100, Height = 20 }
    };

    private static ScrollViewer Pane(FluentTwoPaneView view, string name) =>
        Assert.IsType<ScrollViewer>(PixelHarness.Named(view, name));
}
