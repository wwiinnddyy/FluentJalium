using System.Diagnostics;
using System.Text;
using FluentJalium.Controls;
using FluentJalium.Themes;
using Jalium.UI;
using Jalium.UI.Controls;
using Jalium.UI.Interop;
using Jalium.UI.Markup;
using Jalium.UI.Media;
using Jalium.UI.Threading;

// Throwaway probe: does the TOP pane's selection indicator travel, or teleport?
//
// The left pane's indicator was measured by sampling the rendered pixels; this probe reads the indicator element's
// own Canvas.Left once per rendered frame, which is the value the animation actually drives. The question is
// whether the horizontal axis behaves like the vertical one: many intermediate positions (a slide) or one
// (a teleport). The answer decides whether the fix that restored the left pane's slide also restored the top
// pane's, because the two share one animator.
//
// Read-backs only: no property name is taken on faith, every number printed here was read off a mounted element.

internal static class Program
{
    private static Application? _application;
    private static readonly List<string> Lines = [];

    [STAThread]
    private static int Main()
    {
        var renderContext = RenderContext.GetOrCreateCurrent(RenderBackend.Auto);
        renderContext.DefaultRenderingEngine = RenderingEngine.Impeller;
        ThemeLoader.Initialize();
        _application = new Application();
        FluentThemeManager.Apply(_application);

        var view = new FluentNavigationView
        {
            Width = 520,
            Height = 200,
            PaneDisplayMode = FluentJalium.Controls.NavigationViewPaneDisplayMode.Top,
            CompactModeThresholdWidth = 1,
        };

        var items = new[]
        {
            new FluentNavigationItem { Content = "Overview" },
            new FluentNavigationItem { Content = "Collections" },
            new FluentNavigationItem { Content = "Documents" },
            new FluentNavigationItem { Content = "Settings" },
        };
        foreach (var item in items) view.MenuItems.Add(item);

        var window = new Window { Width = 620, Height = 320, Content = view };
        _application.MainWindow = window;
        window.Show();
        window.Activate();

        Pump(12);

        Note("host", $"view.ActualWidth={view.ActualWidth:F1} ActualHeight={view.ActualHeight:F1}");
        Note("host", $"IsTopNavigation={IsTop(view)} PaneDisplayMode={view.PaneDisplayMode}");
        Note("host", $"AnimationsEnabled={FluentThemeManager.AnimationsEnabled} ReduceMotion={FluentThemeManager.ReduceMotion}");

        // The template part the animation drives. Its name is read out of the template rather than assumed.
        var indicator = IndicatorOf(view);
        Note("host", indicator is null
            ? "PART_TopSelectionIndicator not found on the mounted view"
            : $"indicator found: Width={indicator.Width} Height={indicator.Height}");

        if (indicator is null) { Flush(); return 1; }

        // --- leg 1: nothing selected -> select the first item. This is the initial placement, not a slide.
        view.SelectedItem = items[0];
        Pump(6);
        Note("leg1", $"selected '{items[0].Content}': Canvas.Left={Canvas.GetLeft(indicator):F2} Top={Canvas.GetTop(indicator):F2}");

        // --- leg 2: jump to the LAST item. The widest travel available in this strip.
        var trace = new List<(long Tick, double Left, double Width)>();
        var stopwatch = Stopwatch.StartNew();
        view.SelectedItem = items[^1];

        void OnRendering(object? sender, EventArgs arguments)
        {
            trace.Add((stopwatch.ElapsedMilliseconds, Canvas.GetLeft(indicator), indicator.Width));
        }

        CompositionTarget.Rendering += OnRendering;
        Pump(45, 2000);
        CompositionTarget.Rendering -= OnRendering;

        Note("leg2", $"frames sampled: {trace.Count}");
        var first = trace.Count > 0 ? trace[0].Left : double.NaN;
        var last = trace.Count > 0 ? trace[^1].Left : double.NaN;
        Note("leg2", $"first Canvas.Left={first:F2} last Canvas.Left={last:F2} travelled={Math.Abs(last - first):F2}px");

        var distinct = trace.Select(t => Math.Round(t.Left, 1)).Distinct().Count();
        Note("leg2", $"distinct Left values across frames: {distinct} of {trace.Count} frames");

        foreach (var (tick, left, width) in trace)
        {
            Note("trace", $"t={tick,4}ms Left={left,9:F2} Width={width,6:F2}");
        }

        // --- leg 3: the same travel with motion off. The contract is an instant landing, not a shortened slide.
        FluentThemeManager.ReduceMotion = true;
        Pump(4);
        var trace2 = new List<(long Tick, double Left)>();
        var sw2 = Stopwatch.StartNew();
        view.SelectedItem = items[0];
        void OnRendering2(object? sender, EventArgs arguments)
        {
            trace2.Add((sw2.ElapsedMilliseconds, Canvas.GetLeft(indicator)));
        }

        CompositionTarget.Rendering += OnRendering2;
        Pump(30, 1500);
        CompositionTarget.Rendering -= OnRendering2;
        FluentThemeManager.ReduceMotion = false;

        Note("leg3", $"reduce-motion frames sampled: {trace2.Count}");
        var distinct2 = trace2.Select(t => Math.Round(t.Left, 1)).Distinct().Count();
        Note("leg3", $"distinct Left values across frames: {distinct2} of {trace2.Count} frames");
        foreach (var (tick, left) in trace2)
        {
            Note("trace2", $"t={tick,4}ms Left={left,9:F2}");
        }

        Note("verdict", distinct > 3
            ? $"SLIDE: {distinct} distinct positions - the top indicator travels."
            : distinct <= 1
                ? "TELEPORT: the indicator changed position without an intermediate frame."
                : $"PARTIAL: only {distinct} distinct positions.");
        Note("verdict", distinct2 <= 1
            ? "REDUCE MOTION: lands in one frame, as the contract says."
            : $"REDUCE MOTION: {distinct2} distinct positions - it still animates with motion off.");

        Flush();
        return 0;
    }

    private static bool IsTop(FluentNavigationView view) => view.PaneDisplayMode == FluentJalium.Controls.NavigationViewPaneDisplayMode.Top;

    /// <summary>
    /// The indicator the animator drives. Its name is the template part the view declares, so it is read out of
    /// the applied template rather than assumed to exist.
    /// </summary>
    private static Border? IndicatorOf(FluentNavigationView view)
    {
        var template = view.Template;
        if (template is null) return null;
        var byName = template.FindName("PART_TopSelectionIndicator", view);
        return byName as Border;
    }

    private static void Note(string tag, string message) => Lines.Add($"[{tag}] {message}");

    private static void Flush()
    {
        var text = string.Join(Environment.NewLine, Lines);
        Console.WriteLine(text);
        var path = Path.Combine(AppContext.BaseDirectory, "top-indicator-probe.txt");
        try { File.WriteAllText(path, text, new UTF8Encoding(false)); } catch { /* the console output is the record */ }
    }

    private static void Pump(int frames, int budgetMilliseconds = 800)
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
    }
}
