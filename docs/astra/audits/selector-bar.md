# SelectorBar 审计（2026-11-25）

## 0. 权威与结论

- 运行时权威：NuGet Jalium.UI **26.11.0**（程序集 informational version 实测为 `26.11.0`，对应源码提交 `c14d1a8f42ce1355ab37c60333c3729a6b9c72ab`）。
- WinUI 参考：`microsoft-ui-xaml` @ `19e3bdc3ccf3361393d623d3a5d2667cb8f33229`。
- 适配方法参考：`ModernWpf` @ `23555a6c00623b2f80e67f20d7f1df49a1d28ad8`。
- 结论：26.11.0 没有 `SelectorBar`、`SelectorBarItem`、`ItemContainer`、`ItemsView`、`ItemsRepeater` 或 `StackLayout`；原生 `Selector : ItemsControl` 的抽象类与数据项 API 也不兼容。Astra 新增 `FluentSelectorBar` 与 `FluentSelectorBarItem`，以直接 typed item 容器、横向 `ScrollViewer`/`StackPanel` 和自有输入路径落地。

## 1. 上游证据

`controls/dev/SelectorBar/SelectorBar.idl`：

- `SelectorBar : Control`，`[ContentProperty("Items")]`。
- get-only `IVector<SelectorBarItem> Items`、nullable `SelectedItem`、无 payload 的 `SelectionChanged`。
- `SelectorBarItem : ItemContainer`，自有 `Text`、`Icon`，继承 `Child` 与 `IsSelected`。
- 没有 `SelectedIndex`、公开 `ItemsSource`、`ItemTemplate` 或任意数据项契约。

`SelectorBar.cpp:98-127` 在 bar 获得焦点且没有可聚焦选中项时，选中 CurrentItemIndex 或首个可聚焦项。Astra 保留这一焦点语义；指针按压取消只回滚 press/capture，不回滚焦点已经建立的 selection。Left/Right 在 `MoveFocusFrom` 中显式同步目标选择，避免已有 selection 让新焦点项停在未选中状态。

`SelectorBar_themeresources.xaml` 的 Default/Light 行一致：

- 18 个 brush 别名：宿主背景、pill/disabled pill、5 个 border、5 个 foreground、5 个 item background。
- 9 个 Thickness：宿主 padding/border、item border、selected inner、icon/text margin、item padding、selection/focus visual margin。
- 4 个 `x:Double`：pill height 3、pill width 4、icon scale 0.8、item spacing 8。

`SelectorBar.xaml` 的 visual states 是 `UnselectedNormal`、`UnselectedPointerOver`、`UnselectedPressed`、`SelectedNormal`、`SelectedPointerOver`、`SelectedPressed`，加 `Enabled`/`Disabled`。`PillTransform` 与 `IconTransform` 由动画驱动。

## 2. 26.11.0 实测契约

`spike/NextControlProbe` 对 NuGet 程序集测得：

- 上述 SelectorBar 家族类型全部 ABSENT；原生 `Selector` 可实例化，但 generated item 是 `Border:PART_ContainerRoot`，CLR `IsSelected` 不会同步 host selection。
- 派生 `ContentControl` 调用 `UseTemplateContentManagement()` 后能实例化自己的模板。
- 派生 `ItemsControl` 实现 `IsItemItsOwnContainerOverride` / `GetContainerForItemOverride` 后，`ObservableCollection<FluentSelectorBarItem>` 直接生成 item 容器，不产生 wrapper。
- `TouchDevice` 抽象；运行时提供 internal sealed `PointerTouchDevice(int, UIElement?)`。测试只反射这个具体类型来合成触摸，不反射框架私有字段。
- 产品响应 Preview routed events；合成测试必须发布 Preview 事件。
- UI Automation 的 `FrameworkElementAutomationPeer`、`ItemsControlAutomationPeer`、`ItemAutomationPeer`、Selection/SelectionItem patterns 均可用。

## 3. 资源与模板落点

- `ThemeResources/SelectorBar.jalxaml` 发布 18 个 brush 与 7 个 Thickness；pill 使用 `AccentFillColorDefaultBrush`，disabled pill 使用 `AccentFillColorDisabledBrush`，透明行使用 `ControlFillColorTransparentBrush`。
- 不发布 `SelectorBarSelectedInnerThickness`：Thickness 资源不能直接落到 Jalium `Rectangle.StrokeThickness`。也不发布 `SelectorBarItemFocusVisualMargin` 与 4 个 `x:Double`；对应几何使用字面量。
- `Styles/SelectorBar.jalxaml` 使用 ordered triggers 代替 VSM，部件为 `PART_Root`、`PART_ItemsView`、`PART_ContainerRoot`、`PART_CommonVisual`、`PART_IconVisual`、`PART_TextVisual`、`PART_ChildVisual`、`PART_SelectionVisual`。
- 选中 pill 保持上游 **4×3**；icon scale 0.8、spacing 8、item padding `12,10,12,7` 与 icon margin `-2,0` 来自上游。
- 两个字典登记进 `Themes/Manifest.txt`，资源文件加入 `AstraResourceKeyTests.Transcribed_control_rows_are_read_by_a_template`。
- Gallery Navigation 页提供 icon/text/disabled 示例；可见文案由 `GalleryText` 集中登记。typed item 登记为逻辑子节点，现有 `TextSweeper` 可到达 item 的 `Child`；item 的 `Text` 不是 `ContentControl.Content`，由 Gallery 现有动态文本写入器按捕获的英文原文切换，不另建翻译机制。`TextSweeper.Apply(IEnumerable<FrameworkElement>)` 改为一次合并遍历，避免逐根扫描把先前根的 authored text 当 stale 删除。

## 4. 回归与四类证据

- **构建**：聚焦 Debug 命令构建产品、Localization、Gallery、Launcher 与测试程序集，**0 警告 0 错误**；当前 SelectorBar **50/50**，AutoSuggestBox/SelectorBar/RichTextBox/Localization 合并 **238/238、0 skip（1m42s）**。此前完整 Debug 快照 **1770/1770、0 skip（8m13s）**；它早于当前异常回滚与 RichTextBox 批，不作为本快照的完整闸口结论。
- **行为**：Light/Dark 资源、隐式样式与 direct containers、app Style/显式 null、Icon/Text/Child 独立 visibility、programmatic/item-originated selection、Remove/Replace/Clear/Reset owner 清理、preselection、foreign item 拒绝、焦点自动选择、Enter/Space、Left/Right 跳过 disabled、Escape cancel、mouse/touch capture、触摸内外释放、disabled/collapsed selection、automation name 与 Selection/SelectionItem patterns。Replace 回归先复现“被替换的已选项清空后，新项的 preselection 未被发现”，再修复集合变更顺序。静态审查又补出 DP 直接写入可绕过成员校验、模板重入保留旧 ItemsSource、typed item 未进入逻辑树、多根扫描丢失首根原文四类缺陷；四项均先红后绿，模板移除/重入与 Gallery 中英文往返也有运行时回归。复审补齐逻辑环、重叠根去重、foreign Child/Icon 换主失败、正常清空、模板后指标同步、鼠标 PointerCancel 与 Child automation name。
- **逻辑所有权重入**：26.11.0 的 `AddLogicalChild` 在入表前同步触发 `Loaded`，`RemoveLogicalChild` 在清父前同步触发 `Unloaded`；逐事件重放会让 clear-restore 无限循环，也会让外层发布覆盖 handler 的终态。当前实现把 Content/Child/Icon 的已提交值与事务期望值分开，重入赋值只校验并更新期望值，事务结束后按槽位对账逻辑树与 DP。自有呈现器只接受 `ContentPresenter`/`ContentControl` 且 `TemplatedParent` 链到达 item，模板孙节点不再被误判为内容。回归覆盖 Loaded 清空、Unloaded 替换/自恢复、Loaded clear-restore 去重、Unloaded 跨槽转移到 Icon、模板孙节点拒绝，以及拒绝值不残留。
- **异常原子性**：Loaded 在入表前抛出时先完成逻辑挂载再回滚卸下；Unloaded 在清父前抛出时恢复已提交子节点与逻辑列表。新增独立挂载项的 Loaded/Unloaded 双异常回归：若宿主无法可靠卸下，允许保留一份已附着内容，但 DP、Has*、逻辑父与逻辑子列表必须同属该终态，原 Loaded 异常仍抛出。owner 辅助回滚则先卸载 item。另有 remove/remove-readd 重入回归：`_detachingItems` 与按当前成员/Owner 的再挂载避免回滚覆盖 handler 的集合决定。三条回归均先红后绿。
- **视觉**：选中 pill 的 4×3 几何读回正确；离屏白底捕获要求至少 2 个 `SelectorBarItemPillFill` 精确像素。实测直方图包含该色 2 像素；这只是静止选中表面的归因，不是所有状态或 WinUI 截图 parity。
- **硬件输入**：**0 条**。鼠标、触摸和键盘均为合成路由事件；没有真实指针、触摸、pen、硬件键盘、混合 DPI、HighContrast 或屏幕阅读器证据。

完整串行 Release 闸口结果在批次验证后同步到 `ROADMAP.md`。

## 5. Known Gaps / 不声称

1. 没有 ItemsRepeater/ItemsView 虚拟化、布局切换或 viewport 管理；横向 `StackPanel` 是非虚拟化实现。
2. 没有任意数据项、公开 `ItemsSource`、`ItemTemplate`、`SelectedIndex` 或多选；这是 typed-item API 的有意边界。
3. 没有 VSM、pill/icon transform 动画、pressed scale 或 focus visual margin。
4. `SelectorBarSelectedInnerThickness`、4 个 `x:Double` 与 focus margin 行未发布；不声称上游 resource key 全集。
5. 自动化 fallback control name 仍是英文；Selection patterns 只有合成 peer 证据。
6. 没有真实硬件输入、HighContrast 像素或屏幕阅读器证据。
