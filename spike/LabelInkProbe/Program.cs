using System.Reflection;
using FluentJalium.Themes;
using Jalium.UI;
using Jalium.UI.Controls;
using Jalium.UI.Controls.Themes;
using Jalium.UI.Interop;
using Jalium.UI.Markup;
using Jalium.UI.Media;
using Jalium.UI.Threading;

namespace LabelInkProbe;

/// <summary>
/// The Label leg of AstraFrameworkNameResolutionTests reads the secondary palette instance on the first build and
/// the primary one after a probe install/remove round, with the same construction code. This prints what differs:
/// the Style the element ends up with, whether a local Style value survives, what the implicit lookup answers, and
/// the foreground each build resolves. Nothing here is a product change.
/// </summary>
internal static class Program
{
    private static readonly List<string> Lines = [];
    private static Window? _window;

    [STAThread]
    private static int Main()
    {
        var context = RenderContext.GetOrCreateCurrent(RenderBackend.Auto);
        context.DefaultRenderingEngine = RenderingEngine.Impeller;
        ThemeLoader.Initialize();
        var application = new Application();
        FluentThemeManager.Apply(application);
        FluentThemeManager.ApplyTheme(FluentThemeVariant.Light);

        _window = new Window { Width = 240, Height = 80, Title = "Label ink probe" };
        _window.Show();
        Pump(6);

        var token = FluentThemeManager.GetBrush("TextFillColorSecondaryBrush");
        var primary = FluentThemeManager.GetBrush("TextFillColorPrimaryBrush");
        Note($"token secondary={Ink(token)} primary={Ink(primary)}");
        Note($"implicit lookup typeof(Label)={Describe(application.TryFindResource(typeof(Label)))}");

        Note("");
        Note("=== round 1: no probe, Style=null ===");
        Read("null-style", () => new Label { Content = "Reading", Style = null });

        Note("");
        Note("=== round 2: probe installed under TextSecondary ===");
        application.Resources["TextSecondary"] = new SolidColorBrush(Color.FromRgb(0x12, 0x34, 0x56));
        Note($"implicit lookup after install={Describe(application.TryFindResource(typeof(Label)))}");
        Read("null-style", () => new Label { Content = "Reading", Style = null });

        Note("");
        Note("=== round 3: probe removed ===");
        application.Resources.Remove("TextSecondary");
        Note($"implicit lookup after remove={Describe(application.TryFindResource(typeof(Label)))}");
        Read("null-style", () => new Label { Content = "Reading", Style = null });

        Note("");
        Note("=== controls: no Style assignment at all ===");
        Read("unset-style", () => new Label { Content = "Reading" });
        Read("unset-style-again", () => new Label { Content = "Reading" });

        Note("");
        Note("=== controls: explicit null after a build without it ===");
        var reused = new Label { Content = "Reading" };
        Build(reused);
        Note($"reused before clear: style={Describe(reused.Style)} local={Local(reused)} fg={Ink(reused.Foreground)}");
        reused.Style = null;
        Build(reused);
        Note($"reused after clear: style={Describe(reused.Style)} local={Local(reused)} fg={Ink(reused.Foreground)}");

        Note("");
        Note("=== candidate: an explicit empty Style instead of null ===");
        application.Resources["TextSecondary"] = new SolidColorBrush(Color.FromRgb(0x12, 0x34, 0x56));
        Read("empty-style-probe", () => new Label { Content = "Reading", Style = new Style(typeof(Label)) });
        application.Resources.Remove("TextSecondary");
        Read("empty-style-restored", () => new Label { Content = "Reading", Style = new Style(typeof(Label)) });
        Note($"secondary token instance={Ink(token)}");

        _window.Close();
        application.Shutdown();
        var path = Path.Combine(AppContext.BaseDirectory, "label-ink-probe.txt");
        File.WriteAllText(path, string.Join(Environment.NewLine, Lines) + Environment.NewLine);
        Console.WriteLine($"{Lines.Count} lines, log: {path}");
        return 0;
    }

    private static void Read(string label, Func<Label> create)
    {
        var element = create();
        Note($"{label} fresh: style={Describe(element.Style)} local={Local(element)} fg={Ink(element.Foreground)}");
        Build(element);
        Note($"{label} built: style={Describe(element.Style)} local={Local(element)} fg={Ink(element.Foreground)} template={element.Template is not null}");
    }

    private static void Build(FrameworkElement element)
    {
        element.Width = 200;
        element.Height = 40;
        var root = new Grid();
        root.Children.Add(element);
        _window!.Content = root;
        if (element is Control control) control.ApplyTemplate();
        _window.UpdateLayout();
        Pump(4);
    }

    private static string Local(DependencyObject element)
    {
        var value = element.ReadLocalValue(FrameworkElement.StyleProperty);
        return value == DependencyProperty.UnsetValue ? "UnsetValue" : value is null ? "null" : Describe(value);
    }

    private static string Describe(object? value) => value switch
    {
        null => "null",
        Style style => $"Style(TargetType={style.TargetType?.Name}, setters={style.Setters.Count})",
        _ => value.GetType().Name,
    };

    private static string Ink(object? brush) => brush switch
    {
        SolidColorBrush solid => $"#{solid.Color.A:X2}{solid.Color.R:X2}{solid.Color.G:X2}{solid.Color.B:X2}@{solid.GetHashCode()}",
        null => "null",
        _ => brush.GetType().Name,
    };

    private static void Note(string line) => Lines.Add(line);

    private static int Pump(int frames)
    {
        var frame = new DispatcherFrame();
        var dispatcher = Dispatcher.CurrentDispatcher;
        var seen = 0;
        var deadline = Environment.TickCount64 + 1200;
        void OnRendering(object? sender, EventArgs arguments)
        {
            seen++;
            if (seen >= frames || Environment.TickCount64 > deadline) frame.Continue = false;
        }

        EventHandler handler = OnRendering;
        CompositionTarget.Rendering += handler;
        using var watchdog = new System.Threading.Timer(_ => dispatcher.InvokeAsync(() => frame.Continue = false));
        watchdog.Change(TimeSpan.FromMilliseconds(2400), System.Threading.Timeout.InfiniteTimeSpan);
        Dispatcher.PushFrame(frame);
        CompositionTarget.Rendering -= handler;
        return seen;
    }
}