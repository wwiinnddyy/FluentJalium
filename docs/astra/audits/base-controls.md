# Base Controls 审计（2026-11-25；GroupItem 增补 2026-11-29）

## 0. 权威与结论

- 运行时权威：NuGet Jalium.UI **26.11.0**。sibling source 只作参考且可能更新；本文件 blob 是源码证据快照，不是 NuGet 包来源声明。
- WinUI 参考：`../microsoft-ui-xaml` @ `19e3bdc3ccf3361393d623d3a5d2667cb8f33229`，只读。
- 适配方法参考：`../ModernWpf` @ `23555a6c00623b2f80e67f20d7f1df49a1d28ad8`，只读。
- 结论：`ContentControl` 与 `ItemsControl` 保持 keyed opt-in；九个叶族采用隐式样式。`Label` 使用原生要求的 `LabelBorder` 模板；`GroupItem` 使用默认 `ContentTemplate` 适配字符串头部；`Frame`、`Page`、`ToolBar`、`StatusBar`、`StatusBarItem`、`TabControl`、`TabItem` 保持 property-only。
- Catalog 将本批标为 `native-adaptation`：它证明本宿主的属性或部件读取路径，不表示 WinUI API、模板或几何的逐键转录。

## 1. 上游文件证据

### 1.1 Jalium 原生权威

以下路径均相对于 `Jalium.UI`，blob 取自源码证据快照 `c14d1a8`；运行时行为仍以 NuGet 26.11.0 实测为准。

| 文件 | blob(8) | 本批用途 |
|---|---|---|
| `src/managed/Jalium.UI.Controls/ContentControl.cs` | `fd643299` | direct/template content 模式、内容 DP 与 presenter 契约 |
| `src/managed/Jalium.UI.Controls/ItemsControl.cs` | `20db2496` | 容器生成、`ItemsPresenter`、`ItemsPanel` 与 fallback host |
| `src/managed/Jalium.UI.Controls/Label.cs` | `d13d536d` | `LabelBorder` 部件、access key 与 pointer focus |
| `src/managed/Jalium.UI.Controls/Frame.cs` | `750934ab` | 导航内容直接呈现、无模板实例化路径 |
| `src/managed/Jalium.UI.Controls/Page.cs` | `cbea20fe` | 原生背景自绘与直接内容呈现 |
| `src/managed/Jalium.UI.Controls/ToolBar.cs` | `dc690eb4` | 原生 `ToolBarPanel`、overflow 与自绘开关 |
| `src/managed/Jalium.UI.Controls/Primitives/StatusBar.cs` | `f06d08a0` | 水平 item host、容器与顶部边框 |
| `src/managed/Jalium.UI.Controls/Primitives/StatusBarItem.cs` | `641e67f0` | 内容测量/自绘、padding、separator 与 foreground resolver |
| `src/managed/Jalium.UI.Controls/TabControl.cs` | `3f3dbe60` | `TabControl`、`TabItem`、`HeaderedContentControl` 的生成与自绘契约 |
| `src/managed/Jalium.UI.Controls/GroupStyle.cs` | `ba8377c0` | `GroupItem` 的 direct-content 限制 |
| `src/managed/Jalium.UI.Controls/Documents/Inline.cs` | `e51b0c93` | `Hyperlink` 是 Span，不是可模板化 Control |
| `src/managed/Jalium.UI.Controls/WrapPanel.cs` | `3a41cb4f` | 无模板/容器，继承 Panel 的绘制与布局 |
| `src/managed/Jalium.UI.Controls/CommandBarFlyout.cs` | `b6fcde6f` | `CreatePresenter` 复用原生 CommandBar |

`StatusBarItem` 在 pinned commit 与当前 sibling 中无差异；其他结论均以 pinned blob 为准，不把较新的 sibling HEAD 当运行时有。

### 1.2 WinUI 参考边界

pinned WinUI 的权威声明位于：

- `dxaml/xcp/dxaml/idl/winrt/controls/microsoft.ui.xaml.controls.controls2.idl`，blob `aaa2d27a`。
- Frame：第 1845 行，`unsealed runtimeclass Frame : Microsoft.UI.Xaml.Controls.ContentControl, INavigate`。
- Page：第 1947 行，`unsealed runtimeclass Page : Microsoft.UI.Xaml.Controls.UserControl`。
- 同 commit 的 `controls.idl`，blob `bde00e8f`，不含这六项声明。

pinned WinUI 中没有 `Label`、`ToolBar`、`StatusBar`、`TabControl` 的 runtime-class/interface 声明，也没有这四者或 `Page` 的默认样式/模板文件。它们是 WPF 家族名称，不能伪称有 WinUI 控件模板。

Frame 的唯一可引用模板位于：

- `dxaml/xcp/dxaml/themes/generic.xaml`，blob `def26a61`；默认样式第 11929 行，模板第 11935 行。
- `dxaml/xcp/dxaml/themes/generic_perf2026.xaml`，blob `7c6b7524`；默认样式第 12033 行，模板第 12039 行。

两个 Frame 模板都只是绑定内容、背景、边框、padding、对齐与内容模板的 `ContentPresenter`。Jalium Frame 在 direct-content 模式下不消费该模板，因此本批不安装它。

GroupItem 的默认样式也在同一对字典中：`generic.xaml:11888-11927` 与 `generic_perf2026.xaml:11992-12031`。两者均设 `IsTabStop=False`，模板用两行 `Grid` 分开 `ContentControl#HeaderContent`（绑定 `Content`/`ContentTemplate`/`ContentTemplateSelector` 与 padding）和 `ItemsControl#ItemsControl`（绑定 `GroupItems`，带 tab navigation 与 item transitions）。这不是“WinUI 没有 GroupItem 样式”；不搬模板的原因是 Jalium 的 direct-content 与容器生成实测，不是上游缺席。`IsTabStop=False` 不依赖模板，本批按上游契约落下。

### 1.3 ModernWpf 适配参考

| 文件 | blob(8) | 采用方式 |
|---|---|---|
| `ModernWpf/Styles/ContentControl.xaml` | `024d9706` | 只借鉴属性集合；不采用会扩大隐式爆炸半径的基础样式 |
| `ModernWpf/Styles/ItemsControl.xaml` | `9c4e2212` | 只借鉴 keyed `Border > ItemsPresenter` 结构 |
| `ModernWpf/Styles/Label.xaml` | `ae451b5c` | 验证 Label 是 WPF 家族，并对照边框/内容布局 |
| `ModernWpf/Styles/Frame.xaml` | `8d362eb2` | 记录模板存在，但因 Jalium direct-content 契约而不采用 |
| `ModernWpf/Styles/Page.xaml` | `03510b6b` | 记录模板存在，但因 Jalium 原生背景会双重绘制而不采用 |
| `ModernWpf/Styles/ToolBar.xaml` | `44715feb` | 对照 WPF toolbar 结构；不套用到原生 overflow panel |
| `ModernWpf/Styles/StatusBar.xaml` | `e92af9bc` | 对照 WPF status 家族；不绕过原生水平面板 |
| `ModernWpf/Styles/TabControl.xaml` | `62103750` | 只作方法参考；Jalium 的 retemplating 实测无效 |
| `ModernWpf/Styles/GroupItem.xaml` | `6fbf385b` | 记录 WPF 的 `PART_Header`/`ItemsPresenter` 形状；Jalium 不构建该 ControlTemplate，且不生成 GroupItem 容器，故不搬用 |

## 2. 基类边界

### 2.1 ContentControl

原生 DP 包含 `Content`、`ContentTemplate`、`ContentTemplateSelector`、`ContentStringFormat`、只读 `HasContent`、`ContentTransition` 与 `TransitionMode`。它本身不画背景/边框，也没有必需部件。

`_usesDirectContent` 默认 true；只有 `UseTemplateContentManagement()` 才让普通内容模板成为主呈现路径。直接模式支持 visual content、selected/implicit template 或生成的 `TextBlock`。

决定：发布 keyed `AstraContentControlStyle`，只设前景、padding 与字号，不发布隐式样式，不设 `Template`。这样派生控件和 Gallery 中直接放置的字符串/视觉内容保持原生行为。

### 2.2 ItemsControl

原生支持 `ItemsSource`、`ItemTemplate`、`ItemTemplateSelector`、`ItemsPanel`、`ItemContainerStyle`、`DisplayMemberPath`、group/search 与 `GroupStyle` 等 DP。`OnRender` 为空。

无模板时它通过 `CreateItemsPanel()` 建 fallback host；有模板时条目依赖 `ItemsPresenter`。`ItemsPresenter` 使用自己的 `ItemsPanel` 或垂直 `StackPanel`，不调用 `ItemsControl.CreateItemsPanel()`。默认容器是 `ContentPresenter`，visual `UIElement` 条目直接保留。

决定：发布 keyed `AstraItemsControlStyle` 与 `Border > ItemsPresenter` 模板；不发布隐式样式。内部 SelectorBar items host 没有精确样式，也没有 `ItemsPresenter`，隐式基础模板会破坏它。

## 3. 叶族适配

### 3.1 Label

构造器调用 `UseTemplateContentManagement()`；`OnApplyTemplate` 读取名为 `LabelBorder` 的 `Border`。没有该部件时，`OnRender` 会自绘背景和字符串/选区文字，`OnPostRender` 再补 CSS 边框，可能与模板内容重复。

决定：keyed + implicit 模板只包含 `LabelBorder` 与 `ContentPresenter`。默认背景透明、边框为零，避免 GroupBox 内部已有本地模板的 Label 再获得一层不透明标题面。

`RecognizesAccessKey=True` 生成 `AccessText`：显示文本去掉下划线，`AccessText.AccessKey` 保留助记键。pinned 源码中 `FocusTarget()` 由 pointer handler 调用；`AccessKeyManager.ProcessKey` 返回成功不等于 Label target 已获得焦点。因此行为测试只声称 pointer activation 可移动焦点，不声称 Alt+键完整通路。

### 3.2 Frame

导航把页面写入 `Content`。它没有自绘、模板管理、`OnApplyTemplate`、部件或容器覆写；直接继承的内容模式使普通模板通常无效。

决定：keyed + implicit property-only，不设 `Template`。保留导航内容与 journal API，不声称移植 WinUI 导航 UI。

### 3.3 Page

`Page : FrameworkElement`，不是 ContentControl。它有 `Background`、`Content`、字体、前景、`KeepAlive`、`Template`、`Title` 等 DP；`OnRender` 画背景。模板可选且没有命名部件，但模板必须显式呈现 `Content`。

决定：keyed + implicit property-only。原生已经画背景，再挂一层绑定 `Background` 的模板面会双重绘制。

### 3.4 ToolBar

它有 band/overflow、orientation、overflow mode 与 header DP。无模板时 `OnRender` 画背景，`OnPostRender` 画边框；`Template != null` 时跳过自绘。模板需要 `ItemsPresenter`。

`CreateItemsPanel()` 返回公开 `ToolBarPanel`，但 `ItemsPresenter` 绕过该 override。通用模板若只放默认垂直面板，会丢失原生 overflow 能力；本批不另造水平面板。

决定：keyed + implicit property-only，永不设 `Template`。

### 3.5 StatusBar 与 StatusBarItem

`StatusBar : ItemsControl`。`CreateItemsPanel()` 返回内部水平 `StatusBarPanel`；容器是 `StatusBarItem` 或 `Separator`。它始终画背景，并在 `BorderThickness.Top > 0` 时画顶部规则。

`StatusBarItem : ContentControl`，构造器设置 `IsTabStop=False` 并调用 `UseTemplateContentManagement()`。它没有公共模板部件契约，自己测量/绘制字符串或 visual content、背景、可选 separator 与边框。字符串测量包含 padding、border 与 separator 宽度。

其 foreground resolver 先接受本地 `Foreground`，否则依次读框架 `TextSecondary`、普通 `Foreground` 与白色 fallback。因此普通 style `Foreground` 不会压过共享 `TextSecondary` 资源。

决定：两者均 keyed + implicit property-only。StatusBar 使用 `0,1,0,0` 顶部边框；StatusBarItem 使用透明背景、零边框、`8,0` padding 与 14 DIP 字号，不设模板，也不声称覆盖原生 foreground resolver。

### 3.6 TabControl 与 TabItem

TabControl 始终生成 `TabItem`，自己画背景、strip、分隔线与 CSS 边框。`PART_SelectedContentHost` 只有声明，没有 retrieval；私有 presenter 已创建。retemplating 实测无效，现代 tab 行为由独立 `FluentTabView` 承担。

TabItem 构造器调用 `UseTemplateContentManagement()`，没有 visual children，自己画 header/状态背景/indicator。selected/hover 优先各自 DP，再读 `TabItemSelectedBackground` / `TabItemHoverBackground`；indicator 优先 `IndicatorBrush`，再读 `TabItemIndicator`。普通文字优先本地 foreground，否则读 `TextSecondary`。

决定：两者均 keyed + implicit property-only，不设模板。状态面与 indicator 使用 Astra 语义 token；不把资源解析顺序说成 WinUI visual-state storyboard。

### 3.7 GroupItem

`GroupItem : ContentControl`，没有自己的 DP。它与普通 ContentControl 一样保留 direct-content 模式：赋 `ControlTemplate` 只存值，不构建模板；managed ItemsControl 当前也不生成 GroupItem 容器。因此 ModernWpf 的 `PART_Header` + `ItemsPresenter` 模板既不会被构建，也没有分组容器入口。

属性路线实测不完整：父 `Foreground`/`FontSize`（包括直接写 `TextBlock` DP）不到达字符串生成的 TextBlock，DataTemplate 内 `TemplateBinding` 也不桥接父值；`FontWeight` 会继承。隐式样式生效时 `Style` 属性仍回读 null，不能据此判定样式未生效。

决定：发布 keyed `AstraGroupItemStyle` 与隐式行，设前景、14 DIP 字号、`IsTabStop=False` 和默认 `ContentTemplate`，不设 `Template`。默认模板创建 `TextBlock#GroupHeaderText`，直接消费 `TextFillColorPrimaryBrush`、14 DIP 与 NoWrap；主题资源在模板内可随 Light/Dark 更新。本地 `ContentTemplate` 优先，UIElement 内容绕过字符串模板。WinUI 的 `HeaderContent`/`ItemsControl` 两行模板与 ModernWpf 的 `PART_Header`/`ItemsPresenter` 形状都不声称已移植。

## 4. 明确不重模板或不新增类型

- `HeaderedContentControl`：Header 只进入 logical tree，direct-content 模式会阻止普通 Header+Content 模板。隐式样式会波及 FluentTabViewItem、GroupBox 与 Expander，本批不动。
- `GroupItem`：不安装已实测不构建的 `ControlTemplate`，也不新增顶替类型；只适配字符串头部，完整 grouped presentation 仍是缺口。
- `Hyperlink`：是 Span，不是 Control；构造器设置本地 foreground，且没有背景/边框/模板/容器。只保留行为，不发布样式。
- `WrapPanel`：没有模板或容器；继承 Panel 的背景/CSS 边框绘制。它可能是 items host，本批不隐式改背景，只验证 orientation、固定 item size、spacing 与 reflow。
- `CommandBarFlyout`：没有 `Style` / `ControlTemplate`；`CreatePresenter()` 创建原生 CommandBar。继续复用 `Styles/AppBar.jalxaml`，不新增第二套 popup/menu/scroll 机制。

## 5. Astra 落点

- 新产品：`src/FluentJalium/Styles/BaseControls.jalxaml`。
- 加载位置：`src/FluentJalium/Themes/Manifest.txt`，紧跟 `Styles/Common.jalxaml`。
- 隐式 TargetType：Label、Frame、Page、ToolBar、StatusBar、StatusBarItem、TabControl、TabItem、GroupItem。
- keyed-only：ContentControl、ItemsControl。
- 不发布 `FocusVisualMargin`、`UseSystemFocusVisuals` 或无法 round-trip 的 `x:Double` 资源。
- Gallery 增加 Navigation、Surfaces、Status 三处原生示例；Surfaces 的 GroupItem 同时展示字符串头部与直接视觉内容，并使用现有统一本地化遍历。

## 6. 四类证据（分开记）

- **编译**：产品、Localization、Gallery、Launcher 与 tests 的聚焦 Debug 构建已执行。基础控件、Gallery Catalog 与 LocalizationCoverage 组合 **28/28 通过、0 skip**；加入 SelectorBar、AppBar、Menu、Picker、Calendar、RichTextBox 与 AutoSuggestBox 的跨族回归 **506/506 通过、0 skip**。GroupItem 增补后的同口径组合 **33/33 通过、0 skip**（12.1510 s）。完整串行 Release 闸口前两次未通过，构建都是 0 警告 0 错误：第一次 **2070 总计 / 2068 通过 / 2 失败 / 0 跳过**，红在 GroupItem 直接内容探针被新默认头部模板干扰、以及前景属性键精确集合未登记新键；修复后聚焦 **7/7**。第二次 **2070 总计 / 2069 通过 / 1 失败 / 0 跳过**（12 m 42 s），红在既有 TabView 按钮测试把真实鼠标下的 pointer-over 画刷误当 resting；该测试已改为显式钉两态，单条连续 **3/3**，产品 TabView 样式未改。第三次完整门禁实际打印 **2070 总计 / 2070 通过 / 0 失败 / 0 跳过**（8 m 47 s），构建 0 警告 0 错误；后续 14 页 × Light/Dark/High Contrast 像素门禁为 **0 offender**，调色板 `checked=True`，三份库存检查通过，最后打印 `All Astra gates passed.`。门禁前后 13 个冻结文件的 SHA-256 全部 `OK`。
- **行为 / 读回**：覆盖 keyed content/items 基类边界、template selector、ItemsPanel、ItemContainerStyle、Label 部件/透明面/pointer focus、Frame 导航内容、Page 单层背景、ToolBar overflow 属性、StatusBar 水平条目/顶边/条目 padding、Tab 选择/indicator、未重模板类型、WrapPanel reflow、CommandBarFlyout 开闭，以及 Gallery 中英往返。GroupItem 另覆盖默认字符串头部、`IsTabStop=False`、主题翻转、本地模板覆盖、UIElement 直呈，以及父前景/字号不到达而字重到达的负向事实。默认头部测试做过删隐式样式行的 A/B：1/1 失败，按字节恢复后 1/1 通过，因此它不是一条删了产品样式仍能绿的假断言。
- **像素**：Page 原生背景无第二层模板面；ToolBar 背景 token 到达原生表面；StatusBar 背景与顶部规则到达像素；Tab selected surface 与 indicator 到达像素。GroupItem 只验证属性、视觉树与笔刷身份，离屏字形墨不构成证据。
- **宿主冒烟**：`tools/Test-AstraGallerySmoke.ps1 -Page surfaces` 实测标题 `FluentJalium Gallery`，**10.2 秒**内关闭，退出码 0，无残留 Gallery 进程；只证明页面可构造与窗口关闭，不等于 GroupItem 已完成屏幕像素验收。
- **硬件输入**：**0 条**。Label pointer 行为来自 synthetic routed mouse；没有真实鼠标、触摸、pen、键盘、IME 或混合 DPI 证据。

## 7. Known Gaps / 不声称

1. 不声称完整 WinUI parity：pinned WinUI 没有 Label、ToolBar、StatusBar、TabControl 控件声明或模板。
2. 不声称 Frame/Page 已移植 WinUI 导航 UI；Frame 只保留 Jalium direct content，Page 只接属性。
3. Label 不声称 AccessKeyManager 注册或真实 Alt+键输入完整；pointer focus 不等于键盘通路。
4. ToolBar 不声称通用模板、overflow popup 像素或 WinUI toolbar 几何。
5. StatusBarItem 不声称普通 style foreground 压过原生 `TextSecondary` resolver，也不声称自定义 item template。
6. TabControl retemplating 无效；不声称 swipe、drag/reorder、close button 或 WinUI TabControl 几何。
7. GroupItem 只适配字符串头部与 `IsTabStop=False`：没有 ControlTemplate、GroupItem 容器生成、WinUI `HeaderContent`/`ItemsControl` 或 ModernWpf `PART_Header`/`ItemsPresenter` 分组布局、嵌套组或虚拟化；父前景/字号不到达自动文本。HeaderedContentControl、Hyperlink、WrapPanel 与 CommandBarFlyout 的 no-op/substitution 决定同样不等于视觉或 API parity。
8. 不声称高对比逐键一致、触控完整、真实硬件输入或 Gallery 卡片已完成屏幕像素验收。
