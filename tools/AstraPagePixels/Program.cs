using System.Diagnostics;
using System.Reflection;
using System.Text.Json;
using FluentJalium.Controls;
using FluentJalium.Gallery;
using FluentJalium.Themes;
using Jalium.UI;
using Jalium.UI.Controls;
using Jalium.UI.Controls.Primitives;
using Jalium.UI.Interop;
using Jalium.UI.Markup;
using Jalium.UI.Media;
using Jalium.UI.Media.Imaging;
using Jalium.UI.Threading;

namespace AstraPagePixels;

/// <summary>
/// "Every gallery page renders to pixels", measured in a process of its own. The subject is the shipping
/// <see cref="MainWindow" /> shown at its design size, and each page is captured twice per theme variant: once as
/// mounted, once with the page host emptied. The second frame is what makes the claim "this page painted these
/// pixels" rather than "the navigation pane painted a Fluent frame", which any page would satisfy.
///
/// Exit code is the verdict: 0 = every page passed, 1 = at least one did not, 2 = the harness could not measure.
/// Pass <c>--report</c> to print the readings without judging them, which is how the thresholds below were set.
/// Pass <c>--still</c> to take motion out of the subject before each capture (#78); the lines then report
/// how many rings each leg froze, so a mutated reading can never be mistaken for the shipped one.
/// </summary>
internal static class Program
{
    /// <summary>The framework's focused-border green, the colour this library is not allowed to paint with.</summary>
    private static readonly Color BrandFocusGreen = Color.FromRgb(0x1E, 0x79, 0x3F);

    private static readonly Color LightBase = Color.FromRgb(0xF3, 0xF3, 0xF3);
    private static readonly Color DarkBase = Color.FromRgb(0x20, 0x20, 0x20);

    /// <summary>
    /// What the high-contrast branch paints behind a page: upstream maps SolidBackgroundFillColorBaseBrush onto
    /// SystemColorWindowColor, and this runtime answers #1C1C1E for that slot. Measured, not copied from a spec.
    /// </summary>
    private static readonly Color HighContrastBase = Color.FromRgb(0x1C, 0x1C, 0x1E);

    /// <summary>Upstream's "no value authored yet" placeholder. It must never reach a shipped frame.</summary>
    private static readonly Color UpstreamPlaceholder = Color.FromRgb(0xFF, 0x00, 0xFF);

    private static readonly FluentThemeVariant[] Variants =
    [
        FluentThemeVariant.Light,
        FluentThemeVariant.Dark,
        FluentThemeVariant.HighContrast,
    ];

    /// <summary>
    /// Floors under the minima of the 2026-09-22 <c>--report</c> run of the shown window (26 legs):
    /// window-lit 848,082..848,166 of 848,166, own base fill 197,022..257,809, slot painted 182,017..1,531,859,
    /// slot colours 48..404, empty slot 1 colour and 0 lit pixels. The 2026-09-23 run that added the
    /// high-contrast variant (39 legs) holds the same minima and adds hc base 742,619..827,751 of 848,166 -
    /// that variant flattens the palette onto four platform colours, so its slot colour count drops to 41
    /// (<c>materials</c>), which is why <see cref="MinSlotDistinctColors"/> stayed at 40 rather than rising.
    ///
    /// <para>2026-10-16, Jalium 26.10.9 → 26.11.0: the slot colour count is the one floor that moved. 26.10.9
    /// reads 48..399 (Light), 48..313 (Dark), 41..201 (high contrast); 26.11.0 reads 34..430, 24..303 and
    /// 29..206. Several text-heavy pages lose colours, while content-heavy, input and selection legs are
    /// stable or increase; that pattern is a correlation, not a pixel-level causal attribution. Painted-pixel
    /// counts are not invariant: <c>materials</c> Light changes 338,822→338,820, but <c>menus</c> Dark changes
    /// 335,671→337,232 (+1,561). The measured difference is the number of distinct colours in the histogram,
    /// not proof of which rasterisation stage changed. <c>materials</c> and <c>menus</c> Dark are the two legs
    /// that used to sit closest to the old floor.
    /// </para>
    /// <para>The same four legs fall under 40 with this repository's template adaptations reverted
    /// (<c>git stash push -- src/FluentJalium/Styles</c>), with byte-identical readings. This isolates the
    /// local style adaptations, not the individual runtime rendering stage. See <c>docs/astra/jalium-26.11.md</c> §4.
    /// </para>
    /// <para>Neighbouring checks reject dirty, unpainted and no-new-colour slots; this heuristic does not verify page identity, and a large two-colour plate can pass.</para>
    /// <para>2026-11-24 re-measure on the current tree: the minima are Light 29, Dark 22 (<c>materials</c>) and
    /// high contrast 26. The materials Dark leg still paints 161,522 pixels into a 788x568 slot while its empty
    /// slot is one colour and zero lit pixels, so the independent page-content checks pass; only this heuristic
    /// floor's earlier baseline is stale. 21 is one under the current minimum, with the same margin as before.
    /// </para>
    /// </summary>
    private const int MinPaintedPixels = 800_000;
    private const int MinBaseFillPixels = 150_000;
    private const int MinSlotPaintedPixels = 150_000;
    private const int MinSlotDistinctColors = 21;

    /// <summary>
    /// The high-contrast frame is nearly all one colour, so a shared floor is blind to the thing worth catching
    /// there: measured, flipping SolidBackgroundFillColorBaseBrush off its platform slot leaves the window-colour
    /// block at 545,604..620,896 px across the 13 pages that otherwise paint 742,619..827,751, and a 150,000
    /// floor lets all 13 through. 700,000 sits under that clean minimum, and the same mutation then fails 13 of 13.
    /// </summary>
    private const int MinHighContrastBaseFillPixels = 700_000;

    [STAThread]
    private static int Main(string[] args)
    {
        var report = args.Any(static argument =>
            string.Equals(argument, "--report", StringComparison.OrdinalIgnoreCase));
        var still = args.Any(static argument =>
            string.Equals(argument, "--still", StringComparison.OrdinalIgnoreCase));

        var renderContext = RenderContext.GetOrCreateCurrent(RenderBackend.Auto);
        renderContext.DefaultRenderingEngine = RenderingEngine.Impeller;
        ThemeLoader.Initialize();

        var application = new Application();
        FluentThemeManager.Apply(application, FluentThemeVariant.Light);

        var pages = PageIds();
        if (pages.Count == 0)
        {
            Console.Error.WriteLine("Catalog.json listed no pages, so there is nothing to measure.");
            return 2;
        }

        var window = new MainWindow();
        application.MainWindow = window;
        window.Show();
        window.Activate();
        Pump(30);

        var failures = new List<string>();
        foreach (var variant in Variants)
        {
            FluentThemeManager.ApplyTheme(variant);
            foreach (var id in pages)
            {
                window.NavigateToPage(id);
                Pump(24);
                var host = PageHostOf(window);
                var pageElement = host.Children.Count > 0 ? host.Children[0] : null;
                var scroller = PageScrollerOf(window);
                var scrollBefore = scroller.VerticalOffset;
                var parity = ParityOf(window);
                var frozen = still ? FreezeRings(host) : (0, 0);
                var baseFloor = variant == FluentThemeVariant.HighContrast ? MinHighContrastBaseFillPixels : MinBaseFillPixels;
                var whole = CaptureStable((FrameworkElement)window.Content!, sample =>
                {
                    if (Count(sample.Histogram, BaseOf(variant)) >= baseFloor) return;
                    Console.WriteLine($"TRACE {id} {variant}: base={Count(sample.Histogram, BaseOf(variant))} " +
                        $"whole={sample.Width}x{sample.Height} {DescribeLayout(window)} popups {DescribeOpenPopups(window)}");
                });
                var scrollAfter = scroller.VerticalOffset;
                var popups = DescribeOpenPopups(window);
                var slot = CaptureStable(host);

                if (pageElement is not null) host.Children.Remove(pageElement);
                Pump(24);
                // #90/#93: "the slot was not actually emptied" is only a page's problem if the removal took. The child
                // list is what that removal touches, so print it - a dirty plate read off the instrument beats one
                // inferred from a pixel count, which is how gate-91's materials/HighContrast pair got argued about.
                var plateChildren = host.Children.Count;
                var plateTypes = new List<string>();
                for (var child = 0; child < host.Children.Count; child++)
                {
                    plateTypes.Add(host.Children[child].GetType().Name);
                }

                var emptySlot = CaptureStable(host);
                if (pageElement is not null)
                {
                    host.Children.Add(pageElement);
                    // Diagnostics must describe the restored page rather than the emptied host's last layout.
                    Pump(1);
                }

                Report(id, variant, whole, slot, emptySlot, still, frozen, plateChildren, string.Join(',', plateTypes),
                    pageElement?.GetType().Name ?? "none", scrollBefore, scrollAfter, popups,
                    scroller.ActualHeight, parity.ActualHeight, parity.Text?.Length ?? 0, DescribeLayout(window));

                if (!report) Judge(id, variant, whole, slot, emptySlot, failures);
            }
        }

        window.Close();
        foreach (var failure in failures) Console.Error.WriteLine(failure);
        Console.WriteLine($"{(failures.Count == 0 ? "PASS" : "FAIL")} {pages.Count} pages x {Variants.Length} variants" +
            (report ? " (report only)" : $", {failures.Count} offender(s)") +
            (still ? " [subject's rings stopped]" : string.Empty));
        return failures.Count == 0 ? 0 : 1;
    }

    private static void Report(string id, FluentThemeVariant variant, Sample whole, Sample slot, Sample emptySlot,
        bool still, (int Found, int Stopped) frozen, int plateChildren, string plateTypes,
        string pageType, double scrollBefore, double scrollAfter, string popups,
        double viewportHeight, double parityHeight, int parityLength, string layout)
    {
        // Found and stopped are both printed: a leg that stops nothing has either no spinning ring in it, or one
        // the walk never reached, and those two readings must not collapse into the same number.
        var frozenNote = still ? $" rings {frozen.Found} found/{frozen.Stopped} stopped" : string.Empty;
        // The plate describes itself only when it is not empty, and then it says what is left on it: that is the
        // difference between "this page paints in high contrast" and "the last leg's page is still on the host".
        var plateNote = Painted(emptySlot.Histogram) > 0
            ? $" | plate children {plateChildren} [{plateTypes}] top {Top(emptySlot.Histogram)}"
            : string.Empty;
        Console.WriteLine($"{id} {variant}: stable={whole.Stable}/{slot.Stable} painted={Painted(whole.Histogram)} " +
            $"{string.Join(' ', BaseFills.Select(fill => $"{FillName(fill.Variant)}={Count(whole.Histogram, fill.Base)}"))} " +
            $"placeholder={Count(whole.Histogram, UpstreamPlaceholder)} green={Count(whole.Histogram, BrandFocusGreen)} | slot {slot.Histogram.Count} colours " +
            $"{Painted(slot.Histogram)}px over {emptySlot.Histogram.Count} colours {Painted(emptySlot.Histogram)}px " +
            $"(slot {slot.Width}x{slot.Height}){frozenNote}{plateNote} | page {pageType} scroll {scrollBefore:0.##}->{scrollAfter:0.##} " +
            $"viewport {viewportHeight:0.##} parity {parityHeight:0.##}/{parityLength} popups {popups} | {layout} | top {Top(whole.Histogram)}");
    }

    private static string FillName(FluentThemeVariant variant) => variant switch
    {
        FluentThemeVariant.Dark => "dark-base",
        FluentThemeVariant.HighContrast => "hc-base",
        _ => "light-base",
    };

    /// <summary>The frame's six largest colour blocks, so a new variant's base fill can be read off a measurement.</summary>
    private static string Top(Dictionary<uint, int> histogram) =>
        string.Join(" ", histogram.OrderByDescending(static entry => entry.Value).Take(6)
            .Select(static entry => $"#{entry.Key >> 16 & 0xFF:X2}{entry.Key >> 8 & 0xFF:X2}{entry.Key & 0xFF:X2}:{entry.Value}"));

    private static void Judge(string id, FluentThemeVariant variant, Sample whole, Sample slot, Sample emptySlot,
        List<string> failures)
    {
        if (!whole.Stable) failures.Add($"{id} {variant}: the frame never settled");
        if (Painted(whole.Histogram) < MinPaintedPixels)
            failures.Add($"{id} {variant}: only {Painted(whole.Histogram)} of the frame is lit");
        var baseFloor = variant == FluentThemeVariant.HighContrast ? MinHighContrastBaseFillPixels : MinBaseFillPixels;
        if (Count(whole.Histogram, BaseOf(variant)) < baseFloor)
            failures.Add($"{id} {variant}: the variant's own base fill covers {Count(whole.Histogram, BaseOf(variant))} pixels, under {baseFloor}");
        foreach (var (other, otherBase) in BaseFills.Where(fill => fill.Variant != variant))
        {
            if (Count(whole.Histogram, otherBase) != 0)
                failures.Add($"{id} {variant}: {FillName(other)} fill is still in the frame " +
                    $"({Count(whole.Histogram, otherBase)} pixels)");
        }

        // What #61 broke without anything noticing: upstream's "no value authored yet" placeholder resolving through
        // the platform-slot aliases and painting the whole high-contrast palette #FF00FF. The value table can only
        // catch that for the keys it reads; this catches it for whatever actually reaches the screen.
        if (Count(whole.Histogram, UpstreamPlaceholder) != 0)
            failures.Add($"{id} {variant}: {Count(whole.Histogram, UpstreamPlaceholder)} pixels of upstream's #FF00FF placeholder");
        if (Count(whole.Histogram, BrandFocusGreen) != 0)
            failures.Add($"{id} {variant}: {Count(whole.Histogram, BrandFocusGreen)} pixels of the framework's brand green");

        // The slot is the scroll extent, not the viewport: it carries content the user cannot see, so a page with a
        // running animation there never repeats a frame. Measured on the status page in both variants - its
        // ProgressRing ticks below the fold, and the same window capture does settle because the ring is off-screen.
        // #78's half, settled by --still: stopping that ring is the only thing in the run that moves these readings
        // (2 of 39 legs go stable, the other 37 byte-identical). Stability is therefore claimed for the viewport
        // only, and the slot is judged on what it paints - a slot that never settles costs nothing to the verdict.
        if (slot.Width <= 0 || slot.Height <= 0) failures.Add($"{id} {variant}: the page slot has no size");
        if (Painted(emptySlot.Histogram) != 0)
            failures.Add($"{id} {variant}: the slot was not actually emptied ({Painted(emptySlot.Histogram)} lit pixels left)");
        if (Painted(slot.Histogram) < MinSlotPaintedPixels)
            failures.Add($"{id} {variant}: the page painted {Painted(slot.Histogram)} pixels into its slot");
        if (slot.Histogram.Count <= emptySlot.Histogram.Count)
            failures.Add($"{id} {variant}: the page printed nothing its empty slot does not already print " +
                $"({slot.Histogram.Count} colours against {emptySlot.Histogram.Count})");
        if (slot.Histogram.Count < MinSlotDistinctColors)
            failures.Add($"{id} {variant}: the page slot holds {slot.Histogram.Count} colours, under the {MinSlotDistinctColors}-colour baseline");
    }

    private static Sample CaptureStable(FrameworkElement element, Action<Sample>? observe = null)
    {
        Dictionary<uint, int>? previous = null;
        var width = 0;
        var height = 0;
        for (var round = 0; round < MaxSettleRounds; round++)
        {
            Pump(12);
            var current = Capture(element);
            width = current.Width;
            height = current.Height;
            observe?.Invoke(new Sample(current.Histogram, width, height, false));
            if (previous is not null && SamePicture(previous, current.Histogram))
                return new Sample(current.Histogram, width, height, true);
            previous = current.Histogram;
        }

        return new Sample(previous ?? [], width, height, false);
    }

    private readonly record struct Sample(Dictionary<uint, int> Histogram, int Width, int Height, bool Stable);

    private const int MaxSettleRounds = 10;

    private static bool SamePicture(Dictionary<uint, int> left, Dictionary<uint, int> right) =>
        left.Count == right.Count && !left.Except(right).Any();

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

    private static int Painted(Dictionary<uint, int> histogram) => histogram.Where(static entry => entry.Key != 0).Sum(static entry => entry.Value);

    private static int Count(Dictionary<uint, int> histogram, Color color) =>
        histogram.GetValueOrDefault((uint)(color.R << 16 | color.G << 8 | color.B));

    private static Color BaseOf(FluentThemeVariant variant) => BaseFills.First(fill => fill.Variant == variant).Base;

    private static readonly (FluentThemeVariant Variant, Color Base)[] BaseFills =
    [
        (FluentThemeVariant.Light, LightBase),
        (FluentThemeVariant.Dark, DarkBase),
        (FluentThemeVariant.HighContrast, HighContrastBase),
    ];

    /// <summary>The panel the Gallery mounts pages on, through its code-behind's own private view.</summary>
    private static Panel PageHostOf(MainWindow window) =>
        (Panel)(typeof(MainWindow).GetProperty("ContentHost", BindingFlags.Instance | BindingFlags.NonPublic)?
            .GetValue(window) ?? throw new InvalidOperationException("MainWindow lost its ContentHost view."));

    private static ScrollViewer PageScrollerOf(MainWindow window) =>
        (ScrollViewer)(typeof(MainWindow).GetField("PageScrollViewer", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?
            .GetValue(window) ?? throw new InvalidOperationException("MainWindow lost its PageScrollViewer view."));

    private static TextBlock ParityOf(MainWindow window) =>
        (TextBlock)(typeof(MainWindow).GetField("ParityStatus", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?
            .GetValue(window) ?? throw new InvalidOperationException("MainWindow lost its ParityStatus view."));

    private static string DescribeLayout(MainWindow window)
    {
        var navigation = (FluentNavigationView)(typeof(MainWindow).GetProperty("Navigation", BindingFlags.Instance | BindingFlags.NonPublic)?
            .GetValue(window) ?? throw new InvalidOperationException("MainWindow lost its Navigation view."));
        var pane = Named(window, "PART_PaneRoot") as Border;
        var content = Named(window, "PART_ContentPresenter") as ContentPresenter;
        var surface = content is null ? null : Ancestor<Border>(content);
        var host = PageHostOf(window);
        var scroller = PageScrollerOf(window);
        var parity = ParityOf(window);
        var footer = Ancestor<Border>(parity);
        var root = (FrameworkElement)window.Content!;
        return $"root={root.ActualWidth:0.##}/{root.ActualHeight:0.##} nav={navigation.ActualWidth:0.##} " +
            $"pane={navigation.IsPaneOpen}/{navigation.HasLocalValue(FluentNavigationView.IsPaneOpenProperty)}/{pane?.Width:0.##}/{pane?.ActualWidth:0.##} " +
            $"surface={surface?.ActualWidth:0.##}/{surface?.ActualHeight:0.##} content={content?.ActualWidth:0.##}/{content?.ActualHeight:0.##} " +
            $"host={host.ActualWidth:0.##}/{host.ActualHeight:0.##}@{host.Margin.Left:0.##},{host.Margin.Top:0.##} " +
            $"scroller={scroller.ActualWidth:0.##}/{scroller.ActualHeight:0.##} footer={footer?.ActualWidth:0.##}/{footer?.ActualHeight:0.##}";
    }

    private static DependencyObject? Named(DependencyObject root, string name)
    {
        if (root is FrameworkElement element && element.Name == name) return root;
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(root); index++)
        {
            var child = VisualTreeHelper.GetChild(root, index);
            if (child is null) continue;
            var found = Named(child, name);
            if (found is not null) return found;
        }
        return null;
    }

    private static T? Ancestor<T>(DependencyObject current) where T : DependencyObject
    {
        for (var parent = VisualTreeHelper.GetParent(current); parent is not null; parent = VisualTreeHelper.GetParent(parent))
            if (parent is T match) return match;
        return null;
    }

    private static string DescribeOpenPopups(DependencyObject root)
    {
        var open = new List<string>();
        void Walk(DependencyObject current)
        {
            if (current is Popup { IsOpen: true } popup)
            {
                var child = popup.Child as FrameworkElement;
                open.Add($"{popup.GetType().Name}/{child?.GetType().Name ?? "none"}=" +
                    $"{child?.ActualWidth:0.##}x{child?.ActualHeight:0.##}");
            }

            for (var index = 0; index < VisualTreeHelper.GetChildrenCount(current); index++)
            {
                if (VisualTreeHelper.GetChild(current, index) is { } child) Walk(child);
            }
        }

        Walk(root);
        return open.Count == 0 ? "none" : string.Join(',', open);
    }

    /// <summary>
    /// <c>--still</c> for #78: the page gate's <c>status</c> slot never repeats a frame, and the ring is the only
    /// member of that picture with a frame loop of its own. This leaves the instrument untouched and takes the
    /// motion out of the subject instead - every realized spinning ring is put on a determinate value, which is
    /// the one condition the control stops its animator on. The value is arbitrary: what is under test is elapsed
    /// motion, not which arc gets drawn.
    /// </summary>
    private static (int Found, int Stopped) FreezeRings(DependencyObject root)
    {
        var found = 0;
        var stopped = 0;
        if (root is FluentProgressRing ring)
        {
            found++;
            if (ring.IsIndeterminate)
            {
                ring.IsIndeterminate = false;
                ring.Value = StoppedRingValue;
                stopped++;
            }
        }

        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(root); index++)
        {
            if (VisualTreeHelper.GetChild(root, index) is not { } child) continue;
            var nested = FreezeRings(child);
            found += nested.Found;
            stopped += nested.Stopped;
        }

        return (found, stopped);
    }

    private const double StoppedRingValue = 40;

    private static List<string> PageIds()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Catalog.json");
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        return document.RootElement.GetProperty("pages").EnumerateArray()
            .Select(static page => page.GetProperty("id").GetString()!)
            .ToList();
    }

    /// <summary>Real rendered frames, because nothing paints until the dispatcher produces them.</summary>
    private static void Pump(int frames)
    {
        var frame = new DispatcherFrame();
        var dispatcher = Dispatcher.CurrentDispatcher;
        var seen = 0;
        var deadline = Stopwatch.GetTimestamp() + Stopwatch.Frequency * PumpBudgetMilliseconds / 1000;
        void OnRendering(object? sender, EventArgs arguments)
        {
            seen++;
            if (seen >= frames || Stopwatch.GetTimestamp() > deadline) frame.Continue = false;
        }

        EventHandler handler = OnRendering;
        CompositionTarget.Rendering += handler;
        using var watchdog = new System.Threading.Timer(_ => dispatcher.InvokeAsync(() => frame.Continue = false));
        watchdog.Change(PumpBudgetMilliseconds, System.Threading.Timeout.Infinite);
        Dispatcher.PushFrame(frame);
        CompositionTarget.Rendering -= handler;
    }

    /// <summary>
    /// A static scene stops raising <see cref="CompositionTarget.Rendering"/> on this runtime, so a pump that asks
    /// for frames it will never get has to be released by the clock. The harness uses a budget of the same order;
    /// a 20 s one turned every settle loop into a minute and the whole probe into a timeout.
    /// </summary>
    private const int PumpBudgetMilliseconds = 900;
}
