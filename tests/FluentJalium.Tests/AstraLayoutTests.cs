using FluentJalium.Controls;
using FluentJalium.Tests.Pixel;
using FluentJalium.Themes;
using Jalium.UI;
using Jalium.UI.Controls;

namespace FluentJalium.Tests;

[Collection(AstraThemeRuntimeCollection.Name)]
public sealed class AstraLayoutTests
{
    private readonly AstraThemeRuntimeFixture _fixture;

    public AstraLayoutTests(AstraThemeRuntimeFixture fixture)
    {
        _fixture = fixture;
        _fixture.Run(() =>
        {
            FluentThemeManager.ApplyTheme(FluentThemeVariant.Light);
            FluentThemeManager.ApplyAccent(null);
        });
    }

    [Fact]
    public void Layout_defaults_match_the_pinned_WinUI_contract()
    {
        _fixture.Run(() =>
        {
            var stack = new FluentStackLayout();
            Assert.Equal(Orientation.Vertical, stack.Orientation);
            Assert.Equal(0d, stack.Spacing);

            var uniform = new FluentUniformGridLayout();
            Assert.Equal(Orientation.Horizontal, uniform.Orientation);
            Assert.Equal(0d, uniform.MinItemWidth);
            Assert.Equal(0d, uniform.MinItemHeight);
            Assert.Equal(0d, uniform.MinRowSpacing);
            Assert.Equal(0d, uniform.MinColumnSpacing);
            Assert.Equal(FluentUniformGridLayoutItemsJustification.Start, uniform.ItemsJustification);
            Assert.Equal(FluentUniformGridLayoutItemsStretch.None, uniform.ItemsStretch);
            Assert.Equal(-1, uniform.MaximumRowsOrColumns);

            var flow = new FluentFlowLayout();
            Assert.Equal(Orientation.Horizontal, flow.Orientation);
            Assert.Equal(0d, flow.LineSpacing);
            Assert.Equal(0d, flow.MinItemSpacing);
            Assert.Equal(FluentFlowLayoutLineAlignment.Start, flow.LineAlignment);
        });
    }

    [Fact]
    public void StackLayout_stacks_in_both_directions_and_keeps_spacing()
    {
        _fixture.Run(() =>
        {
            var stack = new CapturingStackLayout { Spacing = 7 };
            var vertical = Panel(stack, [Item(30, 10), Item(20, 20), Item(40, 15)], new Size(200, 200));
            Assert.Equal(7d, stack.Spacing);
            Assert.Equal(59d, stack.Desired.Height, 1);
            Assert.Equal(0, Slot(vertical, 0).X, 1);
            Assert.Equal(200, Slot(vertical, 0).Width, 1);
            Assert.Equal(17, Slot(vertical, 1).Y, 1);
            Assert.Equal(44, Slot(vertical, 2).Y, 1);

            var horizontal = Panel(new FluentStackLayout { Orientation = Orientation.Horizontal, Spacing = 5 },
                [Item(30, 10), Item(20, 20), Item(40, 15)], new Size(200, 200));
            horizontal.Measure(new Size(200, 200));
            horizontal.Arrange(new Rect(0, 0, 200, 200));
            Assert.Equal(35, Slot(horizontal, 1).X, 1);
            Assert.Equal(60, Slot(horizontal, 2).X, 1);
            Assert.Equal(200, Slot(horizontal, 0).Height, 1);
        });
    }

    [Fact]
    public void UniformGrid_uses_one_cell_size_and_honors_a_zero_maximum_as_one()
    {
        _fixture.Run(() =>
        {
            var panel = Panel(new FluentUniformGridLayout
            {
                MinItemWidth = 40,
                MinItemHeight = 25,
                MinColumnSpacing = 5,
                MinRowSpacing = 7,
                MaximumRowsOrColumns = 0
            }, [Item(90, 90), Item(90, 90), Item(90, 90)], new Size(200, 200));
            panel.Measure(new Size(200, 200));
            panel.Arrange(new Rect(0, 0, 200, 200));

            Assert.Equal(40, Slot(panel, 0).Width, 1);
            Assert.Equal(25, Slot(panel, 0).Height, 1);
            Assert.Equal(32, Slot(panel, 1).Y, 1);
            Assert.Equal(64, Slot(panel, 2).Y, 1);
        });
    }

    [Fact]
    public void UniformGrid_fill_and_uniform_stretch_expand_the_correct_axes()
    {
        _fixture.Run(() =>
        {
            var fill = Panel(new FluentUniformGridLayout
            {
                MinItemWidth = 40,
                MinItemHeight = 20,
                ItemsStretch = FluentUniformGridLayoutItemsStretch.Fill
            }, [Item(40, 20), Item(40, 20), Item(40, 20)], new Size(130, 100));
            fill.Measure(new Size(130, 100));
            fill.Arrange(new Rect(0, 0, 130, 100));
            Assert.Equal(130d / 3, Slot(fill, 0).Width, 1);
            Assert.Equal(20d, Slot(fill, 0).Height, 1);

            var uniform = Panel(new FluentUniformGridLayout
            {
                MinItemWidth = 40,
                MinItemHeight = 20,
                ItemsStretch = FluentUniformGridLayoutItemsStretch.Uniform
            }, [Item(40, 20), Item(40, 20), Item(40, 20)], new Size(130, 100));
            uniform.Measure(new Size(130, 100));
            uniform.Arrange(new Rect(0, 0, 130, 100));
            Assert.Equal(130d / 3, Slot(uniform, 0).Width, 1);
            Assert.Equal(20d * (10d / 3) / 40 + 20, Slot(uniform, 0).Height, 1);
        });
    }

    [Fact]
    public void UniformGrid_justifies_the_partial_final_line_independently()
    {
        _fixture.Run(() =>
        {
            var panel = Panel(new FluentUniformGridLayout
            {
                MinItemWidth = 40,
                MinItemHeight = 20,
                MaximumRowsOrColumns = 2,
                ItemsJustification = FluentUniformGridLayoutItemsJustification.SpaceBetween
            }, [Item(40, 20), Item(40, 20), Item(40, 20)], new Size(100, 100));
            panel.Measure(new Size(100, 100));
            panel.Arrange(new Rect(0, 0, 100, 100));
            Assert.Equal(60, Slot(panel, 1).X, 1);
            Assert.Equal(0, Slot(panel, 2).X, 1);
            Assert.Equal(20, Slot(panel, 2).Y, 1);
        });
    }

    [Fact]
    public void FlowLayout_wraps_variable_items_and_aligns_each_line()
    {
        _fixture.Run(() =>
        {
            var panel = Panel(new FluentFlowLayout
            {
                MinItemSpacing = 10,
                LineSpacing = 5,
                LineAlignment = FluentFlowLayoutLineAlignment.Center
            }, [Item(40, 20), Item(30, 35), Item(40, 10)], new Size(90, 120));
            panel.Measure(new Size(90, 120));
            panel.Arrange(new Rect(0, 0, 90, 120));

            Assert.Equal(55, Slot(panel, 1).X, 1);
            Assert.Equal(25, Slot(panel, 2).X, 1);
            Assert.Equal(40, Slot(panel, 2).Y, 1);
            Assert.Equal(35, Slot(panel, 1).Height, 1);
        });
    }

    [Fact]
    public void LayoutPanel_applies_padding_after_the_layout_positions_children()
    {
        _fixture.Run(() =>
        {
            var panel = new FluentLayoutPanel
            {
                Layout = new FluentStackLayout { Spacing = 5 },
                Padding = new Thickness(10, 7, 0, 0)
            };
            panel.Children.Add(Item(20, 10));
            panel.Children.Add(Item(20, 10));
            PixelHarness.Build(panel, 100, 100);
            PixelHarness.Settle(4);
            Assert.Equal(10, Slot(panel, 0).X, 1);
            Assert.Equal(7, Slot(panel, 0).Y, 1);
            Assert.Equal(22, Slot(panel, 1).Y, 1);
        });
    }

    [Fact]
    public void Layout_invalidation_and_replacement_reach_the_host()
    {
        _fixture.Run(() =>
        {
            var first = new CountingLayout();
            var second = new CountingLayout();
            var panel = new FluentLayoutPanel { Layout = first };
            panel.Children.Add(Item(20, 10));
            PixelHarness.Build(panel, 100, 100);
            PixelHarness.Settle(4);
            Assert.Equal(1, first.InitializeCalls);
            var measured = first.MeasureCalls;

            first.RequestMeasure();
            PixelHarness.Settle(4);
            Assert.True(first.MeasureCalls > measured);

            panel.Layout = second;
            PixelHarness.Settle(4);
            Assert.Equal(1, second.InitializeCalls);
            Assert.Equal(1, first.UninitializeCalls);
            Assert.True(second.MeasureCalls > 0);
        });
    }

    [Fact]
    public void One_layout_can_serve_two_hosts_without_sharing_child_bounds()
    {
        _fixture.Run(() =>
        {
            var layout = new FluentStackLayout { Spacing = 3 };
            var first = Panel(layout, [Item(20, 10), Item(20, 15)], new Size(100, 100));
            var second = Panel(layout, [Item(30, 7)], new Size(100, 100));
            first.Measure(new Size(100, 100));
            first.Arrange(new Rect(0, 0, 100, 100));
            second.Measure(new Size(100, 100));
            second.Arrange(new Rect(0, 0, 100, 100));
            Assert.Equal(13, Slot(first, 1).Y, 1);
            Assert.Equal(100, Slot(second, 0).Width, 1);
        });
    }

    private static FluentLayoutPanel Panel(FluentLayout layout, IReadOnlyList<Border> children, Size size)
    {
        var panel = new FluentLayoutPanel { Layout = layout, Width = size.Width, Height = size.Height };
        foreach (var child in children)
        {
            panel.Children.Add(child);
        }

        PixelHarness.Build(panel, (int)size.Width, (int)size.Height);
        PixelHarness.Settle(2);
        return panel;
    }

    private static Border Item(double width, double height) => new SizedBorder(width, height);

    private sealed class SizedBorder(double width, double height) : Border
    {
        protected override Size MeasureOverride(Size availableSize) => new Size(width, height);
    }

    private static Rect Slot(FluentLayoutPanel panel, int index)
    {
        var child = (FrameworkElement)panel.Children[index];
        return new Rect(child.TranslatePoint(new Point(), panel), child.RenderSize);
    }

    private sealed class CapturingStackLayout : FluentStackLayout
    {
        internal Size Desired { get; private set; }

        protected override Size MeasureOverride(FluentNonVirtualizingLayoutContext context, Size availableSize)
        {
            Desired = base.MeasureOverride(context, availableSize);
            return Desired;
        }
    }

    private sealed class CountingLayout : FluentStackLayout
    {
        internal int MeasureCalls { get; private set; }
        internal int InitializeCalls { get; private set; }
        internal int UninitializeCalls { get; private set; }

        internal void RequestMeasure() => InvalidateMeasure();

        protected override void InitializeForContextCore(FluentLayoutContext context)
        {
            InitializeCalls++;
            base.InitializeForContextCore(context);
        }

        protected override void UninitializeForContextCore(FluentLayoutContext context)
        {
            UninitializeCalls++;
            base.UninitializeForContextCore(context);
        }

        protected override Size MeasureOverride(FluentNonVirtualizingLayoutContext context, Size availableSize)
        {
            MeasureCalls++;
            return base.MeasureOverride(context, availableSize);
        }
    }
}
