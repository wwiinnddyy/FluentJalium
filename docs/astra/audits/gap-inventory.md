# Astra 完整缺口与落地批次清单（2026-11-25）

<!-- 手写的横向清点，不是生成物，也不在闸口里。每个数都写清是哪一天算的、用什么命令当场重算。
     读数日期 2026-11-25，树 `3c0490a` + 未提交工作树。运行时权威 NuGet Jalium.UI 26.11.0；上游权威
     microsoft-ui-xaml @`19e3bdc3c`——参考仓只读不改。§3/§4 的键差集与动效原始测量保留历史读数，
     未冒充本批重量。Ribbon 已从“范围外素外观”提升为计划批，落地契约见 `audits/ribbon.md`。 -->

这份文档把散在 `audits/*.md`、`adaptation/*.md` 与 `ROADMAP.md` 里的“还差什么”排成一张可执行清单。
它**不新增任何主张**：某个控件的某一行能不能上屏、某个状态有没有驱动器，判据一律在那些文件里；
这里只给指针与批次顺序。三条生成物（`audits/keys.md`、`audits/known-gaps.md`、
`adaptation/05-native-control-vacuum.md`）仍然是权威，本文件与它们冲突时以它们为准。

## 1. 当前读数与重算命令

| 量 | 读数 | 怎么重算 |
|---|---|---|
| Gallery / Catalog | **14 页 / 87 控件**：52 audited / 23 own-type / 4 no-upstream-control / 8 native-adaptation / 0 ported | `node -e "const fs=require('fs');const c=JSON.parse(fs.readFileSync('samples/FluentJalium.Gallery/Catalog.json','utf8').replace(/^\uFEFF/,''));const t={};for(const e of c.controls)t[e.parity]=(t[e.parity]||0)+1;console.log(c.pages.length,c.controls.length,t)"` |
| 控件真空 | 原生 163 类型 / ModernWpf 范围 84 名 / 可走样式层 56 / 已上隐式样式 42 / **真空且无替身 10** / 已有替身 4 / 需自有类型快照 28 / 范围外未样式 90 | `powershell -File tools/Report-Control-Vacuum.ps1 -Check` |
| 我们的键 | `audits/keys.md` **1453** canonical 行 / 89 份字典（368 调色板、859 令牌、226 样式），另有 101 条高对比映射；SHA-256 `231af6dd6f162fbe012a0385795d74b9b710f97f56d937d36915751b37e050b3` | `powershell -File tools/Report-AstraResourceKeys.ps1 -Check` |
| 缺口标记库存 | `audits/known-gaps.md` 的 canonical-lines / sections / documents / sha256 以生成尾部为准；本文件新增缺口标记后必须重跑生成器 | `powershell -File tools/Report-AstraKnownGaps.ps1 -Check` |
| 上游主题键（历史） | 2026-09-25：`controls/dev/**/*_themeresources.xaml` 共 **2903** 个 `x:Key` 名；当时我们发布 1063 个名字；**重合 798，未转录 2105**。本批未重跑差集 | `bash spike/GapInventory/keys-diff.sh`（旧读数存 `spike/GapInventory/keys-diff-raw.txt`） |

完整串行 Release 首轮读数：构建 0 warning / 0 error；全量测试 **2003 通过 / 4 失败 / 2007 总计**。
四个失败中三个已修（重复 `InvalidateVisual`、NavigationView 死键、foreground TemplateBinding 计数）；
剩余一个是原生 Label 的 `TextSecondary` 探针恢复后实例不一致，聚焦回归 **150/151**。
在探针修复并重跑完整门禁前，不得把首轮失败后的局部绿写成当前完整验收。

## 2. 差什么控件

### 2.1 本批已交付的自有类型与薄叶

下列控件已有产品实现、主题清单、Gallery 接入与行为回归；“已交付”不等于完整 WinUI API/视觉/硬件 parity，
剩余能力在 §2.5 与各自审计里：

- 列表/布局基座：`FluentLayoutPanel`、`FluentStackLayout`、`FluentUniformGridLayout`、`FluentFlowLayout`、
  `FluentItemsRepeater`、`FluentItemContainer`、`FluentItemsView`、`FluentPagerControl`。
- 导航/外壳：`FluentSplitView`、`FluentTwoPaneView`、`FluentAnnotatedScrollBar`。
- 弹层/菜单薄叶：`FluentFlyout`、`FluentRadioMenuItem`、`FluentRadioMenuFlyoutItem`。
- 导航别名：`NavigationBackButtonNormalStyle` / `NavigationBackButtonSmallStyle` 是 keyed Button 样式，
  不是独立控件类型；`FluentNavigationView` 本身仍不组合返回按钮实例。

### 2.2 原生有类型、仍无隐式样式（10）

`Report-Control-Vacuum.ps1` A 段当前 10 行。它们不等于“补样式就能解决”：

| 分类 | 名单 | 当前判定 |
|---|---|---|
| 已有 keyed opt-in 样式 | `ContentControl`、`ItemsControl` | 不挂隐式样式；前者保留 direct-content，后者提供显式 `Border > ItemsPresenter` 模板，避免污染内部 items host |
| 实测模板/样式不足以改变外观 | `HeaderedContentControl`、`GroupItem`、`Thumb` | 见 `audits/base-controls.md`；不靠假模板充数 |
| 窗口/外壳素外观 | `NavigationWindow`、`TitleBar`、`UserControl`、`Window` | 保留原生外壳；TitleBar 只承接框架公开钩子，不声称完整 WinUI 标题栏 |
| 原生网格附件 | `ResizeGrip` | 与 Thumb 同族，保留输入职责；未补隐式外观 |

`ScrollBar` 在真空清单里被 `FluentAnnotatedScrollBar` 顶替，但**这不是通用 ScrollBar 的完整替身**：
拇指宽度动画、滚动条状态格与覆盖式滚动仍见 `audits/scrollbar.md` 与 §5.3。

### 2.3 明确不造同名类型 / 名称替代

| 名字 | 决定 | 判据 |
|---|---|---|
| `SplitMenuFlyoutItem` | 不造同名空壳；主项/子项两行替代 | `audits/menu-flyout.md` §6 |
| `MenuScroller` / `MenuScrollViewer` | 不造同名空壳；复用原生菜单滚动 | `audits/menu-flyout.md` §6 |
| `AutoSuggestBox` | 当前是 `AutoCompleteBox` 适配；查询事件、Header/QueryIcon 等成为实测需求后再起自有子类 | `audits/autosuggestbox.md` |
| `GridView` | 原生是 WPF `ViewBase`，不是 WinUI 列表控件；不能按同名样式冒充 | `audits/base-controls.md`、§F 复测 |
| `Card` / `CardAction` / `CardGroup` / `CardElement` | 已判定不起自有类型 | ROADMAP 阶段 4/5 决定 |
| `Hyperlink` / `WrapPanel` / `Page` | 原生类型存在但职责不同：Span / 无模板面板 / 已有属性样式；不假模板 | `audits/base-controls.md` |

### 2.4 Ribbon：R0/R1/R3 已交付，外壳族按实测留在范围外

`adaptation/05` E 段仍把 Ribbon 全族列在“Jalium 独有、ModernWpf 范围不覆盖”的名字里，
因为生成器按 ModernWpf 文件/目录名锚定范围。**产品决定已改变**：Ribbon 的 13 个可样式化类型已落地，
外壳族八个类型则按实测留在范围外。

- 落地契约与实测读数：`audits/ribbon.md` §0/§6/§7，原始输出 `adaptation/s6u-ribbon-raw.txt`，探针 `spike/RibbonProbe`。
- 已交付：`Styles/Ribbon.jalxaml`（13 keyed + 13 implicit，Manifest 已登记）、
  `AstraRibbonTests`（39 条）、Catalog 13 条 `native-adaptation`、Gallery CommandBar 页的 Ribbon 一节与中英目录。
- 原生事实：21 个 public 具体 Ribbon 类型在 26.11.0 导出；无默认 Ribbon 样式；
  WinUI pinned commit 无 Ribbon 声明；ModernWpf 自身无 Ribbon 样式，只有第三方 Fluent.Ribbon interop 样例。
- 实测改掉的三条假设：①菜单派生支的模板**存而不用**（0 视觉子元素 / 0 绘制像素），不是 ghost 而是死路；
  ②`RibbonButton`/`RibbonToggleButton`/`RibbonCheckBox`/`RibbonTextBox`/`RibbonMenuButton` **确实继承** Astra 基类隐式行，
  部件名逐字相同；③`RibbonComboBox` 拿到的是 **Menu** 的 LayoutRoot，不是 ComboBox 的模板。
- 外壳族不发布行的判据：裸外壳上 ribbon/tab/group 的 Foreground、Background、FontSize 与 button/menuItem 的
  Foreground **推不动任何像素**；挂 ItemsPresenter 模板后容器与选择同步都通、Background 也铺满，
  但深色墨像素为 0，文字通路未证。
- Catalog parity：`native-adaptation`，不是 `audited`，也不是 `own-type`。
- 仍开：独立 `ribbon` 页（现在只有 CommandBar 页上一节，像素闸未增腿）、外壳模板的文字通路、
  popup chrome 归属、HighContrast 与真实硬件输入。

### 2.5 已交付控件里仍开着的控制能力

| 控件/族 | 仍缺什么 | 判据 |
|---|---|---|
| `FluentItemsRepeater` / `FluentItemsView` | 非虚拟化；没有 cache/recycle/虚拟化承诺；ItemsView 选择是基础行为，不是完整 WinUI API | `audits/items-repeater.md`、`audits/itemsview.md` |
| `FluentNavigationView` | top mode、header/separator/settings、返回按钮实例；条目 checked 态不存在 | `audits/navigation.md` §2/§6/§12 |
| 通用 `ScrollBar` | 拇指 8↔12 动画、完整状态格、覆盖式滚动；AnnotatedScrollBar 不替代这些 | `audits/scrollbar.md` |
| `FluentSplitView` / `FluentTwoPaneView` | 基础显示模式/阈值已有；视觉像素、真实硬件输入、完整 WinUI 状态动画未声明 | `audits/splitview.md`、`audits/twopaneview.md` |
| `FluentAnnotatedScrollBar` | 非虚拟化标注基础已有；完整滚动虚拟化/硬件输入/像素 parity 未声明 | `audits/annotated-scrollbar.md` |
| `FluentPagerControl` | 四种显示模式与页码跳转已有；完整视觉/硬件输入未声明 | `audits/pager-control.md` |
| `FluentFlyout` / radio 菜单叶 | 原生 `Hide()` 一次 Closing 两次 Closed 的限制保留；radio mark 仍是 check glyph，不是 WinUI radio dot | `audits/menu-flyout.md` §6 |
| `CommandBar` / `SplitButton` / DataGrid / TabView | 开放态/溢出、FlyoutOpen/TouchPressed/Checked、十七格状态矩阵、禁用格预测等仍开 | §3.2 |

### 2.6 范围之外、会露框架素外观的其余名字

除 Ribbon 已提升为计划批外，Jalium 独有、ModernWpf 名单里没有的其余类型仍不做 Fluent 还原：
图表全族（`BarChart`/`PieChart`/`Sparkline`/…）、`Markdown`/`FlowDocument`/`JsonTreeViewer`/
`Terminal`/`HexEditor`/`QRCode`/`MapView`，以及 `SwipeControl`、`RangeSlider` 等。
本层规矩仍是：Gallery 里出现任何一个都必须显式标“未样式化”（`adaptation/05` E 段）。
若未来要把其中某族提升为计划批，必须像 Ribbon 一样先写落地审计、探针与验收闸口。

## 3. 差什么样式

### 3.1 历史键差集（不是当前发布数）

本节保留 2026-09-25 的测量，用于解释未转录行的构成。当前发布数以 `audits/keys.md` 1453 行为准。

按行类型看那 2105 个未转录的上游名（同一名字在两份文件里有两种行类型时会重复入桶，桶和 2187 > 2105）：

| 上游行类型 | 上游条数 | 我们没发 | 为什么 |
|---|---|---|---|
| `StaticResource` 别名 | 1520 | **913** | 绝大多数属未排到控件族；已排到的族按“没有 DP 就没有格子”逐条给过理由不发 |
| `SolidColorBrush` | 499 | 462 | 同上，另含 elevation 渐变那一族（本层改实底并有标注） |
| `Style` | 178 | **120** | 见 §3.3 |
| `Thickness` | 334 | 230 | 能发但没消费点的一律不发（闸口判红死键）；其余属未排到族 |
| `x:Double` | 285 | **283** | **运行时载不动**：`x:Double` 行让整份字典解析失败，`sys:Double` 读回恒 0 |
| `x:String` | 48 | 47 | 时长/曲线串：本运行时没有 Storyboard 吃它（§4） |
| `AcrylicBrush` | 44 | 43 | **运行时没有 `AcrylicBrush` 类型** |
| `Color` / `FontWeight` / `ControlTemplate` / `x:Boolean` / 对齐枚举 | 31/13/13/7/10 | 31/13/13/7/10 | 多为模板内联件与未排到族的资源 |
| `CornerRadius` | 25 | 13 | 含 `CornerRadiusFilterConverter` 一族（本层靠模板里手写四角） |

未转录名里含 acrylic/reveal/smoke/mica 的共 **284** 条；按控件族最多的是
`AppBar` 135、`Calendar` 104、`NavigationView` 76、`ListView` 69、`ToggleSwitch` 62、`Menu` 58、
`GridView` 52、`DatePicker` 47、`TitleBar` 46、`ToggleButton` 45、`TimePicker` 43、`CommandBarFlyout` 42、
`Slider` 41、`TabView` 37。

### 3.2 已覆盖控件里欠着的状态格

| 缺口 | 判据在哪 |
|---|---|
| `CommandBar` 开放态/溢出整条（7 行按住不发） | `audits/app-bar.md:84-86` |
| `SplitButton` 的 `FlyoutOpen`/`TouchPressed` + 九条 Checked | `audits/splitbutton.md` 缺口 1 |
| 菜单族 11 行撤回（框架自绘只读运行时自己那张调色板）、子菜单进程内开不出 | `audits/menu-flyout.md:141` |
| DataGrid 的十七格状态矩阵、行头四枚 gripper | `audits/datagrid.md` §5 |
| `TabView.jalxaml:38` 那行禁用格（载体只在溢出时实现，至今是预测不是读数） | `audits/foreground.md` 7.6 |
| 逐控件高对比视觉态：只有 101 键映射，一条 HC 状态格都没移植 | `adaptation/04` |
| 间距/度量逐控件量化：只有 InfoBar、Menu 条目、命令栏条目、`ComboBoxItem`、`Slider` 五处对过数 | ROADMAP 不声称清单 |

### 3.3 命名 Style 历史差集

上游 178 条命名 Style，当时同名只发 58 条。没发的 120 条里最要紧的三簇
（完整名单在 `spike/GapInventory/keys-diff-raw.txt`）：

1. **Reveal hover 整族 26 条**：运行时没有 `RevealBrush` 类型，不是“忘了抄”，是通路不存在。
2. **NavigationView 条目呈现样式 11 条**：顶栏模式整条没有；左栏 presenter 与 reveal focus 未移植。
3. **`Default*Style` 一族**：含 `DefaultSplitViewStyle`、`DefaultFlyoutPresenterStyle`、
   `DefaultRadioMenuFlyoutItemStyle`、`DefaultAutoSuggestBoxStyle`、`SplitButtonCommandBarStyle`、
   `InfoBarCloseButtonStyle`、`ExpanderHeaderDownStyle`/`UpStyle`、`ItemContainerSelectionCheckboxStyle` 等。
   其中部分已随本批自有类型/薄叶落地，剩余以当前 `keys.md` 与各族审计为准。

## 4. 差什么动画与材质

### 4.1 机制级限制（历史测量，26.11.0 新批继续验证但未重跑整张键表）

| 机制 | 读数 | 后果 |
|---|---|---|
| 没有 `VisualStateManager` 通路 | 标记里写 `VisualStateManager.VisualStateGroups` 两种写法都抛 | 上游 VSM 里所有 Storyboard 一条都搬不过来 |
| 变换不参与动画时钟 | 静态 `RotateTransform` 生效，同一 Angle 挂 Forever 的 DoubleAnimation 三采样点仍是 0；markup Storyboard 水合为 0 子元素 | 要动只能帧循环直写属性；本层只有 NavigationIndicatorAnimator 与 ProgressRingAnimator 两台 |
| 数值/时长行载不动 | `x:Double` 整份字典失败、`sys:Double`/`sys:TimeSpan` 恒默认值 | 上游 13 条时长键只转录 3 条 `<Duration>`；模板侧过渡全吃这 3 个键 |

没有 `KeySpline` 可放（`TransitionTimingFunction` 是枚举），上游 `ControlFastOutSlowInKeySpline` 永远只是枚举近似。

### 4.2 具体缺哪些动效

| 上游有的 | 我们现在的 | 判据 |
|---|---|---|
| `AnimatedIcon` + VisualSource 全族 | 全族没有；折角用 Path + 固定角度 | `audits/button.md`、`audits/checkbox-radiobutton.md`、`audits/expander.md` |
| ProgressBar 两段不定指示器滑移 | 不定进度是静图，无 `TemplateSettings` 可转录 | `audits/progress-bar.md` |
| ScrollBar 拇指 8↔12 与 0.167 s 关键帧 | 部件宽度与动画都拿不到 | `audits/scrollbar.md` |
| Slider 拇指挤压 ScaleX/Y | 改成 Width/Height 近似，没有过程证据 | `audits/slider.md` |
| `ThemeShadow` | 运行时没有 `ThemeShadow` | `audits/teachingtip.md`、`audits/numberbox.md` |
| 真指针 hover/press 时长与换色过程 | 只在一次性探针里过，不进常跑闸口；触摸与笔从未真机验证 | ROADMAP #13/#73 |
| `ReduceMotion` 覆盖 | 只管下一次过渡；ProgressRing 自转按上游证据故意不受门 | `audits/motion.md` |

### 4.3 材质工作流

`src/FluentJalium` 里 `BackdropEffect`/`AcrylicEffect`/`MicaEffect`/`DropShadowEffect` 命中数是 **0**；
`SystemBackdrop` 只出现在 Gallery 窗口的 `SystemBackdrop="None"`。窗口级背衬是真的
（`WindowBackdropType` 五档，Settings 页有开关），元素级材质没有类型可用。
C1 层语义映射表、C2 背衬可调参数、C3 elevation 真渐变三条都未结；
现在除 `TabViewSelectedItemBorderBrush` 一处手写渐变外全是实底替代。

### 4.4 从未进账的动画/机制名字

下列名字在 `docs/astra/**` 与 `src/FluentJalium/**` 里的命中数是 0 或 1，也就是说连“做不到”都没写过：
`ContentThemeTransition`、`AdditionRemoveThemeTransition`、`RepositionThemeTransition`、
`EntranceThemeTransition`、`PopupThemeTransition`、`ConnectedAnimation`、`MotionController`、
`ParallaxView`、`PullToRefresh`/`RefreshContainer`、`InkToolbar`。
`UniformGridLayout`/`FlowLayout` 已随本批布局基座交付，不再属于缺席名单。
`known-gaps.md` 自己写明“这份计数是坦率的地板、不是完备性证明”。

## 5. 差什么布局与外壳

### 5.1 布局基座现状

26.11.0 原生仍缺 `LayoutPanel`、`StackLayout`、`UniformGridLayout`、`FlowLayout`、
`ItemsRepeater`、`ItemsView`、`ItemContainer`、`PagerControl`、`SplitView`、`TwoPaneView`、
`AnnotatedScrollBar`；本批已用 Astra 自有类型补齐**非虚拟化基础层**。
仍不发布 cache、recycle 或虚拟化承诺。`WrapPanel` 有原生类型，但它是无模板职责的布局面板；
`GridView` 是 WPF `ViewBase`，不能当 WinUI 列表控件。

### 5.2 度量不能随主题走

`x:Double` 与 `sys:Double` 的限制意味着上游分主题切换的度量一律只能写成字面量：
切主题不会重排任何东西，283 条 `x:Double` 上游行因此永远发不出去。
`Metrics.jalxaml` 顶上记着这条规矩的来历。

### 5.3 已经量到、还开着的布局级缺陷

| 缺陷 | 现状 | 判据 |
|---|---|---|
| `DataGridRow` 不能换模板 | 行保留框架模板，只有宿主/单元格/两种表头四份样式发得出 | `audits/datagrid.md` |
| `ScrollViewer` 在 Auto 下只在右侧扣走 12 DIP 布局宽度 | 已按 Auto → Hidden 在四处落点改掉；代价是可见滚动条没有了 | ROADMAP 不声称清单 |
| 圆角绝对尺寸测不准 | 弧长比半径×1.75 短同一个系数、系数未解释；只声称比值不声称绝对值 | ROADMAP 不声称清单 |
| 弹层偏移（right-gap）一族 | 弹层外壳尺寸与那层 Border 归框架，本层只拿到内缩与色 | `audits/right-gap.md` §5 |
| 评分子格填充色到达像素仍无断言 | #98 已修几何；填充穿继承色那一幕机制未定 | `audits/rating-control.md` §13/§14 |
| 标题栏与窗口外壳 | 返回键、窗格键、Subtitle、中央自定义内容、ExtendsContentIntoTitleBar 无公开面 | `audits/window-shell.md` |

## 6. 落地批次队列（建议顺序，未批准不自动实施）

| 优先级 | 批次 | 要做什么 | 落地文档 | 当前状态 |
|---|---|---|---|---|
| P0 | 当前树验收收口 | 修 Label `TextSecondary` 探针恢复；重跑完整 Release、39 腿像素、调色板与三份库存；回写 ROADMAP | `ROADMAP.md` 当前树收口节、本文件 §1 | 进行中；首轮 2003/2007，聚焦 150/151 |
| P1 | **Ribbon 原生族 Fluent 适配** | R0 探针 → R1 样式 → R2 Gallery/本地化 → R3 回归；菜单派生分支先防 ghost，CLR 属性不假装可样式 | `audits/ribbon.md` §7、`adaptation/s6u-ribbon-raw.txt`、`Styles/Ribbon.jalxaml`、`AstraRibbonTests` | R0/R1/R3 已交付（39 条）；R2 只有 CommandBar 页一节，外壳族按实测不做 |
| P2 | NavigationView / ScrollBar / 窗口外壳 | top mode、header/separator/settings、返回按钮实例要么实现要么明确不做；通用 ScrollBar 拇指动画；窗口外壳公开面 | 更新 `audits/navigation.md`、`audits/scrollbar.md`、`audits/window-shell.md` | 缺口已登记，未排实施 |
| P3 | 列表/分页/分屏 parity 补强 | ItemsRepeater 虚拟化/recycle 决策；ItemsView 完整选择/API；SplitView/TwoPaneView/AnnotatedScrollBar/Pager 视觉与硬件输入 | 更新各自审计；新增像素/硬件证据文件 | 基础已交付，parity 未声明 |
| P4 | 材质/动效机制 | Acrylic/Reveal/ThemeShadow/VSM/ConnectedAnimation 要么运行时升级，要么整族 Known Gap；C1 映射表落 `adaptation/` | 新增 `adaptation/` 材质映射；更新 `audits/motion.md` | 机制限制已量，工作流未结 |
| P5 | 范围外 Jalium 独有族 triage | 图表/Markdown/Ribbon 以外的素外观族只在 Gallery 暴露时显式标未样式化；若提升为计划批，先写审计 | 更新 `adaptation/05` 手写段与对应审计 | Ribbon 已提升；其余未排 |

每批交付必须包含：

1. 上游/原生文件证据（blob 或 pinned commit），以及“没有上游”的明确搜索记录。
2. 探针原始输出与 A/B；不能只给模板或 wrapper。
3. 产品样式/代码、Manifest、Catalog、本地化目录同步。
4. 聚焦回归 + 完整串行 Release + 页面像素 + 调色板 + 三份库存 `-Check`。
5. 四类证据分开：构建 / 行为 / 视觉像素 / 硬件输入。
6. Known Gaps 显式写进审计，并重跑 `Report-AstraKnownGaps.ps1`。

## 7. 账本自己的防护

`keys.md` 与 `known-gaps.md` 各有生成器 + `-Check`，串行闸口每次重算。
`control-vacuum.md` 现在也有哨兵以下手写保留、整文档 `-Check` 与闸口步；
手改生成段必红，哨兵以下加结论不会被重跑删除。验牙记录见
`spike/GapInventory/check-teeth.sh` 与 ROADMAP 对应节。

本文件仍是**快照不是台账**：没有 `-Check` 守着，样式或字典一动就会漂；
引用它们时先重跑 §1 命令。`spike/ControlCensus` 原始输出仍是 2026-09-18 的；
当前 163 个原生类型沿用该分母，不冒充 26.11.0 重新普查。

## 8. Known Gaps

- Known Gap: 本文件是快照不是台账，没有 `-Check` 守着；当前四个数记于 2026-11-25 / `3c0490a` + 未提交工作树，引用前必须重算。
- Known Gap: 键差集只按名字比，不比值；798 个重合名里有多少逐字同值、有多少是形式替换，本批未量。
- Known Gap: `adaptation/05` 的绘制方式列是 OnRender/OnPaint 启发式，D 段按名字匹配 Control 宇宙，存在假阴性；Ribbon 提升为计划批不改变生成器范围锚。
- Known Gap: 运行时缺席名单沿用旧类型普查，未对 26.11.0 重跑整张普查；Ribbon 类型导出有 s0v 清单，但内部行为未探针。
- Known Gap: §4.4 的“从未进账”名单是一次字符串扫描，不是完备性证明。
- Known Gap: “1:1 复刻”的目视那一半没有替身；三档像素闸判令牌上屏/品牌绿不上屏/占位符不上屏，不判与 WinUI 截图一致。
- Known Gap: 当前工作树完整 Release 首轮 4 失败，Label 探针仍开；局部绿不得冒充完整验收。
- Known Gap: Ribbon 批只有计划文档，没有产品样式、测试、Gallery 条目、像素或硬件输入证据；WinUI 无 Ribbon，故无上游键表可转录。
- Known Gap: Ribbon 菜单派生分支自绘 ghost、基类隐式样式继承、KeyTip 服务缺席、group reduction 逻辑缺席、CLR 属性不可主题化、popup chrome 归属未量，均见 `audits/ribbon.md`。
- Known Gap: 材质 C1/C2/C3、Reveal/ThemeShadow/VSM/ConnectedAnimation 整族机制未结；元素级材质没有运行时类型。
- Known Gap: 范围外 Jalium 独有族除 Ribbon 外仍不做 Fluent 还原；Gallery 暴露时必须显式标未样式化。