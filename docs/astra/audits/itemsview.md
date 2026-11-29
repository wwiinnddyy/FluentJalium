# ItemsView / ItemContainer foundation audit

## Status and authority

This batch adds an Astra-owned foundation on native Jalium `ItemsControl`; it is not the WinUI repeater and does not
claim WinUI factory or virtualization parity.

- Runtime authority: NuGet Jalium.UI 26.11.0. Sibling `Jalium.UI` source was read only as API evidence.
- WinUI reference: `microsoft-ui-xaml` at `19e3bdc3ccf3361393d623d3a5d2667cb8f33229`, principally
  `controls/dev/ItemsView/{ItemsView.idl,ItemsView.cpp,ItemsViewInteractions.cpp,SingleSelector.cpp,
  MultipleSelector.cpp,ExtendedSelector.cpp,NullSelector.cpp}` and
  `controls/dev/ItemContainer/{ItemContainer.idl,ItemContainer.cpp}`.
- Serial integration build, combined runtime tests and the Gallery collections-page smoke have passed. Visual
  parity and physical mouse/touch/pen input remain unclaimed.

## Implementation shape

`FluentItemsView` derives from native `ItemsControl`. Native `ItemsSource`, `ItemTemplate`, `ItemsPanel`, the item
collection and `ItemContainerGenerator` provide realization, logical ownership and occurrence-aware mappings.
Generated and own containers are both `FluentItemContainer`.

The default `ItemsPanel` creates `FluentLayoutPanel`; `Layout` defaults to vertical `FluentStackLayout`. Replacing
`ItemsPanel` replaces the layout route. `FluentLayoutPanel` is not `IScrollInfo`, so `ItemsView.jalxaml` deliberately
uses `CanContentScroll="False"` and physical scrolling.

## Public API decisions and deviations

| Surface | Astra contract | Deviation / reason |
| --- | --- | --- |
| `ItemsSource` | Inherited native property | Native ownership is retained. |
| `ItemTemplate` | Inherited native `DataTemplate` | WinUI uses `IElementFactory`; Jalium has no factory surface. |
| `ItemsPanel` | Inherited native `ItemsPanelTemplate` | Represents a panel type/factory, not WinUI's configurable `Layout` object. |
| `Layout` | Astra `FluentLayout` property | Used only by `FluentLayoutPanel`; ignored by another panel type. |
| `SelectionMode` | Astra `ItemsViewSelectionMode`: None, Single, Multiple, Extended | Native selection enum has no None. Default is Single, matching WinUI. |
| `SelectedIndex` | Read/write, first selected occurrence or -1 | Requested addition; WinUI exposes only read-only `CurrentItemIndex`. |
| `SelectedItem` | Read/write, first selected occurrence or null | Assignment replaces selection with one occurrence. |
| `SelectedItems` | Read-only snapshot in source order | Not a live WinUI-style vector/observable collection. |
| `CurrentItemIndex` | Read-only, independent of selection | Tracks current/focused item. |
| `ItemClick` | Astra invocation event | Same notification as `ItemInvoked`. |
| `ItemInvoked` | WinUI event name with `FluentItemsViewItemInvokedEventArgs` | Event arguments are Astra-owned because Jalium has no ItemsView ItemInvoked args. |
| `Select`, `Deselect`, `IsSelected`, `SelectAll`, `DeselectAll`, `InvertSelection` | Index/occurrence operations | `SelectAll` and `InvertSelection` remain available in Single, following SelectionModel behavior rather than treating the mode as a hard model cap. |
| `FluentItemContainer.Child` | `UIElement` alias over `ContentControl.Content` | No second content store and no `ChildProperty`; WinUI's Child is UIElement/factory-produced. |
| `IsMultiSelect`, `IsPointerPressed` | Public style-contract properties | Upstream equivalents are internal; native `IsPressed` is not public and native mouse capture cannot represent unified touch/pen state. |

`SelectedItems` snapshots preserve duplicate occurrences but do not notify collection changes. Consumers should use
`SelectionChanged` and re-read the property.

## Selection and invocation semantics

Selection is stored as `SortedDictionary<int, object?>`, keyed by source occurrence. Equality-based lookup is used
only when setting `SelectedItem`; equal duplicate values at different indices remain distinct selections.

- Single: normal interaction selects; Control toggles.
- Multiple: normal interaction toggles; Shift applies a range according to anchor/target selection state.
- Extended: Shift replaces the anchor range; Control toggles; Shift+Control adds a range; normal interaction on an
  already selected item preserves selection.
- None rejects user and programmatic selection.
- Assigning `SelectedItem` or `SelectedIndex` replaces selection with one occurrence, including in multi-select
  modes. Invalid index assignment clears selection; `Select`/`Deselect` throw for invalid indices.
- Container `IsSelected` and host selection synchronize in both directions under reentrancy guards.
- Selection events contain occurrence-aware added/removed item lists. Insert and move remapping does not raise a
  selection-membership event.

Pointer release and Enter process selection. Invocation is separate: pointer release invokes only in None when
enabled; Enter invokes in every mode when enabled; Space invokes only in None. `ItemClick` and `ItemInvoked` receive
the same Astra arguments. Double-tap/double-click invocation is not implemented.

## Focus, keyboard and input

Home, End, PageUp, PageDown and arrows move current/focus/selection. Stack adjacency is used for the matching axis;
other layouts use geometry. Entering the item area from outside updates current item without selecting. Subsequent
item-to-item focus movement applies the mode's focus-selection policy. Shift focus uses the range anchor.

Keyboard focus arguments in Jalium do not carry modifiers, so focus selection reads `Keyboard.PrimaryDevice.Modifiers`.
Key-down arguments carry their modifiers directly.

Pointer state uses public unified `PointerDown`/`PointerUp` events for mouse, touch and pen. Only primary left mouse
press/release or non-mouse contact/release activate. Right-button, cancellation and disabled paths clear/reject
activation. No pointer is captured, so touch/pen panning is not converted into mouse-only DragMove or blocked by a
container capture. Synthetic tests cover routed input only; hardware panning remains an integration gate.

## Container ownership and lifecycle

Preparation attaches host handlers once, configures permissions, imports preselection from own containers and pushes
model selection into generated containers. Clearing revokes handlers before resetting owner, mode, pointer state and
selection.

Native full refresh/`RemoveAll` does not invoke clear for every container, and own containers can skip normal clear.
Astra therefore detaches all tracked handlers before full refresh and explicitly detaches removed/replaced/reset
containers. Collection add/remove/replace/move/reset remaps selection, current index and range anchor by occurrence.
Own-container content and logical ownership remain native; Astra never rewrites the content pipeline.

## Style integration

`Styles/ItemsView.jalxaml` provides named and implicit host/container styles. Templates have one visual root and use
ordinary `Trigger`/`MultiTrigger`; there is no VSM, unconditional retemplating, private reflection or resource repair
loop. Existing palette tokens only are consumed.

`Styles/ItemsView.jalxaml` is embedded and listed in `Themes/Manifest.txt`; `Catalog.json` carries both the host and
container entries. The Gallery collections page hosts a live multiple-selection sample with invocation reporting.
Tests exercise the embedded dictionary through the normal theme fixture rather than a per-window repair path.

## Runtime limitations and compile-risk spots

- All items are realized. There is no `IElementFactory`, `ItemsSourceView`, viewport recycling, virtualization,
  incremental data fetching or drag-reorder parity.
- Custom virtualizing panels are outside this foundation's validated contract. Selection model indexes remain
  source-based, but only mounted containers can receive visual/focus updates.
- `SelectedItems` is a snapshot; no specialized automation peers or high-contrast visual audit is included.
- `Child` aliases `Content`; code assigning non-UIElement content must use `Content`, not `Child`.
- Synthetic focus, routed input and collection lifecycle are covered by the tests below. Real touch/pen panning and
  physical keyboard traversal remain integration work.

## Validation evidence

- **Compile:** `dotnet build FluentJalium.slnx -m:1 --no-restore` succeeded with 0 warnings and 0 errors.
- **Behavior:** all `AstraItemsViewTests` passed in the combined 121-case regression. That run also includes
  SplitView, AnnotatedScrollBar, PagerControl, ItemsRepeater, layout, TwoPaneView, catalog, localization and theme
  manager gates. It covers duplicate occurrences, collection remapping, refresh cleanup, synthetic focus/input and
  the Shift+Control range behavior (`replace: !ctrl`).
- **Gallery smoke:** the `collections` page mounted and closed cleanly in 32.9 s; no Gallery process remained.
- **Visual/pixels:** no selected-indicator or pressed/hover capture was produced. Window smoke is not visual parity.
- **Hardware input:** no physical mouse, touch, pen or keyboard evidence is claimed.
- **Commit/push:** not performed.
