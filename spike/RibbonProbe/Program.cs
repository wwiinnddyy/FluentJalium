using System.Reflection;
using FluentJalium.Themes;
using Jalium.UI;
using Jalium.UI.Controls;
using Jalium.UI.Controls.Primitives;
using Jalium.UI.Controls.Ribbon;
using Jalium.UI.Interop;
using Jalium.UI.Markup;
using Jalium.UI.Media;
using Jalium.UI.Media.Imaging;
using Jalium.UI.Threading;

namespace RibbonProbe;

/// <summary>
/// R0 of the Ribbon batch. The audit (docs/astra/audits/ribbon.md) lists 21 native types with no default style and
/// no template parts, and four questions that decide what R1 may publish: does a Fluent implicit style reach a
/// derived Button/ToggleButton/CheckBox, does a content template on a self-painted menu branch draw twice, what does
/// the bare shell actually paint, and which advertised members are plain CLR rather than dependency properties.
/// Every answer here is read off the shipped assembly or a mounted element. Nothing in this file is a product style.
/// </summary>
internal static class Program
{
    private static readonly List<string> Lines = [];
    private static string _mode = "all";

    private static readonly string[] TypeNames =
    [
        "Ribbon", "RibbonTab", "RibbonGroup", "RibbonButton", "RibbonToggleButton", "RibbonCheckBox",
        "RibbonTextBox", "RibbonSeparator", "RibbonMenuButton", "RibbonSplitButton", "RibbonComboBox",
        "RibbonMenuItem", "RibbonSplitMenuItem", "RibbonApplicationMenu", "RibbonApplicationMenuItem",
        "RibbonApplicationSplitMenuItem", "RibbonQuickAccessToolBar", "RibbonContextualTabGroup",
        "RibbonGallery", "RibbonGalleryCategory", "RibbonGalleryItem",
    ];

    [STAThread]
    private static int Main(string[] arguments)
    {
        _mode = arguments.Length > 0 ? arguments[0].ToLowerInvariant() : "all";
        try
        {
            var context = RenderContext.GetOrCreateCurrent(RenderBackend.Auto);
            context.DefaultRenderingEngine = RenderingEngine.Impeller;
            ThemeLoader.Initialize();
            var application = new Application();
            FluentThemeManager.Apply(application);
            Run(application);
        }
        catch (Exception exception)
        {
            Note("BOOT threw " + exception.GetType().Name + ": " + Trim(exception.InnerException?.Message ?? exception.Message));
        }

        var path = Path.Combine(AppContext.BaseDirectory, $"ribbon-probe-{_mode}.txt");
        File.WriteAllText(path, string.Join(Environment.NewLine, Lines) + Environment.NewLine);
        Console.WriteLine($"{Lines.Count} lines, mode={_mode}, log: {path}");
        return 0;
    }

    private static void Run(Application application)
    {
        var assembly = typeof(Button).Assembly;
        Note($"ASSEMBLY {assembly.GetName().Version} {assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion}");
        Note($"theme dictionaries={FluentThemeManager.DictionaryNames.Count}");

        if (_mode is "all" or "census") Census(assembly);
        if (_mode is "all" or "absence") Absence(assembly);
        if (_mode is "census" or "absence")
        {
            application.Shutdown();
            return;
        }

        var root = new StackPanel { Margin = new Thickness(16) };
        var window = new Window { Content = root, Width = 900, Height = 700, Title = "Ribbon probe" };
        window.Loaded += (_, _) =>
        {
            try
            {
                Pump(6);
                if (_mode is "all" or "ghost") Ghost(root);
                if (_mode is "all" or "mount") MountEach(root);
                if (_mode is "all" or "shell") Shell(root);
                if (_mode is "all" or "levers") Levers(root);
                if (_mode is "all" or "template") TemplateReach(root);
                if (_mode is "all" or "shelltemplate") ShellTemplate(root);
                if (_mode is "all" or "headertext") HeaderText(root);
            }
            catch (Exception exception)
            {
                Note("PROBE threw " + exception.GetType().Name + ": " + Trim(exception.InnerException?.Message ?? exception.Message));
            }
            finally
            {
                window.Close();
            }
        };
        application.Run(window);
    }

    // ---------- A. what the runtime exports, and what each type's style key is ----------

    private static void Census(Assembly assembly)
    {
        Note("");
        Note("=== A. census: base chain, default style key, template parts ===");
        foreach (var name in TypeNames)
        {
            var type = assembly.GetTypes().FirstOrDefault(candidate => candidate.Name == name && candidate.IsPublic);
            if (type is null)
            {
                Note($"TYPE {name}: ABSENT");
                continue;
            }

            var chain = new List<string>();
            for (var current = type; current is not null && current != typeof(object); current = current.BaseType)
                chain.Add(current.Name);
            var parts = type.GetCustomAttributes(inherit: true)
                .Where(attribute => attribute.GetType().Name == "TemplatePartAttribute")
                .Select(attribute => attribute.GetType().GetProperty("Name")?.GetValue(attribute)?.ToString() ?? "?")
                .ToArray();
            var renders = type.GetMethods(BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Any(method => method.Name is "OnRender" or "OnPaint");
            Note($"TYPE {name}: [{string.Join(" <- ", chain)}] sealed={type.IsSealed} parts=[{string.Join(",", parts)}] ownRender={renders}");
        }

        Note("");
        Note("=== A2. dependency property vs plain CLR, per advertised member ===");
        foreach (var (typeName, members) in new[]
                 {
                     ("Ribbon", new[] { "Title", "IsMinimized", "IsDropDownOpen", "IsCollapsed", "ApplicationMenu", "QuickAccessToolBar", "TabHeaderStyle", "TabHeaderTemplate", "MouseOverBackground", "PressedBackground", "CheckedBackground", "FocusedBackground", "WindowIconVisibility", "HelpPaneContent" }),
                     ("RibbonTab", new[] { "IsSelected", "KeyTip", "GroupSizeReductionOrder", "HeaderStyle", "ContextualTabGroupHeader" }),
                     ("RibbonGroup", new[] { "SmallImageSource", "LargeImageSource" }),
                     ("RibbonButton", new[] { "Label", "SmallImageSource", "LargeImageSource", "KeyTip", "ToolTipTitle", "ToolTipDescription" }),
                     ("RibbonToggleButton", new[] { "Label", "SmallImageSource", "LargeImageSource", "KeyTip" }),
                     ("RibbonTextBox", new[] { "Label", "SmallImageSource", "KeyTip" }),
                     ("RibbonCheckBox", new[] { "Label", "SmallImageSource", "KeyTip" }),
                     ("RibbonMenuButton", new[] { "Label", "IsDropDownOpen", "DropDownHeight", "SmallImageSource", "LargeImageSource", "KeyTip", "MouseOverBackground", "PressedBackground", "CheckedBackground", "FocusedBackground", "IsInQuickAccessToolBar" }),
                     ("RibbonSplitButton", new[] { "Command", "CommandParameter", "IsCheckable", "IsChecked", "LabelPosition", "CheckedBackground" }),
                     ("RibbonComboBox", new[] { "IsEditable", "IsReadOnly", "Text", "StaysOpenOnEdit", "SelectionBoxWidth", "SelectionBoxItem" }),
                     ("RibbonMenuItem", new[] { "ImageSource", "KeyTip", "MouseOverBackground", "PressedBackground", "CheckedBackground", "DropDownHeight" }),
                     ("RibbonQuickAccessToolBar", new[] { "IsCustomizeMenuButtonVisible", "IsOverflowOpen", "CustomizeMenuItems" }),
                     ("RibbonContextualTabGroup", new[] { "Header", "Background", "IsGroupVisible", "IsVisible" }),
                     ("RibbonGallery", new[] { "SelectedItem", "SelectedValue", "MinColumnCount", "MaxColumnCount", "CanUserFilter" }),
                     ("RibbonGalleryCategory", new[] { "MinColumnCount", "MaxColumnCount" }),
                     ("RibbonGalleryItem", new[] { "IsSelected", "KeyTip" }),
                 })
        {
            var type = assembly.GetTypes().FirstOrDefault(candidate => candidate.Name == typeName && candidate.IsPublic);
            if (type is null) continue;
            var readings = members.Select(member =>
            {
                var property = type.GetProperty(member, BindingFlags.Public | BindingFlags.Instance | BindingFlags.FlattenHierarchy);
                if (property is null) return $"{member}=ABSENT";
                // A `new` CLR property hides a base dependency property of the same name. Looking the field up with
                // FlattenHierarchy would find the base's and report DP, so the field is sought on the exact type that
                // declares the property being read.
                var field = property.DeclaringType?.GetField(member + "Property", BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly);
                return $"{member}={(field is not null ? "DP" : "CLR")}(declared={property.DeclaringType?.Name})";
            });
            Note($"MEMBER {typeName}: {string.Join(" ", readings)}");
        }
    }

    // ---------- B. what the audit says is missing, checked against the assembly ----------

    private static void Absence(Assembly assembly)
    {
        Note("");
        Note("=== B. absence assertions ===");
        foreach (var name in new[] { "RibbonWindow", "RibbonControlGroup", "RibbonTwoLineText", "RibbonControlService", "KeyTipService", "RibbonKeyTipService" })
            Note($"ABSENT-CHECK {name}: {(assembly.GetTypes().Any(candidate => candidate.Name == name) ? "PRESENT" : "absent")}");

        var keyTipTypes = assembly.GetTypes().Where(candidate => candidate.Name.Contains("KeyTip", StringComparison.Ordinal)).Select(candidate => candidate.FullName).ToArray();
        Note($"KEYTIP types in assembly: [{string.Join(", ", keyTipTypes)}]");

        var tab = assembly.GetTypes().FirstOrDefault(candidate => candidate.Name == "RibbonTab");
        if (tab is not null)
        {
            var reduction = tab.GetMethods(BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance)
                .Where(method => method.Name.Contains("Reduc", StringComparison.OrdinalIgnoreCase) || method.Name.Contains("Size", StringComparison.OrdinalIgnoreCase))
                .Select(method => method.Name).Distinct().ToArray();
            Note($"REDUCTION methods on RibbonTab: [{string.Join(", ", reduction)}]");
            var order = tab.GetField("GroupSizeReductionOrderProperty", BindingFlags.Public | BindingFlags.Static);
            Note($"REDUCTION order DP present={order is not null}; readers={string.Join(", ", tab.GetMethods(BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance).Where(method => method.Name.Contains("Reduc", StringComparison.OrdinalIgnoreCase)).Select(method => method.Name))}");
        }

        var ribbon = assembly.GetTypes().FirstOrDefault(candidate => candidate.Name == "Ribbon");
        if (ribbon is not null)
        {
            var contextual = ribbon.GetField("ContextualTabGroupsProperty", BindingFlags.Public | BindingFlags.Static);
            Note($"CONTEXTUAL ContextualTabGroupsProperty={contextual is not null}; ContextualTabGroupsSourceProperty={ribbon.GetField("ContextualTabGroupsSourceProperty", BindingFlags.Public | BindingFlags.Static) is not null}");
        }
    }

    // ---------- C. self-painted menu branch: colour-only vs content template ----------

    private const string ColourOnly = @"
<ResourceDictionary xmlns='http://schemas.jalium.ui/2024'
                    xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
  <Style x:Key='ProbeColourOnly' TargetType='RibbonMenuItem'>
    <Setter Property='Background' Value='#FF202020'/>
    <Setter Property='Foreground' Value='#FFFF4040'/>
  </Style>
</ResourceDictionary>";

    private const string ContentTemplate = @"
<ResourceDictionary xmlns='http://schemas.jalium.ui/2024'
                    xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
  <ControlTemplate x:Key='ProbeTemplate' TargetType='RibbonMenuItem'>
    <Border x:Name='ProbeRoot' Background='#FF00FF00' Padding='6'>
      <TextBlock x:Name='ProbeLabel' Text='{TemplateBinding Header}' Foreground='#FF0000FF'/>
    </Border>
  </ControlTemplate>
  <Style x:Key='ProbeTemplated' TargetType='RibbonMenuItem'>
    <Setter Property='Template' Value='{StaticResource ProbeTemplate}'/>
  </Style>
</ResourceDictionary>";

    private static void Ghost(Panel root)
    {
        Note("");
        Note("=== C. RibbonMenuItem ghost A/B (self-painted base) ===");
        var colour = Read(() => XamlReader.Parse(ColourOnly)) as ResourceDictionary;
        var templated = Read(() => XamlReader.Parse(ContentTemplate)) as ResourceDictionary;
        Note($"PARSE colourOnly={colour is not null} templated={templated is not null}");

        foreach (var (label, style) in new[]
                 {
                     ("bare", (Style?)null),
                     ("colour-only", Read(() => colour?["ProbeColourOnly"]) as Style),
                     ("content-template", Read(() => templated?["ProbeTemplated"]) as Style),
                 })
        {
            var item = new RibbonMenuItem { Header = "Probe item", Width = 200, Height = 32 };
            if (style is not null) item.Style = style;
            root.Children.Add(item);
            var frames = Pump(6, 900);
            var picture = Capture(item);
            Note($"GHOST {label}: frames={frames} style={item.Style is not null} template={item.Template is not null} " +
                 $"size={item.ActualWidth:0.##}x{item.ActualHeight:0.##} visualChildren={VisualCount(item)} " +
                 $"colours={picture.Histogram.Count} painted={Painted(picture.Histogram)} top=[{Top(picture.Histogram)}]");
            Note($"GHOST {label} tree: {Tree(item, 3)}");
            root.Children.Remove(item);
            Pump(2, 400);
        }
    }

    // ---------- D. each type mounted under the Fluent theme ----------

    private static void MountEach(Panel root)
    {
        Note("");
        Note("=== D. mount each type under FluentThemeManager: does an implicit style arrive? ===");
        foreach (var name in TypeNames)
        {
            var element = Read(() => Create(name)) as FrameworkElement;
            if (element is null)
            {
                Note($"MOUNT {name}: could not construct");
                continue;
            }

            element.Width = 220;
            element.Height = 40;
            root.Children.Add(element);
            var frames = Pump(4, 700);
            var styleKey = Read(() => DefaultStyleKey(element));
            Note($"MOUNT {name}: frames={frames} style={element.Style is not null} template={Read(() => TemplateOf(element)) is not null} " +
                 $"defaultStyleKey={styleKey ?? "null"} size={element.ActualWidth:0.##}x{element.ActualHeight:0.##} " +
                 $"visualChildren={VisualCount(element)} background={BrushColor(Read(() => BackgroundOf(element)) as Brush)}");
            root.Children.Remove(element);
            Pump(2, 400);
        }
    }

    private static object? Create(string name) => name switch
    {
        "Ribbon" => new Ribbon(),
        "RibbonTab" => new RibbonTab { Header = "Tab" },
        "RibbonGroup" => new RibbonGroup { Header = "Group" },
        "RibbonButton" => new RibbonButton { Label = "Button", Content = "Button" },
        "RibbonToggleButton" => new RibbonToggleButton { Label = "Toggle", Content = "Toggle" },
        "RibbonCheckBox" => new RibbonCheckBox { Content = "Check" },
        "RibbonTextBox" => new RibbonTextBox { Text = "Text" },
        "RibbonSeparator" => new RibbonSeparator(),
        "RibbonMenuButton" => new RibbonMenuButton { Label = "Menu" },
        "RibbonSplitButton" => new RibbonSplitButton { Label = "Split" },
        "RibbonComboBox" => new RibbonComboBox(),
        "RibbonMenuItem" => new RibbonMenuItem { Header = "Item" },
        "RibbonSplitMenuItem" => new RibbonSplitMenuItem { Header = "Split item" },
        "RibbonApplicationMenu" => new RibbonApplicationMenu(),
        "RibbonApplicationMenuItem" => new RibbonApplicationMenuItem { Header = "App item" },
        "RibbonApplicationSplitMenuItem" => new RibbonApplicationSplitMenuItem { Header = "App split" },
        "RibbonQuickAccessToolBar" => new RibbonQuickAccessToolBar(),
        "RibbonContextualTabGroup" => new RibbonContextualTabGroup { Header = "Context" },
        "RibbonGallery" => new RibbonGallery(),
        "RibbonGalleryCategory" => new RibbonGalleryCategory { Header = "Category" },
        "RibbonGalleryItem" => new RibbonGalleryItem { Content = "Gallery item" },
        _ => null,
    };

    // ---------- E. the shell: what a real Ribbon paints with no style of ours ----------

    private static void Shell(Panel root)
    {
        Note("");
        Note("=== E. bare Ribbon shell ===");
        var ribbon = BuildShell();
        var home = (RibbonTab)ribbon.Items[0]!;
        var insert = (RibbonTab)ribbon.Items[1]!;

        root.Children.Add(ribbon);
        var frames = Pump(10, 1500);
        var picture = Capture(ribbon);
        Note($"SHELL frames={frames} style={ribbon.Style is not null} template={Read(() => TemplateOf(ribbon)) is not null} " +
             $"size={ribbon.ActualWidth:0.##}x{ribbon.ActualHeight:0.##} visualChildren={VisualCount(ribbon)} " +
             $"colours={picture.Histogram.Count} painted={Painted(picture.Histogram)} top=[{Top(picture.Histogram)}]");
        Note($"SHELL selectedIndex={ribbon.SelectedIndex} selectedItem={ribbon.SelectedItem?.GetType().Name ?? "null"}");
        Note($"SHELL tab0 isSelected={home.IsSelected} tab1 isSelected={insert.IsSelected} tabRibbon={(home.Ribbon is not null)}");
        Note($"SHELL tree: {Tree(ribbon, 5)}");

        ribbon.IsMinimized = true;
        Pump(6, 900);
        Note($"SHELL minimized: IsMinimized={ribbon.IsMinimized} IsCollapsed={ribbon.IsCollapsed} height={ribbon.ActualHeight:0.##} visualChildren={VisualCount(ribbon)}");
        ribbon.IsMinimized = false;
        Pump(6, 900);

        ribbon.SelectedIndex = 1;
        Pump(6, 900);
        Note($"SHELL after select 1: selectedIndex={ribbon.SelectedIndex} tab0={home.IsSelected} tab1={insert.IsSelected}");

        var minimizedPicture = Capture(ribbon);
        Note($"SHELL restored colours={minimizedPicture.Histogram.Count} painted={Painted(minimizedPicture.Histogram)}");
        root.Children.Remove(ribbon);
        Pump(2, 400);
    }

    private static Ribbon BuildShell()
    {
        var ribbon = new Ribbon { Title = "Probe ribbon", Width = 820, Height = 260 };
        var home = new RibbonTab { Header = "Home" };
        var clipboard = new RibbonGroup { Header = "Clipboard" };
        clipboard.Items.Add(new RibbonButton { Label = "Paste", Content = "Paste" });
        clipboard.Items.Add(new RibbonToggleButton { Label = "Bold", Content = "Bold" });
        clipboard.Items.Add(new RibbonCheckBox { Content = "Keep" });
        clipboard.Items.Add(new RibbonTextBox { Text = "find", Width = 90 });
        clipboard.Items.Add(new RibbonSeparator());
        var font = new RibbonGroup { Header = "Font" };
        var combo = new RibbonComboBox { Width = 120 };
        combo.Items.Add("Segoe UI");
        combo.Items.Add("Calibri");
        font.Items.Add(combo);
        var menu = new RibbonMenuButton { Label = "More" };
        menu.Items.Add(new RibbonMenuItem { Header = "First" });
        menu.Items.Add(new RibbonMenuItem { Header = "Second" });
        font.Items.Add(menu);
        var split = new RibbonSplitButton { Label = "Split" };
        split.Items.Add(new RibbonMenuItem { Header = "Option" });
        font.Items.Add(split);
        home.Items.Add(clipboard);
        home.Items.Add(font);
        var insert = new RibbonTab { Header = "Insert" };
        var gallery = new RibbonGallery { Width = 200, Height = 80 };
        var category = new RibbonGalleryCategory { Header = "Shapes" };
        category.Items.Add(new RibbonGalleryItem { Content = "One" });
        category.Items.Add(new RibbonGalleryItem { Content = "Two" });
        gallery.Items.Add(category);
        var galleryGroup = new RibbonGroup { Header = "Gallery" };
        galleryGroup.Items.Add(gallery);
        insert.Items.Add(galleryGroup);
        ribbon.Items.Add(home);
        ribbon.Items.Add(insert);
        ribbon.SelectedIndex = 0;

        var applicationMenu = new RibbonApplicationMenu();
        applicationMenu.Items.Add(new RibbonApplicationMenuItem { Header = "New" });
        applicationMenu.Items.Add(new RibbonApplicationMenuItem { Header = "Open" });
        applicationMenu.FooterPaneContent = new TextBlock { Text = "Footer" };
        ribbon.ApplicationMenu = applicationMenu;
        var quickAccess = new RibbonQuickAccessToolBar();
        quickAccess.Items.Add(new RibbonButton { Label = "Save", Content = "S" });
        ribbon.QuickAccessToolBar = quickAccess;
        return ribbon;
    }

    // ---------- F. which surfaces a colour-only style can actually move ----------

    private static void Levers(Panel root)
    {
        Note("");
        Note("=== F. colour levers on the bare shell: what moves pixels ===");
        var ribbon = BuildShell();
        root.Children.Add(ribbon);
        Pump(10, 1500);
        var baseline = Capture(ribbon);
        Note($"LEVER baseline colours={baseline.Histogram.Count} painted={Painted(baseline.Histogram)} top=[{Top(baseline.Histogram)}]");

        var home = (RibbonTab)ribbon.Items[0]!;
        var group = (RibbonGroup)home.Items[0]!;
        var button = (RibbonButton)group.Items[0]!;
        var textBox = (RibbonTextBox)group.Items[3]!;
        var separator = (RibbonSeparator)group.Items[4]!;
        var font = (RibbonGroup)home.Items[1]!;
        var menuButton = (RibbonMenuButton)font.Items[1]!;
        var menuItem = (RibbonMenuItem)menuButton.Items[0]!;
        var dark = new SolidColorBrush(Color.FromRgb(0xE4, 0x00, 0x00));
        var surface = new SolidColorBrush(Color.FromRgb(0xF3, 0xF3, 0xF3));
        var accent = new SolidColorBrush(Color.FromRgb(0x00, 0x78, 0xD4));

        foreach (var (label, apply, restore) in new (string, Action, Action)[]
                 {
                     ("ribbon.Foreground", () => ribbon.Foreground = dark, () => ribbon.ClearValue(Control.ForegroundProperty)),
                     ("ribbon.Background", () => ribbon.Background = surface, () => ribbon.ClearValue(Control.BackgroundProperty)),
                     ("ribbon.FontSize", () => ribbon.FontSize = 20, () => ribbon.ClearValue(Control.FontSizeProperty)),
                     ("tab.Foreground", () => home.Foreground = dark, () => home.ClearValue(Control.ForegroundProperty)),
                     ("tab.Background", () => home.Background = surface, () => home.ClearValue(Control.BackgroundProperty)),
                     ("group.Background", () => group.Background = surface, () => group.ClearValue(Control.BackgroundProperty)),
                     ("group.Foreground", () => group.Foreground = dark, () => group.ClearValue(Control.ForegroundProperty)),
                     ("button.Foreground", () => button.Foreground = accent, () => button.ClearValue(Control.ForegroundProperty)),
                     ("button.Background", () => button.Background = surface, () => button.ClearValue(Control.BackgroundProperty)),
                     ("textbox.Foreground", () => textBox.Foreground = accent, () => textBox.ClearValue(Control.ForegroundProperty)),
                     ("separator.Background", () => separator.Background = accent, () => separator.ClearValue(Control.BackgroundProperty)),
                     ("separator.StrokeBrush", () => separator.StrokeBrush = accent, () => separator.ClearValue(Separator.StrokeBrushProperty)),
                     ("separator.StrokeThickness", () => separator.StrokeThickness = 4, () => separator.ClearValue(Separator.StrokeThicknessProperty)),
                     ("menuButton.Foreground", () => menuButton.Foreground = accent, () => menuButton.ClearValue(Control.ForegroundProperty)),
                     ("menuItem.Foreground", () => menuItem.Foreground = accent, () => menuItem.ClearValue(Control.ForegroundProperty)),
                     ("menuItem.Background", () => menuItem.Background = surface, () => menuItem.ClearValue(Control.BackgroundProperty)),
                 })
        {
            apply();
            Pump(6, 900);
            var picture = Capture(ribbon);
            var moved = picture.Histogram.Count != baseline.Histogram.Count || Painted(picture.Histogram) != Painted(baseline.Histogram);
            Note($"LEVER {label}: colours={picture.Histogram.Count} painted={Painted(picture.Histogram)} moved={moved} top=[{Top(picture.Histogram)}]");
            restore();
            Pump(4, 700);
        }

        root.Children.Remove(ribbon);
        Pump(2, 400);
    }

    // ---------- G. did the Fluent implicit row reach the derived template bases? ----------

    private static void TemplateReach(Panel root)
    {
        Note("");
        Note("=== G. template reach: derived Ribbon type vs its plain base ===");
        foreach (var (label, derived, plain) in new (string, Func<Control>, Func<Control>)[]
                 {
                     ("Button", () => new RibbonButton { Label = "B", Content = "B" }, () => new Button { Content = "B" }),
                     ("ToggleButton", () => new RibbonToggleButton { Label = "T", Content = "T" }, () => new ToggleButton { Content = "T" }),
                     ("CheckBox", () => new RibbonCheckBox { Content = "C" }, () => new CheckBox { Content = "C" }),
                     ("TextBox", () => new RibbonTextBox { Text = "x" }, () => new TextBox { Text = "x" }),
                     ("Menu", () => new RibbonMenuButton { Label = "M" }, () => new Menu()),
                     ("ComboBox", () => new RibbonComboBox(), () => new ComboBox()),
                 })
        {
            foreach (var (kind, create) in new[] { ("derived", derived), ("plain", plain) })
            {
                var element = create();
                element.Width = 200;
                element.Height = 40;
                root.Children.Add(element);
                Pump(4, 700);
                Note($"REACH {label}/{kind}: template={Read(() => TemplateOf(element)) is not null} tree={Tree(element, 4)}");
                root.Children.Remove(element);
                Pump(2, 400);
            }
        }
    }

    // ---------- H. can the shell carry an ItemsPresenter template and keep the native pipeline? ----------

    private const string ShellTemplates = @"
<ResourceDictionary xmlns='http://schemas.jalium.ui/2024'
                    xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
  <ControlTemplate x:Key='ProbeRibbonTemplate' TargetType='Ribbon'>
    <Border x:Name='ProbeShellRoot' Background='{TemplateBinding Background}' Padding='4'>
      <ItemsPresenter />
    </Border>
  </ControlTemplate>
  <ControlTemplate x:Key='ProbeTabTemplate' TargetType='RibbonTab'>
    <Border x:Name='ProbeTabRoot' Background='{TemplateBinding Background}' Padding='2'>
      <DockPanel>
        <ContentPresenter DockPanel.Dock='Top' ContentSource='Header' />
        <ItemsPresenter />
      </DockPanel>
    </Border>
  </ControlTemplate>
  <ControlTemplate x:Key='ProbeGroupTemplate' TargetType='RibbonGroup'>
    <Border x:Name='ProbeGroupRoot' Background='{TemplateBinding Background}' Padding='2'>
      <DockPanel>
        <ContentPresenter DockPanel.Dock='Bottom' ContentSource='Header' />
        <ItemsPresenter />
      </DockPanel>
    </Border>
  </ControlTemplate>
  <Style x:Key='ProbeRibbonStyle' TargetType='Ribbon'>
    <Setter Property='Template' Value='{StaticResource ProbeRibbonTemplate}'/>
    <Setter Property='Background' Value='#FFF3F3F3'/>
    <Setter Property='Foreground' Value='#E4000000'/>
  </Style>
  <Style x:Key='ProbeTabStyle' TargetType='RibbonTab'>
    <Setter Property='Template' Value='{StaticResource ProbeTabTemplate}'/>
    <Setter Property='Foreground' Value='#E4000000'/>
  </Style>
  <Style x:Key='ProbeGroupStyle' TargetType='RibbonGroup'>
    <Setter Property='Template' Value='{StaticResource ProbeGroupTemplate}'/>
    <Setter Property='Foreground' Value='#E4000000'/>
  </Style>
</ResourceDictionary>";

    private static void ShellTemplate(Panel root)
    {
        Note("");
        Note("=== H. shell with an ItemsPresenter template ===");
        var dictionary = Read(() => XamlReader.Parse(ShellTemplates)) as ResourceDictionary;
        Note($"PARSE shellTemplates={dictionary is not null}");
        if (dictionary is null) return;

        var ribbon = BuildShell();
        ribbon.Style = Read(() => dictionary["ProbeRibbonStyle"]) as Style;
        foreach (var tab in ribbon.Items.OfType<RibbonTab>())
        {
            tab.Style = Read(() => dictionary["ProbeTabStyle"]) as Style;
            foreach (var group in tab.Items.OfType<RibbonGroup>())
                group.Style = Read(() => dictionary["ProbeGroupStyle"]) as Style;
        }

        root.Children.Add(ribbon);
        var frames = Pump(12, 2000);
        var picture = Capture(ribbon);
        Note($"SHELLTPL frames={frames} size={ribbon.ActualWidth:0.##}x{ribbon.ActualHeight:0.##} colours={picture.Histogram.Count} painted={Painted(picture.Histogram)} top=[{Top(picture.Histogram)}]");
        Note($"SHELLTPL all colours: {string.Join(" ", picture.Histogram.OrderBy(entry => entry.Key).Select(entry => $"#{entry.Key:X6}:{entry.Value}"))}");
        Note($"SHELLTPL dark ink pixels={picture.Histogram.Where(entry => entry.Key < 0x800000).Sum(entry => entry.Value)}");
        Note($"SHELLTPL tree: {Tree(ribbon, 10)}");
        foreach (var tab in ribbon.Items.OfType<RibbonTab>())
        {
            Note($"SHELLTPL tab '{tab.Header}': size={tab.ActualWidth:0.##}x{tab.ActualHeight:0.##} children={VisualCount(tab)} fg={BrushColor(tab.Foreground)}");
            foreach (var group in tab.Items.OfType<RibbonGroup>())
                Note($"SHELLTPL   group '{group.Header}': size={group.ActualWidth:0.##}x{group.ActualHeight:0.##} children={VisualCount(group)} fg={BrushColor(group.Foreground)} items={group.Items.Count}");
        }
        var home = (RibbonTab)ribbon.Items[0]!;
        var insert = (RibbonTab)ribbon.Items[1]!;
        Note($"SHELLTPL selection: index={ribbon.SelectedIndex} tab0={home.IsSelected} tab1={insert.IsSelected} tabRibbon={(home.Ribbon is not null)}");

        ribbon.SelectedIndex = 1;
        Pump(6, 900);
        Note($"SHELLTPL after select 1: index={ribbon.SelectedIndex} tab0={home.IsSelected} tab1={insert.IsSelected}");

        ribbon.Background = new SolidColorBrush(Color.FromRgb(0x00, 0x78, 0xD4));
        Pump(6, 900);
        var moved = Capture(ribbon);
        Note($"SHELLTPL background lever: colours={moved.Histogram.Count} painted={Painted(moved.Histogram)} top=[{Top(moved.Histogram)}]");

        ribbon.IsMinimized = true;
        Pump(6, 900);
        Note($"SHELLTPL minimized: IsMinimized={ribbon.IsMinimized} IsCollapsed={ribbon.IsCollapsed} height={ribbon.ActualHeight:0.##}");
        ribbon.IsMinimized = false;
        Pump(4, 700);

        root.Children.Remove(ribbon);
        Pump(2, 400);
    }

    // ---------- I. why the templated shell paints no text ----------

    private const string HeaderVariants = @"
<ResourceDictionary xmlns='http://schemas.jalium.ui/2024'
                    xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
  <ControlTemplate x:Key='VariantPresenter' TargetType='RibbonTab'>
    <Border Background='{TemplateBinding Background}' Padding='4'>
      <StackPanel>
        <ContentPresenter ContentSource='Header' />
        <ItemsPresenter />
      </StackPanel>
    </Border>
  </ControlTemplate>
  <ControlTemplate x:Key='VariantTextBlock' TargetType='RibbonTab'>
    <Border Background='{TemplateBinding Background}' Padding='4'>
      <StackPanel>
        <TextBlock Text='{TemplateBinding Header}' Foreground='{TemplateBinding Foreground}' />
        <ItemsPresenter />
      </StackPanel>
    </Border>
  </ControlTemplate>
  <ControlTemplate x:Key='VariantAttached' TargetType='RibbonTab'>
    <Border Background='{TemplateBinding Background}' Padding='4'>
      <StackPanel>
        <ContentPresenter ContentSource='Header' TextElement.Foreground='{TemplateBinding Foreground}' TextElement.FontSize='14' />
        <ItemsPresenter />
      </StackPanel>
    </Border>
  </ControlTemplate>
</ResourceDictionary>";

    private static void HeaderText(Panel root)
    {
        Note("");
        Note("=== I. header text under a host template: three variants ===");
        var dictionary = Read(() => XamlReader.Parse(HeaderVariants)) as ResourceDictionary;
        Note($"PARSE headerVariants={dictionary is not null}");
        if (dictionary is null) return;

        foreach (var key in new[] { "VariantPresenter", "VariantTextBlock", "VariantAttached" })
        {
            var tab = new RibbonTab { Header = "Home", Width = 400, Height = 120 };
            tab.Foreground = new SolidColorBrush(Color.FromRgb(0xE4, 0x00, 0x00));
            tab.Background = new SolidColorBrush(Color.FromRgb(0xF3, 0xF3, 0xF3));
            var group = new RibbonGroup { Header = "Clipboard" };
            group.Items.Add(new RibbonButton { Label = "Paste", Content = "Paste" });
            tab.Items.Add(group);
            tab.Template = Read(() => dictionary[key]) as ControlTemplate;

            root.Children.Add(tab);
            var frames = Pump(10, 1500);
            var picture = Capture(tab);
            var dark = picture.Histogram.Where(entry => entry.Key < 0x800000).Sum(entry => entry.Value);
            Note($"HEADER {key}: frames={frames} size={tab.ActualWidth:0.##}x{tab.ActualHeight:0.##} colours={picture.Histogram.Count} dark={dark} top=[{Top(picture.Histogram)}]");
            foreach (var text in FindAll<TextBlock>(tab, 8))
                Note($"HEADER {key} textblock: text='{text.Text}' size={text.ActualWidth:0.##}x{text.ActualHeight:0.##} fg={BrushColor(text.Foreground)} fontSize={text.FontSize} visible={text.IsVisible}");
            Note($"HEADER {key} tree: {Tree(tab, 7)}");
            root.Children.Remove(tab);
            Pump(2, 400);
        }
    }

    private static IEnumerable<T> FindAll<T>(object root, int depth) where T : class
    {
        if (depth <= 0) yield break;
        if (root is T match) yield return match;
        var count = VisualCount(root);
        for (var index = 0; index < count && index < 16; index++)
        {
            var child = VisualAt(root, index);
            if (child is null) continue;
            foreach (var found in FindAll<T>(child, depth - 1)) yield return found;
        }
    }

    // ---------- helpers ----------

    private static object? DefaultStyleKey(object element)
    {
        for (var type = element.GetType(); type is not null; type = type.BaseType)
        {
            var property = type.GetProperty("DefaultStyleKey", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
            if (property is not null) return property.GetValue(element);
        }

        return null;
    }

    private static object? TemplateOf(object element)
    {
        for (var type = element.GetType(); type is not null; type = type.BaseType)
        {
            var property = type.GetProperty("Template", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly);
            if (property is not null) return property.GetValue(element);
        }

        return null;
    }

    private static object? BackgroundOf(object element)
    {
        for (var type = element.GetType(); type is not null; type = type.BaseType)
        {
            var property = type.GetProperty("Background", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly);
            if (property is not null) return property.GetValue(element);
        }

        return null;
    }

    private static int VisualCount(object element)
    {
        var property = element.GetType().GetProperty("InternalVisualChildrenCount", BindingFlags.NonPublic | BindingFlags.Instance)
                       ?? element.GetType().GetProperty("VisualChildrenCount", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance);
        return Read(() => property?.GetValue(element)) is int count ? count : -1;
    }

    private static object? VisualAt(object element, int index)
    {
        var method = element.GetType().GetMethod("GetVisualChild", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance, [typeof(int)]);
        return Read(() => method?.Invoke(element, [index]));
    }

    private static string Tree(object element, int depth)
    {
        if (depth <= 0) return "…";
        var count = VisualCount(element);
        var name = element.GetType().Name;
        if (element is FrameworkElement { Name.Length: > 0 } named) name += "#" + named.Name;
        if (count <= 0) return name;
        var children = new List<string>();
        for (var index = 0; index < count && index < 12; index++)
        {
            var child = VisualAt(element, index);
            children.Add(child is null ? "?" : Tree(child, depth - 1));
        }

        return name + "(" + string.Join(", ", children) + ")";
    }

    private static (Dictionary<uint, int> Histogram, int Width, int Height) Capture(FrameworkElement element)
    {
        var width = (int)element.ActualWidth;
        var height = (int)element.ActualHeight;
        if (width <= 0 || height <= 0) return ([], 0, 0);
        var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormat.Bgr32);
        bitmap.Render(element);
        var buffer = new byte[width * 4 * height];
        bitmap.CopyPixels(new Int32Rect(0, 0, width, height), buffer, width * 4, 0);
        var histogram = new Dictionary<uint, int>();
        for (var offset = 0; offset + 3 < buffer.Length; offset += 4)
        {
            var key = (uint)(buffer[offset + 2] << 16 | buffer[offset + 1] << 8 | buffer[offset]);
            histogram[key] = histogram.GetValueOrDefault(key) + 1;
        }

        return (histogram, width, height);
    }

    private static int Painted(Dictionary<uint, int> histogram) => histogram.Where(entry => entry.Key != 0).Sum(entry => entry.Value);

    private static string Top(Dictionary<uint, int> histogram) =>
        string.Join(" ", histogram.OrderByDescending(entry => entry.Value).Take(5)
            .Select(entry => $"#{entry.Key:X6}:{entry.Value}"));

    private static string BrushColor(Brush? brush)
    {
        if (brush is null) return "null";
        var color = brush.GetType().GetProperty("Color")?.GetValue(brush) as Color?;
        return color is null ? Trim(brush.ToString() ?? "?") : $"#{color.Value.A:X2}{color.Value.R:X2}{color.Value.G:X2}{color.Value.B:X2}";
    }

    private static T? Read<T>(Func<T?> action) where T : class
    {
        try
        {
            return action();
        }
        catch (Exception exception)
        {
            Note("  read threw " + exception.GetType().Name + ": " + Trim(exception.InnerException?.Message ?? exception.Message));
            return null;
        }
    }

    private static object? Read(Func<object?> action)
    {
        try
        {
            return action();
        }
        catch (Exception exception)
        {
            Note("  read threw " + exception.GetType().Name + ": " + Trim(exception.InnerException?.Message ?? exception.Message));
            return null;
        }
    }

    private static void Note(string line) => Lines.Add(line);

    private static string Trim(string text) => text.Replace('\r', ' ').Replace('\n', ' ').Trim();

    private static int Pump(int frames = 6, int budgetMilliseconds = 1500)
    {
        var frame = new DispatcherFrame();
        var dispatcher = Dispatcher.CurrentDispatcher;
        var seen = 0;
        var deadline = Environment.TickCount64 + budgetMilliseconds;
        void OnRendering(object? sender, EventArgs arguments)
        {
            seen++;
            if (seen >= frames || Environment.TickCount64 > deadline) frame.Continue = false;
        }

        EventHandler handler = OnRendering;
        CompositionTarget.Rendering += handler;
        using var watchdog = new System.Threading.Timer(_ => dispatcher.InvokeAsync(() => frame.Continue = false));
        watchdog.Change(TimeSpan.FromMilliseconds(budgetMilliseconds * 2L), System.Threading.Timeout.InfiniteTimeSpan);
        Dispatcher.PushFrame(frame);
        CompositionTarget.Rendering -= handler;
        return seen;
    }
}