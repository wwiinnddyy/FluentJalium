# TwoPaneView 出口审计（2026-11-25）

## 依据与决定

- WinUI：`microsoft-ui-xaml` @ `19e3bdc3ccf3361393d623d3a5d2667cb8f33229`
  - `controls/dev/TwoPaneView/TwoPaneView.idl:25-66`：四个公开枚举、属性、只读 `Mode` 和唯一事件 `ModeChanged`。
  - `TwoPaneView.h:11-15`：两个 641 默认阈值，Pane1 = `1 Auto`、Pane2 = `1 Star`。
  - `TwoPaneView.cpp:103-177`：宽先于高、严格大于、内部六态到公开三态，以及 `ModeChanged` 只在公开模式变化时发出。
  - `DisplayRegionHelper.cpp` 与 `TwoPaneView.cpp:114-150,180-270`：跨显示区域的单区域分支。
- 方法参照：`ModernWpf` @ `23555a6c00623b2f80e67f20d7f1df49a1d28ad8`
  - `ModernWpf.Controls/TwoPaneView/TwoPaneView.cs:37-54`：模板部件命名；`:67-137`：依赖属性与默认值。
  - 其 `TwoPaneView.xaml` 的六命名 ColumnDefinition/RowDefinition 无法由本运行时解析，故 Astra 只保留根 Grid 与两个 ScrollViewer 部件。
- 运行时：NuGet Jalium.UI 26.11.0。没有可用的 TwoPaneView 实现路径；本控件是自有 `Control`，模板只组合原生 `Grid` 与 `ScrollViewer`。

## 已实现契约

`FluentTwoPaneView` 暴露上游 IDL 的四个枚举、Pane1/Pane2、Pane1Length/Pane2Length、PanePriority、只读 Mode、宽高模式配置、两个最小尺寸和 `ModeChanged`。

单区域模式判定逐项对应 `TwoPaneView.cpp:140-149`：

1. PanePriority 决定单窗格显示哪一个。
2. `ActualWidth > MinWideModeWidth` 且宽配置不是 SinglePane 时进入宽模式。
3. 否则 `ActualHeight > MinTallModeHeight` 且高配置不是 SinglePane 时进入高模式。
4. 两者都成立时宽模式优先；恰好等于阈值仍是单窗格。
5. LeftRight/RightLeft 都映射公开 Wide，TopBottom/BottomTop 都映射公开 Tall。

负的最小尺寸在依赖属性层强制为 0。模式更新同时更新 Grid 几何，即使公开 Mode 没变，因此改变长度或排列方向也会重新布局。Pane 内容直接写入两个 ScrollViewer，不依赖本运行时未验证的 `Border.Child` 模板绑定。

## 证据

- **构建**：`dotnet build FluentJalium.slnx -m:1 --no-restore` 0 warning / 0 error。
- **行为**：`tests/FluentJalium.Tests/AstraTwoPaneViewTests.cs` 五例全部通过，覆盖默认值、641 严格阈值、Auto/Star 实际尺寸、两种排列顺序、宽优先、动态最小尺寸、负值钳制、事件非重复触发、空 Pane 和内容归属。几何用例要求至少四次实际渲染帧，最终组合回归 121/121 通过。
- **视觉**：Gallery `navigation` 页以 Height=220、MinWideModeWidth=MinTallModeHeight=0 的实例展示两个 Pane，并通过 `ModeChanged` 与 `SizeChanged` 显示当前公开模式。该页已注册文案与本地化，窗口冒烟正常挂载并关闭（33.1 s，无残留进程）；没有像素或视觉等价主张。
- **像素/输入**：本批没有像素、真实指针、触摸或硬件键盘证据。布局读数不等于完整视觉或输入证据。

## 已知偏差

1. 未实现 `DisplayRegionHelper` 的多显示区域判定；Astra 只执行上游的单区域规则。跨屏、双视图窗口和模拟区域不声称等价。
2. 不实现 VSM 过渡动画。上游通过 `GoToState` 切换六个内部视觉态，Astra 直接设置可见性和 Grid 行列。
3. 不增加 PaneOpening/PaneClosing：固定上游 IDL 只有 `ModeChanged`，公开模式变化时才发出该事件。
4. 模板没有命名 ColumnDefinition/RowDefinition 部件；这是本运行时解析限制的适配，不声称与 WPF 模板契约完全一致。
5. Pane 内导航、键盘焦点顺序和滚动行为由原生 ScrollViewer 与内容承担，本批未逐项硬件验证。
