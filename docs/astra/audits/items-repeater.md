# ItemsRepeater 非虚拟基础出口审计（2026-11-25）

## 依据

- WinUI：`microsoft-ui-xaml` @ `19e3bdc3ccf3361393d623d3a5d2667cb8f33229`
  - `controls/dev/Repeater/ItemsRepeater.idl:150-200`：ItemsSource、ItemTemplate、Layout、元素查询与三类生命周期事件。
  - `ItemsRepeater.idl:391-413`：Prepared/Clearing/IndexChanged 事件参数。
  - `ItemsRepeater.idl:202-267`：ElementFactory 与 VirtualizingLayoutContext；本运行时没有对应公共抽象。
- 运行时：NuGet Jalium.UI 26.11.0；原生 ItemsControl 已负责 ItemsSource、DataTemplate、ContentPresenter、容器生成和逻辑归属。

## 决定

`FluentItemsRepeater` 派生原生 `ItemsControl`，只补两件 runtime 缺口：把 ItemsPanel 换成 `FluentLayoutPanel`，以及向宿主报告元素准备/清理。它不重建第二条数据、模板、容器或选择管线。

公开查询为 `GetElement(int)`、`TryGetElement(int, out UIElement?)`、`GetElementIndex(UIElement)`。与 WinUI 固定 IDL 的差异是：WinUI 的 `TryGetElement(int)` 直接返回 UIElement，Astra 采用 .NET 的 bool/out 形式；`GetElement` 是额外便捷入口。Clearing 参数增加逻辑 Index，Prepared 参数保留 Element/Index。Astra 不发布 `ElementIndexChanged`，因为原生增量移除路径不会给本层一致的旧索引/新索引通知。

## 生命周期适配

- 26.11.0 的 `ItemsPresenter` 只读取 `ItemsControl.ItemsPanel`，不会调用宿主的 `CreateItemsPanel`。因此构造函数通过
  `ItemsPanelTemplate.SetVisualTree` 原子发布已绑定 `Layout` 的 `FluentLayoutPanel`；默认 `PanelType` 路径只创建宿主，
  会留下 `Layout=null` 并让子项重叠。MeasureOverride 前与 ItemsPanel/Layout 变化时还会同步替换的布局对象；
  仅重写 `CreateItemsPanel` 会静默退回原生 `StackPanel`，使间距与方向设置失效。
- 初次 `ElementPrepared` 在 MeasureOverride 中、原生容器已生成并挂到 ItemsHost 后发出。这样在设置 ItemsSource 之后订阅事件也能观察到初始元素。
- `ClearContainerForItemOverride` 负责经过该回调的清理。
- 原生 ItemsControl 的部分增量移除直接操作 Panel.Children，绕过 ClearContainer；Measure 后对已公告元素做一次差异，仍为脱离的公告元素补发 `ElementClearing`。
- RefreshItems 先提升 changeVersion 并清理旧公告，再调用原生刷新；差异过程中版本改变就停止，避免把新一轮容器当成旧一轮。
- 索引来自原生 `ItemContainerGenerator`，因此两个值相等但独立的数据项仍按 occurrence 拥有独立容器。

## 证据

- **构建**：`dotnet build FluentJalium.slnx -m:1 --no-restore` 0 warning / 0 error。
- **行为**：`tests/FluentJalium.Tests/AstraItemsRepeaterTests.cs` 五例通过：全量实现与重复相等项、原生模板/DataContext/逻辑归属、替换 Layout 后重排、显式自定义 `FluentLayoutPanel` ItemsPanel 的布局初始化、ObservableCollection add/remove/replace/clear 与生命周期事件。最终组合回归 121/121 通过。
- **Gallery 冒烟**：`collections` 页挂载并正常关闭，耗时 32.9 s，无残留进程；这不是像素或视觉证据。
- **视觉/输入**：尚无像素、真实指针、触摸或硬件键盘证据。

## 已知偏差

1. 全量实例化，没有 virtualization、recycling、viewport cache 或 scroll anchoring。
2. 没有 IElementFactory、ItemsSourceView、ElementFactoryGet/RecycleArgs。
3. 没有 ItemTransitionProvider、ElementIndexChanged、GetOrCreateElement 的强制实现语义。
4. 本批验证的是 ItemsControl 的小型/全量集合路径，不声称超长列表性能或完整 WinUI 生命周期时序。
5. ElementPrepared/Clearing 的 Measure 后时序是适配结果，不与上游内部通知时点混称。
