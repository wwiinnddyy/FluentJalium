using System.Collections.ObjectModel;
using FluentJalium.Controls;
using FluentJalium.Tests.Pixel;
using Jalium.UI;
using Jalium.UI.Controls;

namespace FluentJalium.Tests;

[Collection(AstraThemeRuntimeCollection.Name)]
public sealed class AstraItemsRepeaterTests
{
    private readonly AstraThemeRuntimeFixture _fixture;

    public AstraItemsRepeaterTests(AstraThemeRuntimeFixture fixture) => _fixture = fixture;

    [Fact]
    public void Repeater_realizes_every_item_and_maps_elements_by_occurrence()
    {
        _fixture.Run(() =>
        {
            var repeater = new FluentItemsRepeater
            {
                ItemsSource = new[] { "same", "same", "third" },
                Layout = new FluentStackLayout { Spacing = 5 }
            };
            PixelHarness.Build(repeater, 200, 120);

            Assert.Equal(Orientation.Vertical, Assert.IsType<FluentStackLayout>(repeater.Layout).Orientation);
            Assert.True(repeater.TryGetElement(0, out var first));
            Assert.True(repeater.TryGetElement(1, out var second));
            Assert.True(repeater.TryGetElement(2, out var third));
            Assert.NotNull(first);
            Assert.NotNull(second);
            Assert.NotNull(third);
            Assert.NotSame(first, second);
            Assert.Equal(0, repeater.GetElementIndex(first));
            Assert.Equal(1, repeater.GetElementIndex(second));
            Assert.Equal(2, repeater.GetElementIndex(third));
            Assert.False(repeater.TryGetElement(3, out var missing));
            Assert.Null(missing);
            Assert.Equal(-1, repeater.GetElementIndex(new Border()));
            Assert.Same(repeater, ItemsControl.ItemsControlFromItemContainer(first));
        });
    }

    [Fact]
    public void Repeater_uses_native_templates_content_and_logical_ownership()
    {
        _fixture.Run(() =>
        {
            var items = new[] { new SizedItem(20, 10), new SizedItem(30, 15) };
            var template = new DataTemplate();
            template.SetVisualTree(() => new SizedBorder(20, 10));
            var repeater = new FluentItemsRepeater { ItemsSource = items, ItemTemplate = template };
            PixelHarness.Build(repeater, 200, 120);

            var container = Assert.IsType<ContentPresenter>(repeater.GetElement(0));
            Assert.Same(items[0], container.DataContext);
            Assert.Same(items[0], container.Content);
            Assert.Same(template, container.ContentTemplate);
            Assert.Same(items[0], repeater.ItemContainerGenerator.ItemFromContainer(container));
            Assert.Same(repeater, ItemsControl.ItemsControlFromItemContainer(container));
            Assert.NotNull(PixelHarness.Descendant<SizedBorder>(container));
        });
    }

    [Fact]
    public void Repeater_layout_replacement_repositions_existing_elements()
    {
        _fixture.Run(() =>
        {
            var repeater = new FluentItemsRepeater
            {
                ItemsSource = new[] { new SizedItem(20, 10), new SizedItem(30, 15) },
                ItemTemplate = SizedTemplate(),
                Layout = new FluentStackLayout { Spacing = 5 }
            };
            PixelHarness.Build(repeater, 200, 120);
            var panel = Assert.IsType<FluentLayoutPanel>(PixelHarness.Descendant<FluentLayoutPanel>(repeater));
            Assert.Same(repeater.Layout, panel.Layout);
            Assert.Equal(2, panel.Children.Count);
            var first = repeater.GetElement(0)!;
            var second = repeater.GetElement(1)!;
            Assert.Equal(15, second.TranslatePoint(new Point(), repeater).Y, 1);

            repeater.Layout = new FluentStackLayout { Orientation = Orientation.Horizontal, Spacing = 7 };
            Assert.True(PixelHarness.SettleFrames(4) >= 4, "the render pump stalled before the replacement layout was arranged.");

            Assert.Equal(27, second.TranslatePoint(new Point(), repeater).X, 1);
            Assert.Equal(0, second.TranslatePoint(new Point(), repeater).Y, 1);
            Assert.Same(first, repeater.GetElement(0));
            Assert.Same(second, repeater.GetElement(1));
        });
    }

    [Fact]
    public void Repeater_applies_layout_to_an_explicit_custom_items_panel()
    {
        _fixture.Run(() =>
        {
            var repeater = new FluentItemsRepeater
            {
                ItemsSource = new[] { new SizedItem(20, 10), new SizedItem(30, 15) },
                ItemTemplate = SizedTemplate(),
                ItemsPanel = new ItemsPanelTemplate { PanelType = typeof(FluentLayoutPanel) },
                Layout = new FluentStackLayout { Spacing = 5 },
            };
            PixelHarness.Build(repeater, 200, 120);

            var panel = Assert.IsType<FluentLayoutPanel>(PixelHarness.Descendant<FluentLayoutPanel>(repeater));
            Assert.Same(repeater.Layout, panel.Layout);
            Assert.Equal(15, repeater.GetElement(1)!.TranslatePoint(new Point(), repeater).Y, 1);
        });
    }

    [Fact]
    public void Repeater_tracks_observable_collection_changes_and_lifecycle_events()
    {
        _fixture.Run(() =>
        {
            var source = new ObservableCollection<string> { "a", "b", "c" };
            var repeater = new FluentItemsRepeater { ItemsSource = source };
            var prepared = new List<(UIElement Element, int Index)>();
            var clearing = new List<(UIElement Element, int Index)>();
            repeater.ElementPrepared += (_, args) => prepared.Add((args.Element, args.Index));
            repeater.ElementClearing += (_, args) => clearing.Add((args.Element, args.Index));
            PixelHarness.Build(repeater, 200, 120);
            Assert.Equal(3, prepared.Count);

            source.Add("d");
            PixelHarness.Settle(4);
            Assert.Equal(4, repeater.ItemContainerGenerator.ItemCount);
            Assert.Equal(4, prepared.Count);
            Assert.True(repeater.TryGetElement(3, out var added));

            var removed = repeater.GetElement(1)!;
            source.RemoveAt(1);
            PixelHarness.Settle(4);
            Assert.Equal(3, repeater.ItemContainerGenerator.ItemCount);
            Assert.False(repeater.TryGetElement(3, out _));
            Assert.Contains((removed, 1), clearing);
            Assert.Same(added, repeater.GetElement(2));
            Assert.Equal(2, repeater.GetElementIndex(added!));

            source[1] = "replacement";
            PixelHarness.Settle(4);
            Assert.Equal("replacement", repeater.ItemContainerGenerator.ItemFromContainer(repeater.GetElement(1)!));

            source.Clear();
            PixelHarness.Settle(4);
            Assert.Empty(repeater.ItemContainerGenerator.Items);
            Assert.False(repeater.TryGetElement(0, out _));
            Assert.Equal(prepared.Count, clearing.Count);
        });
    }

    private static DataTemplate SizedTemplate()
    {
        var template = new DataTemplate();
        template.SetVisualTree(() => new SizedBorder(20, 10));
        return template;
    }

    private sealed record SizedItem(double Width, double Height);

    private sealed class SizedBorder(double width, double height) : Border
    {
        protected override Size MeasureOverride(Size availableSize) => new Size(width, height);
    }
}
