# LayoutPanel 与三种非虚拟布局出口审计（2026-11-25）

## 依据

- WinUI：`microsoft-ui-xaml` @ `19e3bdc3ccf3361393d623d3a5d2667cb8f33229`
  - `controls/dev/Repeater/ItemsRepeater.idl:214-307`：LayoutContext、NonVirtualizingLayoutContext、Layout 与 NonVirtualizingLayout 的公开契约。
  - `ItemsRepeater.idl:425-...`：UniformGridLayout 的属性与默认值。
  - `controls/dev/Repeater/FlowLayoutAlgorithm.cpp:860-863`：非换行布局在 Arrange 时把 minor/cross 轴扩到最终可用尺寸。
  - `controls/dev/LayoutPanel/LayoutPanel.idl:8-25`：Layout、Padding 和外观属性。
- 运行时：NuGet Jalium.UI 26.11.0。本运行时没有 `VisualStateManager`、`ItemsSourceView`、`IElementFactory` 或虚拟化布局上下文，因此本批只交付非虚拟布局基础设施。

## 交付表面

- `FluentLayoutContext`：保存 `LayoutState`，内部另带 ArrangeOffset，供 Panel 的 Padding 使用。
- `FluentNonVirtualizingLayoutContext`：保存当前子元素的类型化快照。
- `FluentLayout` / `FluentNonVirtualizingLayout`：初始化、反初始化、Measure/Arrange 与失效事件。
- `FluentLayoutPanel`：原生 Panel，把测量和排列委托给 Layout；替换 Layout 时先反初始化旧实例；Padding 作为内容区 inset。
- `FluentStackLayout`：水平/垂直、相邻间距、非换行 cross-axis stretch。
- `FluentUniformGridLayout`：最小单元、MaximumRowsOrColumns、三种 stretch、六种 justification。
- `FluentFlowLayout`：可变尺寸换行、行距/项距、六种 line alignment。

## 关键判定

`FluentStackLayout` 的 cross-axis stretch 不是把 DesiredSize 误当 Arrange size。上游在非换行 Arrange 中明确执行 `MinorSize(bounds) = max(MinorSize(bounds), Minor(finalSize))`；因此垂直栈的有限宽度和水平栈的有限高度必须覆盖最终可用尺寸。测试最初反向期待 30/100 的 DesiredSize，是把上游行为读错了，产品没有为此回退。

本运行时的 `Panel.Children` 没有公开 CollectionChanged，且 `UIElementCollection` 是非泛型 `IList`。上下文在每次 Measure/Arrange 前取 `OfType<UIElement>().ToArray()`，避免依赖不存在的通知或误选泛型集合断言重载。布局几何用 `TranslatePoint` 读回，未把 `LayoutInformation.GetLayoutSlot()` 当视觉偏移。

## 证据

- **构建**：`dotnet build FluentJalium.slnx -m:1 --no-restore` 0 warning / 0 error。
- **行为**：`tests/FluentJalium.Tests/AstraLayoutTests.cs` 九例通过，覆盖空布局、替换/失效、Padding、Stack 两方向与 cross-axis stretch、UniformGrid 拉伸/justification/最大值、Flow 换行与行对齐；最终组合回归 121/121 通过。
- **视觉/输入**：本批尚无像素、真实指针、触摸或硬件键盘证据；后续 Gallery 只作为可视化示例，不补称这些证据。

## 已知偏差

1. 全部实例化，不虚拟化、不回收、不提供 RealizationRect、缓存长度或锚点。
2. 只实现非虚拟布局；上游 UniformGridLayout/StackLayout 的虚拟化路径不在本表面内。
3. 不实现 ItemCollectionTransition、动画、IndexBasedLayoutOrientation 或虚拟化上下文失效回调。
4. LayoutPanel 未实现上游 BorderBrush、BorderThickness、CornerRadius；需要外观时由宿主 Border 承担。
5. 属性几何算法是 Astra 适配，不声称通过上游全部 API/Interaction 测试或逐像素等价。
