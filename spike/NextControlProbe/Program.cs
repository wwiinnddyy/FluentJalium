using System.Collections.ObjectModel;
using System.Reflection;
using Jalium.UI;
using Jalium.UI.Controls;
using Jalium.UI.Controls.Primitives;
using Jalium.UI.Controls.Themes;
using Jalium.UI.Documents;
using Jalium.UI.Input;
using Jalium.UI.Interop;
using Jalium.UI.Markup;
using Jalium.UI.Media;

namespace NextControlProbe;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        var context = RenderContext.GetOrCreateCurrent(RenderBackend.Auto);
        context.DefaultRenderingEngine = RenderingEngine.Impeller;
        ThemeLoader.Initialize();
        var app = new Application();
        ThemeManager.Initialize(app);

        var assembly = typeof(Button).Assembly;
        Console.WriteLine($"ASSEMBLY {assembly.GetName().Version} {assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion}");
        foreach (var name in new[] { "GridSplitter", "Thumb", "SelectorBar", "SelectorBarItem", "ItemContainer", "Selector", "ItemsControl", "ItemsRepeater", "ItemsView", "StackLayout", "ContentPresenter", "Label", "ScrollBar", "RichTextBox", "DatePicker", "TimePicker", "Calendar", "ColorPicker", "NavigationBackButton", "RadioMenuItem", "TwoPaneView", "SplitView", "PagerControl" })
        {
            var type = assembly.GetTypes().FirstOrDefault(candidate => candidate.Name == name && candidate.IsPublic);
            Console.WriteLine($"TYPE {name}: {(type is null ? "ABSENT" : Describe(type))}");
        }

        foreach (var name in new[] { "TouchDevice", "TouchEventArgs", "PointerEventArgs", "PointerPoint", "Pointer", "AutomationPeer", "FrameworkElementAutomationPeer", "ItemsControlAutomationPeer", "ItemAutomationPeer", "ISelectionProvider", "ISelectionItemProvider", "PatternInterface", "SelectionItemPatternIdentifiers", "AutomationControlType" })
        {
            var type = assembly.GetTypes().FirstOrDefault(candidate => candidate.Name == name && candidate.IsPublic);
            Console.WriteLine($"REFLECT {name}: {(type is null ? "ABSENT" : $"{type.FullName} ctors=[{string.Join(" | ", type.GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).Select(c => c.ToString()))}] methods=[{string.Join(" || ", type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(m => m.ToString()).Distinct())}]")}");
        }
        foreach (var type in assembly.GetTypes().Where(candidate => typeof(TouchDevice).IsAssignableFrom(candidate)))
            Console.WriteLine($"TOUCHTYPE {type.FullName} abstract={type.IsAbstract} ctors=[{string.Join(" | ", type.GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).Select(c => c.ToString()))}]");
        ProbeRichTextBox(app);
        app.Shutdown();
    }

    private static string Describe(Type type)
    {
        var chain = new List<string>();
        for (var current = type; current is not null && current != typeof(object); current = current.BaseType)
            chain.Add(current.Name);
        var declared = type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Select(property => $"{property.PropertyType.Name}:{property.Name}");
        var methods = type.GetMethods(BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(method => method.Name.StartsWith("On", StringComparison.Ordinal))
            .Select(method => method.Name);
        return $"{type.FullName} [{string.Join(" <- ", chain)}] props=[{string.Join(", ", declared)}] overrides=[{string.Join(", ", methods)}]";
    }

    private static void ProbeGridSplitter(Application app)
    {
        var splitter = new GridSplitter { Name = "Splitter", Background = new SolidColorBrush(Color.FromRgb(0xFF, 0x00, 0xFF)) };
        var grid = new Grid { Width = 320, Height = 160 };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(100) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(6) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(100) });
        Grid.SetColumn(splitter, 1);
        grid.Children.Add(splitter);
        var window = new Window { Content = grid, Width = 320, Height = 160 };
        window.Loaded += (_, _) =>
        {
            Console.WriteLine($"SPLITTER initial style={splitter.Style is not null} template={splitter.Template is not null} bg={BrushColor(splitter.Background)} local={Value(splitter.ReadLocalValue(Control.BackgroundProperty))} actual={splitter.ActualWidth}x{splitter.ActualHeight} cols={string.Join(",", grid.ColumnDefinitions.Select(column => column.ActualWidth))}");
            splitter.ApplyTemplate();
            Console.WriteLine($"SPLITTER afterApply style={splitter.Style is not null} template={splitter.Template is not null} children={Children(splitter)} local={Value(splitter.ReadLocalValue(Control.BackgroundProperty))}");
            splitter.RaiseEvent(new DragStartedEventArgs(0, 0) { RoutedEvent = Thumb.DragStartedEvent, Source = splitter });
            splitter.RaiseEvent(new DragDeltaEventArgs(20, 0) { RoutedEvent = Thumb.DragDeltaEvent, Source = splitter });
            splitter.RaiseEvent(new DragCompletedEventArgs(20, 0, false) { RoutedEvent = Thumb.DragCompletedEvent, Source = splitter });
            Console.WriteLine($"SPLITTER afterDrag bg={BrushColor(splitter.Background)} local={Value(splitter.ReadLocalValue(Control.BackgroundProperty))} cols={string.Join(",", grid.ColumnDefinitions.Select(column => $"{column.Width.Value}:{column.Width.GridUnitType}:{column.ActualWidth}"))}");

            foreach (var constructor in typeof(KeyEventArgs).GetConstructors())
                Console.WriteLine($"KEYCTOR {constructor}");
            window.Close();
        };
        app.Run(window);
    }

    private static void ProbeSelectorBar(Application app)
    {
        var first = new ProbeItem { Text = "First", Child = new Border { Width = 10, Height = 10 } };
        var second = new ProbeItem { Text = "Second" };
        foreach (var item in new[] { first, second })
        {
            item.Template = (ControlTemplate)XamlReader.Parse("""
                <ControlTemplate xmlns="http://schemas.jalium.ui/2024"
                                 xmlns:local="clr-namespace:NextControlProbe;assembly=NextControlProbe"
                                 TargetType="local:ProbeItem">
                  <Border x:Name="PART_ContainerRoot">
                    <StackPanel Orientation="Horizontal">
                      <TextBlock x:Name="PART_TextVisual" Text="{TemplateBinding Text}" />
                      <ContentPresenter x:Name="PART_ChildVisual" Content="{TemplateBinding Child}" />
                    </StackPanel>
                  </Border>
                </ControlTemplate>
                """)!;
        }
        var bar = new ProbeBar();
        bar.Items.Add(first);
        bar.Items.Add(second);
        bar.Template = (ControlTemplate)XamlReader.Parse("""
            <ControlTemplate xmlns="http://schemas.jalium.ui/2024"
                             xmlns:local="clr-namespace:NextControlProbe;assembly=NextControlProbe"
                             TargetType="local:ProbeBar">
              <ScrollViewer HorizontalScrollBarVisibility="Auto" VerticalScrollBarVisibility="Disabled">
                <local:ProbeItemsControl x:Name="PART_ItemsView">
                  <local:ProbeItemsControl.ItemsPanel>
                    <ItemsPanelTemplate><StackPanel Orientation="Horizontal" /></ItemsPanelTemplate>
                  </local:ProbeItemsControl.ItemsPanel>
                </local:ProbeItemsControl>
              </ScrollViewer>
            </ControlTemplate>
            """)!;
        var window = new Window { Content = bar, Width = 320, Height = 120 };
        window.Loaded += (_, _) =>
        {
            bar.ApplyTemplate();
            window.UpdateLayout();
            Console.WriteLine($"SELECTOR items={bar.Items.Count} selected={bar.SelectedItem?.Text ?? "null"} host={bar.ItemsView?.Items.Count} children={Children(bar)}");
            Console.WriteLine($"SELECTOR item={Children(first)} text={first.ActualWidth}x{first.ActualHeight} logicalChild={first.Content is not null}");
            first.IsSelected = true;
            Console.WriteLine($"SELECTOR selected={bar.SelectedItem?.Text ?? "null"} events={bar.Changes}");
            bar.Items.Remove(first);
            Console.WriteLine($"SELECTOR removed selected={bar.SelectedItem?.Text ?? "null"} owner={first.Owner is not null}");
            window.Close();
        };
        app.Run(window);
    }

    private static void ProbeRichTextBox(Application app)
    {
        var ink = new SolidColorBrush(Color.FromRgb(0x12, 0x34, 0x56));
        var document = new FlowDocument(new Paragraph(new Run("Original")
        {
            Foreground = ink,
            FontWeight = FontWeights.Bold,
        }));
        var editor = new RichTextBox { Document = document, Width = 320, Height = 120, IsReadOnly = true };
        var window = new Window { Content = editor, Width = 360, Height = 180 };
        window.Loaded += (_, _) =>
        {
            editor.ApplyTemplate();
            window.UpdateLayout();
            var setters = editor.Style?.Setters.Cast<object>().OfType<Setter>()
                .Select(setter => setter.Property?.Name ?? setter.PropertyName).ToArray() ?? [];
            var triggers = editor.Style?.Triggers.Cast<object>().OfType<Trigger>()
                .Select(trigger => trigger.Property?.Name).ToArray() ?? [];
            Console.WriteLine($"RICH style={editor.Style is not null} template={editor.Template is not null} children={Children(editor)} setters=[{string.Join(",", setters)}] triggers=[{string.Join(",", triggers)}]");
            Console.WriteLine($"RICH surface bg={BrushColor(editor.Background)} fg={BrushColor(editor.Foreground)} border={BrushColor(editor.BorderBrush)} thickness={editor.BorderThickness} padding={editor.Padding} selection={BrushColor(editor.SelectionBrush)} caret={BrushColor(editor.CaretBrush)} actual={editor.ActualWidth}x{editor.ActualHeight}");
            editor.IsReadOnly = false;
            editor.SelectAll();
            editor.Selection.Text = "Changed";
            Console.WriteLine($"RICH edited text={document.GetText().Replace("\n", "\\n", StringComparison.Ordinal)} canUndo={editor.CanUndo}");
            Console.WriteLine($"RICH undo={editor.Undo()} text={document.GetText().Replace("\n", "\\n", StringComparison.Ordinal)} run={((Run)((Paragraph)document.Blocks[0]).Inlines[0]).Text} ink={ReferenceEquals(ink, ((Run)((Paragraph)document.Blocks[0]).Inlines[0]).Foreground)} bold={((Run)((Paragraph)document.Blocks[0]).Inlines[0]).FontWeight}");
            editor.IsReadOnly = true;
            Console.WriteLine($"RICH focus={editor.Focus()} focused={editor.IsKeyboardFocused} border={BrushColor(editor.BorderBrush)}");
            window.Close();
        };
        app.Run(window);
    }

    private static string BrushColor(Brush? brush) => brush is SolidColorBrush solid ? solid.Color.ToString() : brush?.GetType().Name ?? "null";
    private static string Value(object? value) => value is null ? "null" : ReferenceEquals(value, DependencyProperty.UnsetValue) ? "Unset" : value.ToString() ?? value.GetType().Name;
    private static string Children(DependencyObject root)
    {
        var names = new List<string>();
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(root); index++)
        {
            if (VisualTreeHelper.GetChild(root, index) is FrameworkElement child)
                names.Add($"{child.GetType().Name}:{child.Name}");
        }
        return string.Join(",", names);
    }
}

public sealed class ProbeItem : ContentControl
{
    public ProbeItem()
    {
        UseTemplateContentManagement();
        DefaultStyleKey = typeof(ProbeItem);
    }

    public string Text { get; set; } = "";
    public UIElement? Child { get; set; }
    public bool IsSelected { get; set; }
    public ProbeBar? Owner { get; set; }
}

public sealed class ProbeItemsControl : ItemsControl
{
    protected override bool IsItemItsOwnContainerOverride(object item) => item is ProbeItem;
    protected override DependencyObject GetContainerForItemOverride() => new ProbeItem();
}

public sealed class ProbeBar : Control
{
    public ObservableCollection<ProbeItem> Items { get; } = [];
    public ProbeItem? SelectedItem { get; set; }
    public int Changes { get; set; }
    public ItemsControl? ItemsView { get; private set; }

    public ProbeBar()
    {
        Items.CollectionChanged += (_, args) =>
        {
            foreach (ProbeItem item in args.OldItems ?? Array.Empty<ProbeItem>()) item.Owner = null;
            foreach (ProbeItem item in args.NewItems ?? Array.Empty<ProbeItem>()) item.Owner = this;
            if (SelectedItem is not null && !Items.Contains(SelectedItem)) { SelectedItem = null; Changes++; }
        };
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        ItemsView = GetTemplateChild("PART_ItemsView") as ItemsControl;
        if (ItemsView is not null) ItemsView.ItemsSource = Items;
    }
}
