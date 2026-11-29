# SplitView foundation audit (2026-11-25)

## Authority and implementation decision

- WinUI reference: `microsoft-ui-xaml` @ `19e3bdc3ccf3361393d623d3a5d2667cb8f33229`.
  - `controls/dev/SplitView/SplitView_themeresources.xaml`: 320/48 defaults, left/right one-pixel pane borders, 200 ms open and 100 ms close durations, two-column template, pane/content roots and light-dismiss layer.
  - `controls/dev/SplitView/TestUI/SplitViewPage.xaml` and `.xaml.cs`: the four public display modes and `PaneClosed` sample behavior.
  - `dxaml/xcp/core/core/elements/SplitView.cpp`: direct pane measurement for `OpenPaneLength=NaN`, overlay-only light dismissal, Escape handling, focus entry/restore and tab-stop processing.
  - `dxaml/xcp/dxaml/lib/SplitView_Partial.cpp`: display-state mapping, immediate `PaneOpening`, transition-completion `PaneOpened`/`PaneClosed`, resize dismissal and the outer popup dismissal regions.
  - `dxaml/xcp/dxaml/lib/winrtgeneratedclasses/SplitView.g.h`: public properties/events. It has `OpenPaneLength` and `CompactPaneLength`, but no `PaneLength` property.
  - `dxaml/test/native/external/controls/splitview/SplitViewAutomationIntegrationTests.cpp`: invocable light-dismiss automation behavior.
- Runtime authority: NuGet Jalium.UI **26.11.0**. The package exports no `SplitView`; an Astra-owned `ContentControl` is therefore justified.
- Method reference: existing Astra `FluentTwoPaneView`, `FluentNavigationView` and `FluentTabView` patterns: guarded default-style fallback, named template parts, handler detachment on retemplating and code-driven grid geometry.

## Public API decisions

`FluentSplitView` and its enums live in `FluentJalium.Controls.Navigation`.

| Member | Decision |
| --- | --- |
| `Content` | Inherited from `ContentControl`; it remains `object`, not WinUI's `UIElement`-typed property. |
| `Pane` | `UIElement` dependency property with logical-child ownership, foreign/self-parent rejection and reentrant publication reconciliation. |
| `IsPaneOpen` | Defaults to `false`. |
| `OpenPaneLength` | Defaults to 320; accepts zero, finite nonnegative values and `NaN`. `NaN` uses the pane's measured desired width. |
| `CompactPaneLength` | Defaults to 48; accepts finite nonnegative values. |
| `PaneLength` | CLR alias to `OpenPaneLength`, added because it was requested. It is not a second dependency property and is not a WinUI API. |
| `PanePlacement` | `Left`/`Right`, default `Left`. |
| `DisplayMode` | `Overlay=0`, `Inline=1`, `CompactOverlay=2`, `CompactInline=3`; default `CompactInline`, matching upstream numeric values. |
| `PaneBackground` | Upstream-real brush property; the default style supplies the Astra base-surface token. |
| `PaneOpening` / `PaneClosed` | Ordinary CLR `EventHandler` events, raised synchronously on the actual boolean transition. |

Negative and infinite lengths, and unknown enum values, are rejected by dependency-property validation. Internal close paths use `SetCurrentValue`, so they do not replace a caller's binding.

## Layout contract

The root has two columns. `FluentSplitView` writes their widths, the content column/span, pane width/alignment and affordance visibility; the JALXAML contains no state manager or dynamic width triggers.

| Display mode | Closed reservation | Open reservation | Open pane |
| --- | --- | --- | --- |
| `Inline` | 0 | `OpenPaneLength` | Inline |
| `CompactInline` | `CompactPaneLength` | `OpenPaneLength` | Inline |
| `Overlay` | 0 | 0 | Overlays content |
| `CompactOverlay` | `CompactPaneLength` | `CompactPaneLength` | Overlays content |

`PanePlacement.Right` swaps the columns and aligns the pane, separator and content to the right. The separator appears only on an open, nonzero-width pane. The root clips overlay content to its own bounds.

## Native input and focus behavior

- `PART_CloseButton` and `PART_LightDismissButton` are native `Button` parts. Mouse capture, per-contact touch capture, Enter/Space activation and automation Invoke stay in the runtime; product code contains no pointer-capture or `DragMove` replacement.
- The close button is an Astra affordance, visible at the bottom of every open pane. The stock upstream SplitView template does not provide this button.
- Light dismiss is a native transparent-content button filled with the smoke token. It is visible and invocable only for an open `Overlay` or `CompactOverlay`; `IsTabStop` and `Focusable` are false.
- Escape closes an open light-dismissible pane and is marked handled. Inline modes leave Escape to their content.
- Opening a light-dismissible pane focuses `PART_PaneRoot`; closing restores the prior focus through a weak reference when that element is still focusable.
- A later nonzero-to-nonzero host size change light-dismisses an open overlay pane. Initial layout does not close an initially open pane.
- Retemplating removes old button handlers before resolving new parts. Caller styles, including an explicit local `null`, are not overwritten.

## Resource substitutions

No shared resource file was changed. The style consumes already-declared keys:

| Upstream role | Astra key |
| --- | --- |
| Pane/background chrome | `SolidBackgroundFillColorBaseBrush` |
| Pane divider | `DividerStrokeColorDefaultBrush` |
| Light-dismiss smoke | `SmokeFillColorDefaultBrush` |
| Pane text | `TextFillColorPrimaryBrush` |
| Subtle button fill | `SubtleFillColorTransparentBrush` |

These are theme-aware substitutions, not claims that the unavailable upstream `SystemControlPageBackground*` brush aliases were reproduced. Numeric dimensions remain literals because this runtime's JALXAML reader does not reliably parse standalone `x:Double` resource rows.

## Evidence status

- **Code review:** completed against the pinned C++ implementation and public 26.11.0 assembly metadata.
- **Compile:** `dotnet build FluentJalium.slnx -m:1 --no-restore` succeeded with 0 warnings and 0 errors.
- **Runtime/behavior:** all 39 `AstraSplitViewTests` cases passed in the combined integration run. Coverage includes defaults/validation, all sixteen mode/open/placement geometry cells, content identity, logical ownership, `NaN` sizing, immediate events, automation, Enter/Space/Escape, synthetic mouse/touch, overlay-only dismissal, resize behavior, retemplating and caller-style preservation.
- **Visual/pixels:** no capture or pixel comparison. The Gallery `navigation` page mounted and closed cleanly in
  33.1 s with no remaining Gallery process; that smoke is separate from visual parity.
- **Hardware input:** no mouse, touch, keyboard or gamepad hardware evidence. Synthetic input is not hardware evidence.

## Known Gaps and substitutions

1. No VSM or pane animation. State and geometry changes are immediate; upstream's 200 ms open and 100 ms close transitions are not reproduced.
2. `PaneOpening` is immediate as upstream, but `PaneClosed` is also immediate. There is no transition-completion `PaneOpened` event.
3. `PaneClosing` cancellation, `LightDismissOverlayMode`, `TemplateSettings` and `OnBackButtonPressed` are not implemented.
4. Light dismiss covers only the SplitView's exposed content bounds. The upstream outer popup with four polygonal display-region areas is not reproduced.
5. Full WinUI tab-stop trapping, first/last pane focus traversal, gamepad B/directional behavior and XamlRoot-change dismissal are not implemented.
6. The pane does not receive upstream's custom Window automation peer, and the dismiss part is a native Button rather than the upstream custom light-dismiss peer.
7. Right-to-left `FlowDirection` geometry has not been measured; the implemented placement contract is explicit `PanePlacement.Left`/`Right`.
8. `Content` accepts non-UIElement objects because the native base property does. That is a deliberate runtime substitution, not exact WinUI typing parity.
9. No complete WinUI parity is claimed.

## Integration status

- `Styles/SplitView.jalxaml` is embedded and listed in `src/FluentJalium/Themes/Manifest.txt`.
- `Catalog.json` carries the owned-type entry, and the Gallery navigation page hosts all four display modes and a pane toggle.
- The serial build passed with 0 warnings/errors, and the final combined theme/catalog/localization/control regression
  passed 121/121 for this batch.
- `docs/astra/audits/known-gaps.md` and the other generated inventories are regenerated by the final serial gate; this audit remains their source marker.
