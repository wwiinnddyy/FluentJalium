# Ribbon 原生族 Fluent 适配审计（R0/R1/R3 已交付，2026-11-29）

## 0. 状态与结论

- 状态：**R0 探针、R1 样式、R3 回归已交付；R2 只交付了 CommandBar 页上的一节，没有独立 `ribbon` 页**。
  已落地的东西：`spike/RibbonProbe`（六个模式）、`adaptation/s6u-ribbon-raw.txt`（原始读数）、
  `Styles/Ribbon.jalxaml`（13 个 keyed 行 + 13 个 implicit 行，已登记 Manifest）、
  `tests/FluentJalium.Tests/AstraRibbonTests.cs`（39 条）、Catalog 13 条 `native-adaptation`、
  Gallery CommandBar 页的 Ribbon 一节与中英目录。
- **外壳族仍然没有样式**，这是实测决定而不是遗漏：`Ribbon` / `RibbonTab` / `RibbonGroup` /
  `RibbonQuickAccessToolBar` / `RibbonGallery` / `RibbonGalleryCategory` / `RibbonGalleryItem` /
  `RibbonContextualTabGroup` 八个类型在 `Styles/Ribbon.jalxaml` 里**一行都没有**，
  因为它们的颜色 setter 在裸外壳上推不动任何像素（§7 F 段）。给它们发布行就是发布死行。
- 运行时权威：NuGet Jalium.UI **26.11.0**。类型导出由
  `adaptation/s0v-runtime-type-inventory-raw.txt:1022-1044` 确认；具体控件契约以 sibling pinned commit
  `c14d1a8f42ce1355ab37c60333c3729a6b9c72ab` 的 blob 为准。下列五个 Ribbon 源文件的工作树 hash
  与 pinned blob 逐字相同，因此本文行号可直接复核。
- WinUI 参考：`../microsoft-ui-xaml` @ `19e3bdc3ccf3361393d623d3a5d2667cb8f33229`。
  pinned IDL 中 `runtimeclass Ribbon` **0 命中**；WinUI 没有 Ribbon 控件或 Ribbon 主题资源。
  因此本批**不声称 WinUI Ribbon parity**，也不转录不存在的上游键表。
- ModernWpf 参考：`../ModernWpf` @ `23555a6c00623b2f80e67f20d7f1df49a1d28ad8`。
  ModernWpf 自身没有 Ribbon 样式；`samples/FluentRibbonSample` 只是宿主第三方
  **Fluent.Ribbon 11.0.2** 的 interop 样例。可借鉴“主题围绕原生/第三方 Ribbon 生效”的边界，
  不能把第三方控件模板当成 Jalium 原生 Ribbon 模板。
- Catalog 建议 parity：`native-adaptation`。理由与 Base Controls 相同：原生 Jalium 类型存在，
  本层只样式化实测可读的属性/部件；不是 WinUI 逐键转录，也不是自有类型替代。
- 总缺口与批次顺序见 `audits/gap-inventory.md`；本文件只负责 Ribbon 这一批。

## 1. 原生类型与基类

命名空间：`Jalium.UI.Controls.Ribbon`。census 的 21 个 public 具体 `Control` 类型全部
`style=False render=False paint=False templateProp=True parts=0`，即**没有默认样式、没有命名部件契约**；
但基类可能自绘，不能把 `render=False` 读成“纯模板可完全覆盖”。

| 类型 | 原生基类 | 源文件 | 初始判定 |
|---|---|---|---|
| `Ribbon` | `Selector` | `Ribbon.cs:14` | 外壳/选择宿主；先量无样式外观与 tab header 钩子 |
| `RibbonTab` | `HeaderedItemsControl` | `Ribbon.cs:437` | tab 选择由原生同步；样式先走 header/表面属性 |
| `RibbonGroup` | `HeaderedItemsControl` | `Ribbon.cs:582` | 分组宿主；`GroupSizeReductionOrder` 有 DP 但无 reduction 逻辑 |
| `RibbonButton` | `Button`（sealed） | `RibbonControls.cs:12` | 模板基类；先量是否继承 Button 隐式样式 |
| `RibbonToggleButton` | `ToggleButton` | `RibbonControls.cs:61` | 模板基类；同上 |
| `RibbonCheckBox` | `CheckBox`（sealed） | `RibbonControls.cs:922` | 模板基类；同上 |
| `RibbonTextBox` | `TextBox`（sealed） | `RibbonControls.cs:714` | TextBox 自绘风险；先量文本/边框路径 |
| `RibbonSeparator` | `Separator` | `RibbonControls.cs:944` | Separator 自绘风险；只样式化实测读到的属性 |
| `RibbonMenuButton` | `Menu` | `RibbonControls.cs:364` | Menu 自绘风险；dropdown 状态 DP 可样式化 |
| `RibbonSplitButton` | `RibbonMenuButton` + `ICommandSource` | `RibbonControls.cs:89` | command/CanExecute 与 header click 必须保留原生 |
| `RibbonComboBox` | `RibbonMenuButton` | `RibbonControls.cs:736` | gallery 选择同步原生；编辑态先量 |
| `RibbonMenuItem` | `MenuItem` | `RibbonMenuItems.cs:10` | MenuItem 自绘 ghost 风险最高；默认只颜色样式 |
| `RibbonSplitMenuItem` | `RibbonMenuItem` | `RibbonMenuItems.cs:287` | 同上 |
| `RibbonApplicationMenu` | `RibbonMenuButton` | `RibbonApplicationMenu.cs:9` | auxiliary/footer pane 是公开内容钩子 |
| `RibbonApplicationMenuItem` | `RibbonMenuItem` | `RibbonApplicationMenu.cs:106` | `Level` 由原生容器准备赋值 |
| `RibbonApplicationSplitMenuItem` | `RibbonSplitMenuItem` | `RibbonApplicationMenu.cs:141` | 同上 |
| `RibbonQuickAccessToolBar` | `ItemsControl` | `RibbonApplicationMenu.cs:177` | QAT 属性多为 CLR，不是 DP |
| `RibbonContextualTabGroup` | `Control` | `RibbonApplicationMenu.cs:198` | contextual header 钩子公开；背景可能是 CLR |
| `RibbonGallery` | `ItemsControl` | `RibbonGallery.cs:7` | 列数/过滤多为 CLR；先量滚动与溢出 |
| `RibbonGalleryCategory` | `HeaderedItemsControl` | `RibbonGallery.cs:86` | 分组 header 钩子 |
| `RibbonGalleryItem` | `ContentControl` | `RibbonGallery.cs:102` | 选择/容器路径先量 |

pinned blob：

| 文件 | blob |
|---|---|
| `src/managed/Jalium.UI.Controls/Ribbon/Ribbon.cs` | `376e7dccc91f941741b9c13ee3404950da9bbd9f` |
| `src/managed/Jalium.UI.Controls/Ribbon/RibbonApplicationMenu.cs` | `4e08859677cfc45fca54af273cbfeb3373d461b4` |
| `src/managed/Jalium.UI.Controls/Ribbon/RibbonControls.cs` | `9881bc597f1d5787cb64aea4ebed973a2520e799` |
| `src/managed/Jalium.UI.Controls/Ribbon/RibbonGallery.cs` | `865423c36b74ecbbebf8c7b7ae75f106f5fba0b2` |
| `src/managed/Jalium.UI.Controls/Ribbon/RibbonMenuItems.cs` | `037ffe2dff06e4e52b57ef3f2d308a7709576034` |

不存在：`RibbonWindow`、`RibbonControlGroup`、`RibbonTwoLineText`、`RibbonControlService`。
不造这些同名空壳。

## 2. 公开钩子与不可样式化面

### 2.1 可安全进入样式的公开 DP / 模板钩子

- `Ribbon`：`Title`、`IsMinimized`、`IsDropDownOpen`、`IsCollapsed`、`ApplicationMenu`、
  `QuickAccessToolBar`、`ShowQuickAccessToolBarOnTop`、`HelpPaneContent` / `HelpPaneContentTemplate`、
  `ContextualTabGroupsSource` / `ContextualTabGroupStyle` /
  `ContextualTabGroupHeaderTemplate`、`TabHeaderStyle` / `TabHeaderTemplate`、
  `WindowIconVisibility`，以及 `MouseOver/Pressed/Checked/FocusedBackground+BorderBrush`
  状态刷族（`Ribbon.cs:25-134`）。
- `RibbonMenuButton`：`IsDropDownOpen`、`Label`、`SmallImageSource`、`LargeImageSource`、
  `DropDownHeight`、`HasGallery`（只读）、ToolTip title/description/footer 族、
  `IsInQuickAccessToolBar`、`QuickAccessToolBarId` 与状态刷族（`RibbonControls.cs:378-479`）。
- `RibbonSplitButton`：`Command`、`CommandParameter`、`CommandTarget`、`IsCheckable`、
  `IsChecked`、`LabelPosition`。header click 只在 `e.OriginalSource == this` 时触发
  （`RibbonControls.cs:261-269`），没有命名模板部件；不得用模板重写命令路由。
- `RibbonComboBox`：`IsEditable`、`IsReadOnly`、`Text`、`StaysOpenOnEdit`、
  `SelectionBoxWidth`，以及只读 `SelectionBoxItem` / `SelectionBoxItemTemplate` /
  `SelectionBoxItemTemplateSelector` / `SelectionBoxItemStringFormat`
  （`RibbonControls.cs:858-903`）。
- `RibbonApplicationMenu`：`AuxiliaryPaneContent`、`FooterPaneContent` 及其 template/selector。
- `RibbonTab.IsSelected` 与 Ribbon 选择同步是原生行为（`Ribbon.cs:319-408,474,559-567`）。

### 2.2 plain CLR 属性：不能靠 Setter/Trigger 主题化

下列成员在源码中是普通 CLR 属性，不是 DependencyProperty；样式 setter 对它们无效，
也不能声称“可覆盖”：

- `RibbonButton` / `RibbonToggleButton` / `RibbonTextBox` / `RibbonCheckBox` 的
  `SmallImageSource`、`LargeImageSource`、`KeyTip`、ToolTip 标题/描述/脚注族
  （`RibbonControls.cs:35-55` 及同类区域）。
- `RibbonQuickAccessToolBar` 的主要属性（`RibbonApplicationMenu.cs:182-192`）。
- `RibbonGallery.MinColumnCount` / `MaxColumnCount` / `CanUserFilter`
  （`RibbonGallery.cs:48-58`）。
- `RibbonContextualTabGroup.Background`（`RibbonApplicationMenu.cs:233`）。

若未来需要主题化这些面，必须先证明运行时读取路径，再决定适配器或自有子类；
本批不反射私有字段，不造第二套属性系统。

### 2.3 自绘与 ghost 风险

五个 Ribbon 文件自身没有 `OnRender` override，也没有 `[TemplatePart]`；但基类自绘：

- `MenuItem` 自绘 header/icon/gesture，并强制 `VisualChildrenCount => 0`
  （`Menu.cs:1113-1121,1212`）。`RibbonMenuItem` / `RibbonSplitMenuItem` /
  `RibbonApplicationMenuItem` / `RibbonApplicationSplitMenuItem` 继承这条路径。
- `Menu.OnRender` 画背景与底部 chrome 线（`Menu.cs:122-158`）。
  `RibbonMenuButton` / `RibbonApplicationMenu` / `RibbonComboBox` / `RibbonSplitButton`
  继承 Menu 表面。
- `Separator.OnRender`（`Separator.cs:157`）与 `TextBox.OnRender`（`TextBox.cs:1649`）
  分别影响 `RibbonSeparator`、`RibbonTextBox`。

Menus 批已经量过：给自绘 MenuItem 再挂一个呈现其内容的模板会双重绘制（ghost）。
因此 Ribbon 菜单派生分支**默认只颜色/属性样式**；任何模板必须先有探针证明不会重复画者。
`RibbonButton` / `RibbonToggleButton` / `RibbonCheckBox` 的模板基类也不等于自动获得
Fluent 隐式样式：implicit lookup 是否精确到派生类型、是否走基类 DefaultStyleKey 链，
必须在 26.11.0 shipped binary 上量。

## 3. 落地形状（R0/R1/R3 已按此落地，R2 只落了一节；下面保留原契约文字以便对照）

### 3.1 探针批 R0

先写 `spike/RibbonProbe` 或等价测试探针，输出原始读数到 `docs/astra/adaptation/`：

1. 21 个类型无样式挂载的外观：背景、边框、tab header、group header、QAT、application menu。
2. `RibbonButton` / `RibbonToggleButton` / `RibbonCheckBox` 是否继承现有 Button/ToggleButton/CheckBox
   隐式样式；若不继承，记录 DefaultStyleKey 链读数。
3. `RibbonMenuItem` / `RibbonMenuButton` 自绘表面与 ghost A/B：颜色样式 vs 内容模板。
4. `RibbonTextBox` / `RibbonSeparator` 的自绘边界与可样式属性。
5. dropdown/popup chrome 归属：外壳尺寸/圆角/阴影是否框架所有，本层能拿到哪些内缩与色。
6. `GroupSizeReductionOrder` 无逻辑、KeyTip 无服务、CLR 属性不可 setter 的缺席断言。
7. HighContrast 下状态刷 DP 与原生自绘墨的分离读数。

R0 不发布产品样式；它决定哪些类型进隐式、哪些只 keyed、哪些明确不做。

### 3.2 样式批 R1

按 R0 读数落地：

- 新增 `Styles/Ribbon.jalxaml`，登记 `Themes/Manifest.txt`。
- 采用现有约定：keyed `DefaultRibbon*Style` + 无键 implicit `BasedOn`。
- 对模板基类且实测安全的类型，才设 `Template`；对自绘菜单/文本/分隔分支，只设颜色、
  状态刷 DP、字体、间距与公开内容钩子。
- 不新增不存在的 WinUI 键名。若需要公开覆盖表面，只发布**被模板/原生 DP 实际消费**的
  Astra-native 行，并在 `keys.md` 与消费闸口里逐名可查。
- 不引入第二条 items/menu/popup 管线；tab 选择、command、CanExecute、dropdown 开闭、
  application menu Level、gallery 选择同步保留原生。
- 不无条件重模板，不反射私有框架字段，不做每窗口资源修复循环。

### 3.3 Gallery 与本地化批 R2

- Gallery 增加 Ribbon 示例页或独立 section；建议新页 `ribbon`，避免把大外壳塞进 CommandBar 页。
- 若新增页，`Catalog.json` 增加对应 `native-adaptation` 条目，evidence 指向本审计、
  R0 原始输出、`AstraRibbonTests` 与像素/行为证据文件。
- 页面文案进入 `GalleryText.cs` 中英目录；未注册字符串必须被
  `LocalizationCoverageTests` 拦下。
- 页面像素闸从 13 页扩到 14 页时，同步更新 `Test-AstraGates.ps1` 描述与 ROADMAP 读数；
  不悄悄改腿数。
- Gallery smoke 只证明构造、挂载、关闭与进程清理，不证明视觉 parity。

### 3.4 回归批 R3

至少覆盖：

- 类型/基类/DefaultStyleKey 链读回；keyed 与 implicit 样式到达目标类型。
- 状态刷 DP 在 Light/Dark/HC 的实例与颜色；CLR 属性不可 setter 的阴性对照。
- Ribbon tab 选择同步、`IsMinimized` / `IsCollapsed` 事件、SplitButton command/CanExecute、
  ComboBox gallery 选择同步、ApplicationMenu Level。
- 自绘分支无 ghost：颜色样式改变表面，不新增第二画者。
- 资源消费闸口：新发布的每一行都有消费者；未发布名不得泄漏。
- Catalog / Localization / ThemeManager 组合回归。
- 像素：只声称探针证明可达的表面；字形墨不可达时按 #50 写 Known Gap，不用相邻读数冒充。
- 硬件输入：真实鼠标/触摸/笔/键盘单独记录；合成 routed input 不替代硬件证据。

## 4. 验收闸口

本批完成必须串行通过：

1. `dotnet build FluentJalium.slnx -c Release --no-restore --maxcpucount:1`：0 warning / 0 error。
2. `AstraRibbonTests` 聚焦回归全绿，并记录用例数。
3. 完整 `Test-AstraGates.ps1 -Configuration Release`：全量测试、页面像素、调色板漂移、
   `keys.md` / `known-gaps.md` / `control-vacuum.md` 三份 `-Check`。
4. Gallery Ribbon 页 smoke 正常关闭且无残留进程。
5. 生成库存重跑并提交；手写审计不得改生成段。
6. 四类证据分开写：构建 / 行为 / 视觉像素 / 硬件输入。任何一类缺失都写 Known Gap。

## 5. 不声称

- 不声称 WinUI Ribbon parity：pinned WinUI 没有 Ribbon。
- 不声称 Fluent.Ribbon 第三方模板已移植；ModernWpf sample 只是 interop precedent。
- 不声称 KeyTip 渲染/服务存在；源码未找到 KeyTip service。
- 不声称 group size reduction 已实现；`GroupSizeReductionOrder` DP 存在但逻辑缺席。
- 不声称 QAT/gallery/contextual 的 CLR 属性可主题化。
- 不声称 dropdown/popup 外壳几何归本层；框架外壳尺寸/阴影/圆角先量归属。
- 不声称自绘菜单分支可完全重模板；ghost 探针未过之前只颜色样式。
- 不声称 HighContrast 状态格已逐条移植；HC 映射与状态刷读数分开。
- 不声称真实硬件输入、IME、触摸拖拽或 pen 路径。

## 6. Known Gaps

- Known Gap: 外壳族八个类型（Ribbon / RibbonTab / RibbonGroup / RibbonQuickAccessToolBar / RibbonGallery / RibbonGalleryCategory / RibbonGalleryItem / RibbonContextualTabGroup）没有样式行，因为它们的颜色 setter 在裸外壳上推不动像素；Gallery 也不展示它们。
- Known Gap: 给外壳挂 ItemsPresenter 模板能生成原生容器并保持选择同步、Background 也能铺满，标题 TextBlock 也确实排出了正确文字/尺寸/深色前景；但捕获里深色墨为 0，而这是 #50（字形墨在本基座两条捕获通路都到不了），**不是模板缺陷**。第一版审计把这条归因给模板，已按 `spike/RibbonProbe` headertext 模式改正。
- Known Gap: 外壳不发布模板的真正理由是**结构**而不是像素：`Ribbon : Selector` 的原生管线把所有 tab 的内容一起摆出来（裸外壳树里两个 tab 的 group 都在），没有"只显示选中 tab 内容 + 横向 header 条"的逻辑；`IsMinimized` 置真高度不变，`TabHeaderLeft/Right` 是只读 DP 且无人计算。要做成真正的 Ribbon 外壳等于自有类型重写宿主，不在本批范围。
- Known Gap: WinUI 无 Ribbon，故没有上游键表可逐字转录；所有视觉目标只能来自 Fluent token 与实测原生表面。
- Known Gap: `RibbonMenuItem` 族的 ControlTemplate 存而不用（0 视觉子元素、0 绘制像素），所以只有颜色样式；这不是 ghost，是死路。
- Known Gap: `RibbonComboBox` 的基类是 `RibbonMenuButton : Menu`，实测拿到的是 Menu 的 LayoutRoot 而不是 ComboBox 的 PART_MainBorder/PART_Popup；可编辑组合框外观、选择呈现器与下拉覆盖层均未声称。
- Known Gap: `RibbonButton.Label` 是 DP 但继承来的 Button 模板呈现的是 Content，Label 没有自己的视觉通路。
- Known Gap: KeyTip 服务缺席（程序集里含 KeyTip 的类型为 0），`KeyTip` 属性即使存在也不声称渲染。
- Known Gap: `GroupSizeReductionOrder` 只有两个访问器、没有 reduction 逻辑，不声称自适应 group 缩小。
- Known Gap: QAT、gallery 列数/过滤、contextual background、RibbonToggleButton/RibbonTextBox/RibbonCheckBox 的 Label 等 plain CLR 属性不可 setter/trigger 主题化。
- Known Gap: `RibbonContextualTabGroup` 声明 `new IsVisibleProperty` 却注册成 "IsGroupVisible"，CLR `new IsVisible` 转发到 IsGroupVisible——它用一个非可见性成员遮蔽了 UIElement.IsVisible，名为 IsVisible 的 setter 在这里不是可见性。
- Known Gap: `Ribbon.ContextualTabGroups` 在 26.11.0 不存在，只有 `ContextualTabGroupsSource`；旧审计里那一列已按实测改正。
- Known Gap: `RibbonMenuButton` 没有 CheckedBackground DP（RibbonSplitButton 与 RibbonMenuItem 有）。
- Known Gap: dropdown/popup chrome、阴影、圆角与溢出几何归属未量；本层不声称外壳 parity。
- Known Gap: `IsMinimized` 置真后外壳高度不变（260），没有折叠逻辑可样式化。
- Known Gap: 字形墨与自绘文本捕获受 #50 限制；像素证据只覆盖探针证明可达的表面。
- Known Gap: HighContrast、真实硬件输入、触摸/笔/IME 均未验证；R3 用的是合成路由与构造期读数。
- Known Gap: R2 没有独立 `ribbon` 页，只有 CommandBar 页上的一节；像素闸腿数因此仍是 14 页 × 3 变体，没有为 Ribbon 增腿。

## 7. R0 实测读数（2026-11-29，spike/RibbonProbe，原始输出 `adaptation/s6u-ribbon-raw.txt`）

命令：`RibbonProbe.exe census | absence | all | levers | template | shelltemplate`（Release，26.11.0 shipped binary）。

### A/B 普查与缺席

- 21 个类型全部导出，`parts=[]`、`ownRender=False`，基类链与 §1 的表一致。
- `RibbonWindow` / `RibbonControlGroup` / `RibbonTwoLineText` / `RibbonControlService` / `KeyTipService` / `RibbonKeyTipService` 全部 absent；程序集里含 "KeyTip" 的类型数为 **0**。
- `RibbonTab` 上含 "Reduc" 的方法只有 `get_GroupSizeReductionOrder` / `set_GroupSizeReductionOrder`。
- `ContextualTabGroupsProperty` **不存在**，`ContextualTabGroupsSourceProperty` 存在。
- DP/CLR 判定必须按**声明该属性的那个类型**找 `*Property` 字段：用 `FlattenHierarchy` 会把基类的
  `Control.BackgroundProperty` 当成 `RibbonContextualTabGroup.Background` 的 DP，第一版探针就是这么误报的。
  改正后 `Background=CLR`、`IsGroupVisible=CLR`、`RibbonGallery.MinColumnCount/MaxColumnCount/CanUserFilter=CLR`、
  `RibbonToggleButton.Label=CLR`（而 `RibbonButton.Label=DP`）。

### C 菜单派生支的 ghost A/B

| 样式 | Template | 视觉子元素 | 绘制像素 |
|---|---|---|---|
| 裸 | False | 0 | 0 |
| 只颜色 | False | 0 | **6400**（全部 #202020） |
| 内容模板 | **True** | **0** | **0** |

结论：模板被存下来但从不实例化。**不是双重绘制，是根本不通**。所以菜单派生支只发布颜色行。

### D/G 隐式样式到达

21 个类型的 `Style` 属性全读 null（这个运行时的隐式样式不经过 `FrameworkElement.Style` 报告），
但其中 8 个 `Template` 非 null。G 段把派生类型与它的素基类并排量，部件名逐字相同：

| 派生类型 | 建出来的树 |
|---|---|
| RibbonButton / RibbonToggleButton | `Grid(Border#Surface(ContentPresenter))`，与 Button / ToggleButton 同 |
| RibbonCheckBox | `Grid#CheckRoot(Border#CheckSurface(...), ContentPresenter#CheckLabel(TextBlock))`，与 CheckBox 同 |
| RibbonTextBox | `Grid(Border#OuterBorder(Grid#PART_ContentHost), Border#BottomEdge)`，与 TextBox 同 |
| RibbonMenuButton | `Border#LayoutRoot(ItemsPresenter(StackPanel))`，与 Menu 同 |
| **RibbonComboBox** | **`Border#LayoutRoot(ItemsPresenter(StackPanel))`**，而素 ComboBox 是 `Grid(Border#HighlightBackground, Border#PART_MainBorder, ContentPresenter#PART_SelectionPresenter, TextBox#PART_EditableTextBox, Border#DropDownOverlay, Grid#PART_DropDownArea, Popup#PART_Popup)` |

`Border#Surface` 是 Astra 自己的部件（`Styles/Common.jalxaml:30`），所以到达的是 Astra 的行，不是框架默认。

### F 颜色杠杆（裸外壳，820×260，基线 19 色 / 10503 绘制像素）

| 杠杆 | 动不动 |
|---|---|
| ribbon.Foreground / Background / FontSize | **不动** |
| tab.Foreground / Background | **不动** |
| group.Background / Foreground | **不动** |
| button.Foreground | **不动** |
| button.Background | 动（#F3F3F3 1852 px） |
| textbox.Foreground | 动（#FEFEFE 1856 px） |
| separator.Background | 动（#1483D7 1640 px） |
| **separator.StrokeBrush** | 动，**精确落色 #0078D4 1640 px** |
| separator.StrokeThickness=4 | 动（绘制像素 10503 → 12963） |
| menuButton.Foreground / menuItem.Foreground | **不动** |
| menuItem.Background | 动（#F3F3F3 2277 px，绘制 10503 → 12780） |

### H 外壳模板

给 Ribbon / RibbonTab / RibbonGroup 挂 `ItemsPresenter` 模板后：容器照常生成
（`Ribbon(Border#ProbeShellRoot(ItemsPresenter(StackPanel(RibbonTab(Border#ProbeTabRoot(DockPanel(ContentPresenter(TextBlock), ItemsPresenter(StackPanel(RibbonGroup…)))))))))`），
选择双向同步仍然成立，Background 铺满 205364 px 且 accent 杠杆能把它换成 #0078D4。
全部 14 个颜色都是浅灰，深色墨像素 = 0。

### I 那 0 深色像素是谁的账（headertext 模式，改正 H 的归因）

三个变体（`ContentPresenter ContentSource=Header` / 直接 `TextBlock Text={TemplateBinding Header}` /
`ContentPresenter` 加 `TextElement.Foreground`）读数**完全一样**：

| 变体 | TextBlock 文字 | 尺寸 | 前景 | 深色像素 |
|---|---|---|---|---|
| Presenter | `Home` | 42.79×19.78 | `#FFE40000` | **0** |
| TextBlock | `Home` | 392×19.78 | `#FFE40000` | **0** |
| Attached | `Home` | 42.79×19.78 | `#FFE40000` | **0** |

文字排出来了、尺寸对、前景是深色、`IsVisible=True`，捕获却一个深色像素都没有。
这就是 **#50**：字形墨在本基座两条捕获通路都到不了，仓库里也没有屏幕抓取通路可换。
所以 H 段那句"文字通路未证"是**归因错了**——不是模板把文字弄丢了，是量不到。

外壳不发布模板的理由因此改成结构性的那一条（见 §6）：原生 `Ribbon : Selector` 把两个 tab 的内容
一起摆出来，没有横向 header 条与"只显示选中 tab 内容"的逻辑，`IsMinimized` 不改高度，
`TabHeaderLeft/Right` 只读且无人计算。补齐它等于自有类型重写宿主，不属于本批。