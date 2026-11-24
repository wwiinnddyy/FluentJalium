using System.IO;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using FluentJalium.Themes;

namespace FluentJalium.Tests.Resources;

/// <summary>
/// Guards the one failure mode Jalium does not report: referencing a resource key that was never
/// declared fails silently and leaves the property at its default value, so both a green build and
/// a rendered window still look correct. This gate reads the shipped dictionaries as XML and
/// resolves every reference against the union of every declared key.
/// It catches typos, deletions and renames. It deliberately does not model lookup order or
/// template-scoped resources; those stay the job of the per-control pixel tests.
/// </summary>
public class AstraResourceKeyTests
{
    private static readonly XNamespace XamlNamespace = "http://schemas.microsoft.com/winfx/2006/xaml";

    private static readonly Regex MarkupReference = new(
        @"^\{\s*(StaticResource|ThemeResource|DynamicResource)\s+(?:Key=)?([A-Za-z0-9_.]+)\s*\}$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    /// <summary>
    /// The eight Win32 colour slots, named as the runtime names them. They are the only references this gate lets
    /// through undeclared, and the reason is the other half of the same rule: Jalium resolves
    /// <c>SystemColors.&lt;Slot&gt;</c> by reading a resource named <c>&lt;Slot&gt;Brush</c> first
    /// (<c>spike/SystemColorProbe</c> measured it by writing into our own row and watching the framework answer move),
    /// so a slot colour we declare is a platform colour we have taken over. The palette's eight alias rows must point
    /// at these names and nothing of ours may answer them - which is what
    /// <see cref="No_platform_system_colour_slot_is_ours_to_declare"/> pins.
    /// </summary>
    private static readonly HashSet<string> FrameworkColourSlots = new(StringComparer.Ordinal)
    {
        "SystemColorWindowColor", "SystemColorWindowTextColor", "SystemColorHighlightColor", "SystemColorHighlightTextColor",
        "SystemColorButtonFaceColor", "SystemColorButtonTextColor", "SystemColorGrayTextColor", "SystemColorHotlightColor",
    };

    [Fact]
    public void Every_referenced_key_is_declared()
    {
        var dictionaries = AstraDictionaries();
        var declared = new HashSet<string>(StringComparer.Ordinal);
        foreach (var dictionary in dictionaries.Values)
        {
            foreach (var key in DeclaredKeys(dictionary)) declared.Add(key);
        }

        Assert.False(declared.Count == 0);

        var offenders = new List<string>();
        foreach (var (name, dictionary) in dictionaries)
        {
            foreach (var reference in ReferencedKeys(dictionary))
            {
                if (!declared.Contains(reference) && !FrameworkColourSlots.Contains(reference)) offenders.Add($"{name}: {reference}");
            }
        }

        offenders.Sort(StringComparer.Ordinal);
        Assert.False(offenders.Count > 0, "Undeclared resource references:" + Environment.NewLine + string.Join(Environment.NewLine, offenders));
    }

    /// <summary>
    /// The reverse leg: a slot name that appears as one of OUR declared keys means a palette or style row now answers
    /// a platform colour, which is how the High Contrast palette ended up entirely #FF00FF. The eight alias rows this
    /// library does ship declare the <c>&lt;Slot&gt;Brush</c> names, not the slots, so this has nothing to complain
    /// about while the channel stays the runtime's.
    /// </summary>
    [Fact]
    public void No_platform_system_colour_slot_is_ours_to_declare()
    {
        var ours = new List<string>();
        foreach (var (name, dictionary) in AstraDictionaries())
        {
            foreach (var key in DeclaredKeys(dictionary))
            {
                if (FrameworkColourSlots.Contains(key)) ours.Add($"{name}: {key}");
            }
        }

        Assert.False(ours.Count > 0,
            $"Astra declares platform colour slots, so it owns what SystemColors.<Slot> answers for the whole process: {string.Join(", ", ours)}");
    }

    [Fact]
    public void Palette_declares_the_same_keys_in_both_theme_branches()
    {
        var branches = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        foreach (var dictionary in AstraDictionaries().Values)
        {
            foreach (var (name, branch) in ThemeBranches(dictionary))
            {
                if (!branches.TryGetValue(name, out var set))
                {
                    set = [];
                    branches[name] = set;
                }

                foreach (var key in DeclaredKeys(branch)) set.Add(key);
            }
        }

        if (branches.Count < 2)
        {
            // Flat-palette form: the two files must still agree key for key.
            var light = DeclaredKeys(Load("ThemeResources/Light.jalxaml") ?? throw new InvalidOperationException("No palette to check.")).ToHashSet(StringComparer.Ordinal);
            var dark = DeclaredKeys(Load("ThemeResources/Dark.jalxaml") ?? throw new InvalidOperationException("No palette to check.")).ToHashSet(StringComparer.Ordinal);
            Assert.False(light.Count == 0);
            Assert.Empty(dark.Except(light).Order(StringComparer.Ordinal));
            Assert.Empty(light.Except(dark).Order(StringComparer.Ordinal));
            return;
        }

        var reference = branches.OrderBy(static entry => entry.Key, StringComparer.Ordinal).First();
        foreach (var (name, keys) in branches)
        {
            Assert.False(keys.Except(reference.Value).Any(), $"branch {name} declares keys absent from {reference.Key}");
            Assert.False(reference.Value.Except(keys).Any(), $"branch {name} is missing keys present in {reference.Key}");
        }
    }

    /// <summary>A <c>{ThemeResource}</c> reference must resolve in every theme branch, or it silently keeps the previous theme's value.</summary>
    [Fact]
    public void Theme_resource_references_resolve_in_every_branch()
    {
        var dictionaries = AstraDictionaries();
        var branches = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        void AddBranch(string name, IEnumerable<string> keys)
        {
            if (!branches.TryGetValue(name, out var set))
            {
                set = [];
                branches[name] = set;
            }

            foreach (var key in keys) set.Add(key);
        }

        foreach (var dictionary in dictionaries.Values)
        {
            foreach (var (name, branch) in ThemeBranches(dictionary)) AddBranch(name, DeclaredKeys(branch));
        }

        if (branches.Count == 0) return;

        var shared = branches.Values.First().ToHashSet(StringComparer.Ordinal);
        foreach (var keys in branches.Values) shared.IntersectWith(keys);
        var offenders = new List<string>();
        foreach (var (name, dictionary) in dictionaries)
        {
            foreach (var (element, key) in ThemedReferences(dictionary))
            {
                if (!shared.Contains(key)) offenders.Add($"{name}: <{element.Name.LocalName}> uses {{ThemeResource {key}}}, missing from at least one theme branch");
            }
        }

        offenders.Sort(StringComparer.Ordinal);
        Assert.False(offenders.Count > 0, "Theme references that cannot resolve in every branch:" + Environment.NewLine + string.Join(Environment.NewLine, offenders));
    }

    /// <summary>
    /// A key that the palette declares with a different value per theme is a theme token, and a
    /// theme token has to be consumed as one. <c>{StaticResource}</c> freezes the lookup: today the
    /// frozen value is the same brush instance the palette retints in place, so it still looks right,
    /// but it no longer follows a per-branch token, and no upstream WinUI markup does it this way.
    /// This is the invariant behind the <c>{ThemeResource}</c> conversion in the control dictionaries.
    /// </summary>
    [Fact]
    public void Theme_tokens_are_never_frozen_with_static_resource()
    {
        var palette = new HashSet<string>(StringComparer.Ordinal);
        foreach (var name in new[] { "ThemeResources/Light.jalxaml", "ThemeResources/Dark.jalxaml" })
        {
            using var stream = typeof(FluentThemeManager).Assembly.GetManifestResourceStream(name)
                ?? throw new InvalidOperationException($"Missing Astra resource: {name}");
            foreach (var key in DeclaredKeys(XDocument.Load(stream))) palette.Add(key);
        }

        Assert.NotEmpty(palette);

        var offenders = new List<string>();
        foreach (var (name, dictionary) in AstraDictionaries())
        {
            if (name.StartsWith("ThemeResources/", StringComparison.Ordinal)) continue;
            foreach (var (attribute, key) in FrozenReferences(dictionary))
            {
                if (palette.Contains(key)) offenders.Add($"{name}: {attribute.Name.LocalName}=\"{{StaticResource {key}}}\"");
            }
        }

        offenders.Sort(StringComparer.Ordinal);
        Assert.False(offenders.Count > 0, "Theme tokens frozen at parse time:" + Environment.NewLine + string.Join(Environment.NewLine, offenders));
    }

    /// <summary>
    /// A transcribed alias row is only worth its upstream name if a template reads it. An idle row still
    /// resolves, still appears in a key listing and still passes every other gate here, while the control
    /// keeps painting whatever token its template hardcodes - so an app that overrides the upstream name
    /// sees nothing. Dictionaries named below are held to full consumption; the rest are still
    /// transitional until their control batch lands. <c>Metrics.jalxaml</c> joined the list in the
    /// AutoSuggestBox batch, and the rule is the same for a shared row as for a control row: it caught
    /// two invented names (<c>RadioButtonContentMargin</c>, <c>MenuFlyoutItemCornerRadius</c>) and one
    /// upstream row nothing read yet (<c>NavigationViewItemButtonMargin</c>). The four button-family
    /// dictionaries joined with the ToggleButton batch, which is the one that turned out clean; the other
    /// three each lost a row the same way (three hover <c>Foreground</c> rows that upstream writes and our
    /// cells skipped, one border-thickness row upstream declares but leaves borrowed -
    /// docs/astra/audits/togglebutton.md). <c>TitleBar.jalxaml</c> and <c>FlyoutPresenter.jalxaml</c>
    /// deliberately stay out: their readers are the framework's own window-chrome and popup styles, not a
    /// template of ours, so an app-level alias can move pixels there with no consumption site in this
    /// assembly to check (docs/astra/audits/window-shell.md, flyout-presenter.md).
    /// <para>
    /// The SplitButton batch joined with the whole row list in hand rather than after the fact: upstream
    /// publishes thirty rows for a split button and seventeen of them are transcribed here, because the other
    /// fourteen have no state on this runtime that could ever ask for them (the thirteen <c>*Checked*</c>
    /// rows belong to a ToggleSplitButton that 26.10.9 does not ship, and
    /// <c>SplitButtonInAppBarUnfocusedPointerOver</c> belongs to the CommandBar variant).
    /// <c>AstraSplitButtonTests.A_row_with_no_consumer_is_not_published</c> pins that split so the deferral
    /// cannot quietly become a gap.
    /// </para>
    /// <para>
    /// The first stage-4 pair joined the same way, with the row list in hand. Upstream publishes twenty alias
    /// rows for an expander; fifteen are transcribed because the Expander exposes no press flag for a cell to
    /// watch - and <c>AstraGateTests.Style_setters_name_properties_the_controls_actually_have</c> is what proved
    /// that, refusing <c>Expander.IsPressed</c> outright - while four of those five pressed rows alias the same
    /// instances as their resting row anyway. Upstream publishes seventeen rows per theme branch for an info bar;
    /// sixteen plus eight layout rows are transcribed, and the hyperlink pair stays out with it until a
    /// template-internal implicit style is shown to resolve at all (audits/expander.md, audits/infobar.md).
    /// </para>
    /// <para>
    /// The menu family is the largest deferral so far and it is measured, not counted: upstream's 81 themed rows
    /// become twenty-six, because eleven pressed rows and two submenu-opened rows have no dependency property
    /// behind them on a flyout item, twenty-four are reveal material this runtime has no equivalent of, and the
    /// placeholder, narrow-padding and text-trimming rows belong to visual-state groups the runtime never writes
    /// (AstraMenuTests.A_row_with_no_consumer_is_not_published keeps that split honest, and spike/MenuProbe pass 5
    /// is where the state surface was read). MenuBar's four pressed and selected rows wait for a MenuBarItem
    /// that has a state to carry them (audits/menu-flyout.md).
    /// </para>
    /// <para>
    /// The command-bar batch is the first to arrive with the framework's own rows underneath it: 26.10.9 ships
    /// implicit styles for AppBarButton, AppBarToggleButton and AppBarSeparator and paints its CommandBar from
    /// nine rows of its own, so a row we publish under one of those names is read twice - once by our template
    /// and once by the host's - and passes the gate on the setter alone. Six of its names are the host's own
    /// spelling rather than upstream's; five stay unpublished because we have no consumer for them, and one of
    /// those, <c>CommandBarOverflowBackground</c>, was published in the first draft and then withdrawn: setting
    /// the bar's <c>IsOpen</c> never shows its popup in-process, so no surface of that row is ever displayed and
    /// no override could reach pixels. <c>AstraAppBarTests.The_open_bar_shows_its_overflow_outside_the_surface_this_capture_can_reach</c>
    /// pins that reading - and the reason its first version had to be rewritten: a whole-host-window sentinel
    /// count is not decidable on its own, since another class's open acrylic popup paints that same window
    /// (audits/app-bar.md).
    /// </para>
    /// <para>
    /// The TabView batch joined with two rows added rather than one. Its own dictionary publishes sixty-four rows -
    /// fifty-three from upstream's themed branch and eleven from the thirty-one metric rows outside it - and
    /// <c>AstraTabViewTests.A_withheld_upstream_row_is_not_published</c> holds the other side, so a deferred name
    /// cannot leak back in. The same pass over the list found <c>ContentDialog.jalxaml</c> had never been put
    /// through this gate when that batch shipped; it reads clean now, and the row counts rather than the omission.
    /// </para>
    /// </summary>
    [Theory]
    [InlineData("ThemeResources/Button.jalxaml")]
    [InlineData("ThemeResources/CheckBox.jalxaml")]
    [InlineData("ThemeResources/ComboBox.jalxaml")]
    [InlineData("ThemeResources/ListBox.jalxaml")]
    [InlineData("ThemeResources/ListView.jalxaml")]
    [InlineData("ThemeResources/TreeView.jalxaml")]
    [InlineData("ThemeResources/AutoSuggestBox.jalxaml")]
    [InlineData("ThemeResources/DatePicker.jalxaml")]
    [InlineData("ThemeResources/TimePicker.jalxaml")]
    [InlineData("ThemeResources/Calendar.jalxaml")]
    [InlineData("ThemeResources/HyperlinkButton.jalxaml")]
    [InlineData("ThemeResources/RadioButton.jalxaml")]
    [InlineData("ThemeResources/RepeatButton.jalxaml")]
    [InlineData("ThemeResources/TextBox.jalxaml")]
    [InlineData("ThemeResources/ToggleButton.jalxaml")]
    [InlineData("ThemeResources/NumberBox.jalxaml")]
    [InlineData("ThemeResources/Metrics.jalxaml")]
    [InlineData("ThemeResources/Slider.jalxaml")]
    [InlineData("ThemeResources/SplitButton.jalxaml")]
    [InlineData("ThemeResources/DropDownButton.jalxaml")]
    [InlineData("ThemeResources/Expander.jalxaml")]
    [InlineData("ThemeResources/GroupBox.jalxaml")]
    [InlineData("ThemeResources/GridSplitter.jalxaml")]
    [InlineData("ThemeResources/InfoBar.jalxaml")]
    [InlineData("ThemeResources/MenuFlyout.jalxaml")]
    [InlineData("ThemeResources/MenuBar.jalxaml")]
    [InlineData("ThemeResources/AppBar.jalxaml")]
    [InlineData("ThemeResources/TeachingTip.jalxaml")]
    [InlineData("ThemeResources/ContentDialog.jalxaml")]
    [InlineData("ThemeResources/TabView.jalxaml")]
    [InlineData("ThemeResources/DataGrid.jalxaml")]
    [InlineData("ThemeResources/NavigationView.jalxaml")]
    [InlineData("ThemeResources/RadioButtons.jalxaml")]
    [InlineData("ThemeResources/PipsPager.jalxaml")]
    [InlineData("ThemeResources/BreadcrumbBar.jalxaml")]
    [InlineData("ThemeResources/SelectorBar.jalxaml")]
    [InlineData("ThemeResources/ProgressBar.jalxaml")]
    [InlineData("ThemeResources/ProgressRing.jalxaml")]
    public void Transcribed_control_rows_are_read_by_a_template(string file)
    {
        var dictionaries = AstraDictionaries();
        var declared = DeclaredKeys(dictionaries.TryGetValue(file, out var source)
            ? source
            : throw new InvalidOperationException($"{file} is not embedded; the gate would pass vacuously.")).ToHashSet(StringComparer.Ordinal);
        Assert.NotEmpty(declared);

        var consumed = new HashSet<string>(StringComparer.Ordinal);
        foreach (var (name, dictionary) in dictionaries)
        {
            if (name == file) continue;
            foreach (var key in ReferencedKeys(dictionary)) consumed.Add(key);
        }

        var idle = declared.Except(consumed).Order(StringComparer.Ordinal).ToList();
        Assert.False(idle.Count > 0, $"{file} declares {idle.Count} row(s) no template reads:{Environment.NewLine}" +
            string.Join(Environment.NewLine, idle));
    }

    private static Dictionary<string, XDocument> AstraDictionaries()
    {
        var assembly = typeof(FluentThemeManager).Assembly;
        var documents = new Dictionary<string, XDocument>(StringComparer.Ordinal);
        // Logical names mirror the source folders now, so "is it a namespaced dictionary" is the
        // whole test; no prefix has to be kept in step with the csproj.
        foreach (var resourceName in assembly.GetManifestResourceNames()
                     .Where(static name => name.Contains('/', StringComparison.Ordinal) && name.EndsWith(".jalxaml", StringComparison.Ordinal))
                     .Order(StringComparer.Ordinal))
        {
            using var stream = assembly.GetManifestResourceStream(resourceName)!;
            documents[resourceName.Replace('\\', '/')] = XDocument.Load(stream);
        }

        Assert.False(documents.Count == 0, "No Astra dictionaries are embedded; this gate would pass vacuously.");
        return documents;
    }

    private static XDocument? Load(string resourceName)
    {
        using var stream = typeof(FluentThemeManager).Assembly.GetManifestResourceStream(resourceName);
        return stream is null ? null : XDocument.Load(stream);
    }

    private static IEnumerable<string> DeclaredKeys(XContainer root) =>
        root.Descendants().Select(element => element.Attribute(XamlNamespace + "Key")?.Value)
            .Where(static value => !string.IsNullOrEmpty(value)).Select(static value => value!);

    private static IEnumerable<string> ReferencedKeys(XContainer root)
    {
        foreach (var element in root.Descendants())
        {
            foreach (var attribute in element.Attributes())
            {
                if (attribute.Name == XamlNamespace + "Key") continue;
                var match = MarkupReference.Match(attribute.Value);
                if (match.Success) yield return match.Groups[2].Value;
            }

            if (element.Name.LocalName is "StaticResource" or "ThemeResource" or "DynamicResource"
                && element.Attribute("ResourceKey")?.Value is { Length: > 0 } resourceKey)
            {
                yield return resourceKey;
            }
        }
    }

    private static IEnumerable<(XAttribute Attribute, string Key)> FrozenReferences(XContainer root)
    {
        foreach (var element in root.Descendants())
        {
            foreach (var attribute in element.Attributes())
            {
                var match = MarkupReference.Match(attribute.Value);
                if (match.Success && match.Groups[1].Value == "StaticResource") yield return (attribute, match.Groups[2].Value);
            }
        }
    }

    private static IEnumerable<(XElement Element, string Key)> ThemedReferences(XContainer root)
    {
        foreach (var element in root.Descendants())
        {
            foreach (var attribute in element.Attributes())
            {
                var match = MarkupReference.Match(attribute.Value);
                if (match.Success && match.Groups[1].Value == "ThemeResource") yield return (element, match.Groups[2].Value);
            }
        }
    }

    private static IEnumerable<(string Name, XContainer Branch)> ThemeBranches(XContainer root)
    {
        foreach (var container in root.Descendants().Where(static element => element.Name.LocalName == "ThemeDictionaries"))
        {
            foreach (var branch in container.Elements())
            {
                if (branch.Attribute(XamlNamespace + "Key")?.Value is { Length: > 0 } name) yield return (name, branch);
            }
        }
    }
}
