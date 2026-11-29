# PagerControl foundation audit

## Scope and authority

This change adds an Astra-owned `FluentPagerControl`; it does not retemplate or wrap a runtime PagerControl.
Runtime authority is NuGet `Jalium.UI` **26.11.0**. The sibling `Jalium.UI` source tree was not modified.

WinUI evidence is pinned to `19e3bdc3ccf3361393d623d3a5d2667cb8f33229`:

| File | Pinned blob | Evidence used |
| --- | --- | --- |
| `controls/dev/PagerControl/PagerControl.idl` | `d9f2b1d1384c43bafd0c1f7e7628f9507e0ee23e` | Public properties, enums, event args and template settings |
| `controls/dev/PagerControl/PagerControl.cpp` | `80adea00055e7fad37e7e0f08770a80d831fdd11` | Clamping, display threshold, panel patterns, navigation and initial event |
| `controls/dev/PagerControl/PagerControl.xaml` | `4606b2611013238bf0f5f557a79681feba7eac3a` | Three-column layout and named parts |
| `controls/dev/PagerControl/PagerControl_themeresources.xaml` | `33a364a33dd5ab24d2c2c3f5b7c1f660d40951cc` | 40x40 navigation buttons and 32x20 minimum numeric buttons |
| `controls/dev/PagerControl/PagerControlAutomationPeer.cpp` | `58f344b290396459f230f5c72b330e7a9caf8dda` | Menu control type, required single selection and empty selection result |
| `controls/dev/PagerControl/APITests/PagerControlTests.cs` | — | Event indices, page vectors and infinite collection growth |
| `controls/dev/PagerControl/InteractionTests/PagerControlTests.cs` | — | Input mapping, panel patterns, navigation and visibility modes |

The reference checkout HEAD differed from the requested commit, so these files were read with
`git show 19e3...:<path>`. A read-only diff showed no PagerControl-directory difference between that commit and
the checkout HEAD.

## Measured runtime surface

`spike/NextControlProbe/out-contracts.txt` records assembly informational version `26.11.0` and reports native
`PagerControl`, `ItemsRepeater` and `StackLayout` absent; native `ComboBox`, `NumberBox`, `StackPanel`, `Grid`,
`TextBlock`, `Rectangle`, `Path`, `Button` and `ContentPresenter` are present. Therefore:

- the control itself is Astra-owned;
- ComboBox and NumberBox remain native Jalium controls;
- numeric pages are generated native `Button` elements in a `StackPanel`;
- no virtualization is implemented or claimed;
- no private framework reflection is used;
- all pointer, touch and activation behavior comes from the native child controls.

`Jalium.UI.Managed.xml` from `jalium.ui.managed/26.11.0` confirms `KeyboardNavigation.MoveFocus`, read-only
dependency-property registration and `Control.OnTemplateContentClearing`. It does not expose
`FocusManager.TryMoveFocus`, so the upstream keyboard call is adapted rather than invoked.

## Public API decisions

Names follow upstream, with the Astra prefix applied to owned types:

- `FluentPagerControlDisplayMode`: `Auto`, `ComboBox`, `NumberBox`, `ButtonPanel`.
- `FluentPagerControlButtonVisibility`: `Visible`, `HiddenOnEdge`, `Hidden`.
- `FluentPagerControlSelectedIndexChangedEventArgs`: `PreviousPageIndex`, `NewPageIndex`.
- `FluentPagerControlTemplateSettings`: stable `ObservableCollection<object>` `Pages` and `NumberPanelItems`.
- `FluentPagerControl`: page count, display mode, selection, four visibility properties, four navigation commands,
  four navigation styles, first/last panel option, prefix/suffix text, `SelectedIndexChanged` and read-only
  `TemplateSettings`.

The selected property is **`SelectedPageIndex`**, matching WinUI. No `SelectedIndex` alias was added. All selection
indices are zero-based; ComboBox values, NumberBox values, numeric button content and UI Automation page names are
one-based.

Upstream's `PagerInputCommand` is omitted. The pinned C++ declares it but never executes it from numeric buttons,
ComboBox or NumberBox. The four navigation commands are implemented and execute with `null` after selection changes,
matching `PagerControl.cpp:771-807`.

`NumberOfPages` defaults to `0`; `SelectedPageIndex` defaults to `0`; display mode defaults to `Auto`; navigation
visibility defaults to `Visible`; `ButtonPanelAlwaysShowFirstLastPageIndex` defaults to `true`.

## Behavior mapping

### Display and inputs

- Auto uses ComboBox for fewer than ten finite pages and NumberBox for ten or more.
- Any negative page count is infinite and uses NumberBox in Auto.
- Explicit modes override the threshold.
- Finite ComboBox `Pages` contains exactly `1..NumberOfPages`.
- Infinite ComboBox contains at least 100 entries and does not shrink a previously larger collection.
- ComboBox `SelectedIndex` maps directly to `SelectedPageIndex`.
- NumberBox displays `SelectedPageIndex + 1`; its minimum is `1`.
- Infinite mode collapses suffix text, total text and the last-page button.

### Selection and events

- Finite selection clamps to `[0, NumberOfPages - 1]`; negative selection clamps to `0`.
- Reducing the page count clamps an out-of-range selection before the remaining visual state is refreshed.
- Initial template application raises `SelectedIndexChanged(-1, current)` as upstream does.
- Invalid writes are normalized to one event carrying the actual previous and clamped new indices. This keeps the
  existing Astra PipsPager convention and avoids duplicate nested-clamp notifications.
- `NumberOfPages == 0` is normalized to selection `0`, all navigation disabled, ComboBox selected index `-1`, and
  NumberBox disabled. Upstream's zero-count special case can temporarily produce `-1`; the Astra foundation keeps a
  stable non-negative selection invariant instead.
- Infinite NumberBox uses `int.MaxValue - 1` as its display maximum and selection is capped at `int.MaxValue - 2`, so
  converting a one-based display value back to `int` and laying out the three-page infinite window cannot overflow.

### Numeric panel

The implementation reproduces the pinned interaction-test sequences:

- fewer than eight finite pages: every page;
- near the start: `1 2 3 4 5 … n`;
- near the end: `1 … n-4 n-3 n-2 n-1 n`;
- in the middle: `1 … x-1 x x+1 x+2 … n`, where `x` is the one-based selected page;
- infinite near the start: `1 2 3 4 5`;
- infinite later: `1 … x-1 x x+1`, where `x` is the one-based selected page.

With `ButtonPanelAlwaysShowFirstLastPageIndex=false`, the first/last entries and their adjacent ellipses are
omitted. The panel is recalculated when selection changes, rather than relying on the pinned source's page-count
cache; this matches the upstream interaction tests' changing patterns.

Every numeric button is native, named `Page {n}` for UI Automation, and carries `PositionInSet=n` and finite
`SizeOfSet=NumberOfPages` (`0` in infinite mode, as upstream). Ellipses are non-focusable `TextBlock` elements rather
than `SymbolIcon`.

The shared selected-page indicator is a 2-DIP `Rectangle` filled with `AccentFillColorDefaultBrush`. After layout it
uses the selected native button's `TransformToVisual` position and actual width. There is no reposition animation and
no claim of exact WinUI geometry.

### Navigation and keyboard

First/previous/next/last buttons use native Click handling. Ends are disabled for zero pages, at the first page and
at the finite last page; next remains available in infinite mode until the safe integer cap. `HiddenOnEdge` keeps the
layout slot at zero opacity and disables the button; `Hidden` collapses it.

Left/right key-down bubbles call `KeyboardNavigation.MoveFocus`. NumberBox and ComboBox keep their native arrow-key
behavior so text editing and native selection are not stolen. Enter/Space activation remains the native Button path.
Physical keyboard, gamepad and touch traversal were not exercised by this change.

## Template and resource adaptations

`Styles/PagerControl.jalxaml` retains upstream part names:

`RootGrid`, `FirstPageButton`, `PreviousPageButton`, `BoxPanels`, `NumberBoxDisplay`, `ComboBoxDisplay`,
`SuffixTextLabel`, `TotalNumberOfPagesLabel`, `NumberPanelItemsRepeater`, `NumberPanelCurrentPageIndicator`,
`NextPageButton`, `LastPageButton`.

`NumberPanelItemsRepeater` is deliberately a `StackPanel`, not an `ItemsRepeater`. VisualStateManager groups are
replaced by code-driven visibility/enabled/opacity updates and ordinary template triggers. No VSM, unconditional
retemplating, private reflection or per-window resource repair is present.

Pager-specific `x:Double` and `x:String` resource rows are not introduced because the runtime resource reader cannot
publish them safely. Dimensions are literals in styles/code. Existing general Fluent brushes are used directly:
`SubtleFillColorSecondaryBrush`, `SubtleFillColorTertiaryBrush`, `SubtleFillColorDisabledBrush`,
`TextFillColorPrimaryBrush`, `TextFillColorSecondaryBrush`, `TextFillColorDisabledBrush`,
`AccentFillColorDefaultBrush` and `ControlCornerRadius`.

Navigation glyphs are `Path` chevrons, following the existing Astra PipsPager/NumberBox adaptation to the measured
FontIcon ink gap. They are not claimed to be pixel-identical to upstream Segoe Fluent Icons.

Prefix/suffix initial values and UI Automation names use the invariant English upstream strings (`Page`, `of`,
`First page`, `Previous page`, `Next page`, `Last page`). Prefix/suffix remain host-settable. The Gallery readout is
registered as `Page {0} of {1}; {2}.` and initialized by `ReportPagerControl`, so its localized text is not duplicated
as an untranslated markup literal.

Retemplating detaches cached child handlers, clears generated children, and reattaches to the new parts. The named
`DefaultPagerControlStyle` fallback preserves an explicitly assigned style, including explicit `null`.

## Validation evidence

- **Code review:** performed statically against the pinned WinUI files and 26.11.0 API documentation.
- **Compile:** `dotnet build FluentJalium.slnx -m:1 --no-restore` succeeded with 0 warnings and 0 errors.
- **Runtime/behavior:** `AstraPagerControlTests` passed 19/19. The theme-manifest, Gallery-catalog and localization
  coverage gates also passed in the focused integration run.
- **Visual:** not run. No capture, pixel comparison or exact-parity claim is made.
- **Hardware input:** not run. No physical mouse, touch, keyboard or gamepad evidence is claimed.
- **Gallery smoke:** the `navigation` page mounted and closed cleanly in 33.1 s; no Gallery process remained. This is
  window-construction/closure evidence, not pixel or input evidence.

## Integration notes

`Styles/PagerControl.jalxaml` is embedded and listed in `Themes/Manifest.txt`; `Catalog.json` carries the owned-type
entry, and the Gallery navigation page hosts the four display modes and localized readout. The localization source
scanner now ignores markup extension expressions such as `{Binding}` while continuing to gate actual prose literals.

The serial build resolved the JALXAML property/template parsing, read-only `TemplateSettings` initialization and
native `NumberBox.ValueChanged` handler conversion. Runtime tests cover synthetic keyboard paths and the selected
indicator after the coalesced post-layout update; these are behavior evidence, not hardware or pixel evidence.
