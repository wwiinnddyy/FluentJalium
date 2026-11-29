# 原生控件真空清单（Fluent 外观覆盖到哪一步）

由 `tools/Report-Control-Vacuum.ps1` 生成，**哨兵以上勿手改**（改了下次重跑就没了；要写结论请写到哨兵以下）。范围权威是 ModernWpf 的两层：
``ModernWpf/Styles/*.xaml``（宿主已有控件的 Fluent 样式）与 ``ModernWpf.Controls/<Name>/``（宿主没有的 WinUI 派生类型）。
原生类型与绘制分级来自 ``01-census-raw-output.txt``。

| 量 | 数 |
|---|---|
| Jalium public 具体 `Control` 类型 | 163 |
| ModernWpf 承诺覆盖的控件名（并集） | 84 |
| 其中 Jalium 有同名原生类型（可走样式层） | 56 |
| 其中我们已声明隐式样式 | 43 |
| **其中真空，且无自有类型顶替** | **9** |
| 其中真空但已有自有类型顶替 | 4 |
| ModernWpf 得自己写类型、Jalium 也无同名原生类型 | 28 |
| Jalium 独有、不在这份范围内（只标注，不还原） | 75 |
| 我们已样式、但 ModernWpf 无同名文件（按别名/内联实现） | 32 |

## A. 真空：范围内、Jalium 有原生类型、我们还没有样式（9）

绘制方式列只说明**能不能**靠模板解决；排批顺序仍以"底座先于叶子"为准（见 ROADMAP D 节）。

这一列是启发式：类型重写了 OnRender 或 OnPaint 就记作"自绘"。NumberBox 批实测它会把话说死——
`NumberBox` 重写绘制，却仍带一个可替换的代码构建 `ControlTemplate`（样式 setter 换得动，
见 `adaptation/00` S0-h 与 `audits/numberbox.md`）。**排到某个控件时先量一遍再决定要不要自有类型，
不要把这一列当结论。**

| 控件 | 绘制方式 | ModernWpf 放在哪一层 |
|---|---|---|
| ContentControl | 纯模板，可完全覆盖 | Styles |
| HeaderedContentControl | 纯模板，可完全覆盖 | Styles |
| ItemsControl | 自绘，模板只能改外围 | Styles |
| NavigationWindow | 纯模板，可完全覆盖 | Styles |
| ResizeGrip | 自绘，模板只能改外围 | Styles |
| Thumb | 自绘，模板只能改外围 | Styles |
| TitleBar | 纯模板，可完全覆盖 | Controls |
| UserControl | 纯模板，可完全覆盖 | Styles |
| Window | 自绘，模板只能改外围 | Styles |

## B. 已上隐式样式（43）

'Button' 'Calendar' 'CheckBox' 'ColorPicker' 'ComboBox' 'CommandBar' 'ContentDialog' 'ContextMenu' 'DataGrid' 'DatePicker' 'Expander' 'Frame' 'GridSplitter' 'GroupBox' 'GroupItem' 'HyperlinkButton' 'Label' 'ListBox' 'ListBoxItem' 'ListView' 'ListViewItem' 'Menu' 'MenuBar' 'MenuItem' 'NumberBox' 'PasswordBox' 'ProgressBar' 'RadioButton' 'RepeatButton' 'RichTextBox' 'ScrollViewer' 'Separator' 'Slider' 'SplitButton' 'StatusBar' 'TabControl' 'TextBox' 'TimePicker' 'ToggleButton' 'ToolBar' 'ToolTip' 'TreeView' 'TreeViewItem'

## C. 真空但已有自有类型顶替（4）

- InfoBar  ←  'FluentInfoBar'
- NavigationView  ←  'FluentNavigationView'
- ScrollBar  ←  'FluentAnnotatedScrollBar'
- ToggleSwitch  ←  'FluentToggleSwitch'

## D. Jalium 无同名原生类型（28）

补样式解决不了：要么自有类型，要么明确放弃。名单里含 ModernWpf 的工程目录名（非控件），保留不筛。

'AnnotatedScrollBar' 'AutoSuggestBox' 'BreadcrumbBar' 'CommandBarFlyout' 'DropDownButton' 'Flyout' 'GridView' 'Hyperlink' 'InfoBadge' 'ItemContainer' 'ItemsView' 'LayoutPanel' 'MenuFlyout' 'NavigationBackButton' 'Page' 'PagerControl' 'PersonPicture' 'ProgressRing' 'RadioButtons' 'RadioMenuItem' 'RatingControl' 'Repeater' 'SelectorBar' 'SplitView' 'TabView' 'TeachingTip' 'TwoPaneView' 'WrapPanel'

## E. Jalium 独有、这份范围不覆盖（75）

不做 Fluent 还原，但**它们会露出框架素外观**：Gallery 里出现任何一个都必须显式标"未样式化"，
这也是把 Gallery 当成唯一回归面的原因。

'BarChart' 'CalendarButton' 'CalendarDayButton' 'CalendarItem' 'CameraView' 'CandlestickChart' 'ChartLegend' 'ChartTooltip' 'Control' 'DataGridCellsPresenter' 'DataGridColumnHeadersPresenter' 'DatePickerTextBox' 'DevToolsWindow' 'DiffViewer' 'DockItem' 'DockLayout' 'DockTabPanel' 'DocumentViewer' 'EditControl' 'FlowDocumentPageViewer' 'FlowDocumentReader' 'FlowDocumentScrollViewer' 'FlowchartDiagram' 'GanttChart' 'GaugeChart' 'GridViewColumnHeader' 'HeaderedItemsControl' 'Heatmap' 'HexEditor' 'JsonTreeViewer' 'LineChart' 'MapView' 'Markdown' 'MarkdownCodePresenter' 'MarkdownDiagramPresenter' 'MarkdownFootnotePresenter' 'MarkdownHeadingPresenter' 'MarkdownImagePresenter' 'MarkdownListItemPresenter' 'MarkdownListPresenter' 'MarkdownParagraphPresenter' 'MarkdownQuotePresenter' 'MarkdownRulePresenter' 'MarkdownTableCellPresenter' 'MarkdownTablePresenter' 'MermaidDiagram' 'NavigationViewItem' 'NetworkGraph' 'PieChart' 'PropertyGrid' 'QRCode' 'RangeSlider' 'RazorItemsHost' 'Ribbon' 'RibbonContextualTabGroup' 'RibbonGallery' 'RibbonGalleryCategory' 'RibbonGalleryItem' 'RibbonGroup' 'RibbonQuickAccessToolBar' 'RibbonTab' 'SankeyDiagram' 'ScatterPlot' 'Sparkline' 'Split' 'StickyNoteControl' 'SwipeControl' 'Terminal' 'TitleBarButton' 'ToastNotificationItem' 'TransitioningContentControl' 'TreeDataGridRow' 'TreeMap' 'TreeSelector' 'TreeSelectorItem'

## 这份清单证明不了什么

- 只统计**声明**。"声明是否落到像素"这条限定现在只对 **Button 撤了**（``06-pixel-attribution.md``：
  隐式样式 -> 模板 -> 令牌 -> 像素已有断言），其余真空控件仍未证。``00-pixel-harness-raw-output.txt``
  里"像素不动"那组读数出自未推帧的捕获，不再作为证据。
- 绘制方式列来自 census 的 ``OnRender``/``OnPaint`` 判定，不区分读 DP 还是读死的 ``ThemeColors``；
  后者见 ``02-render-ceiling.md``。
- 范围以 ModernWpf 为**文件/目录名**为锚，所以按别名或内联在父控件文件里的条目样式会漏计
  （``TabItem``/``ComboBoxItem``/``MenuFlyoutItem`` 这类条目容器就是假阴性来源）。下面这份
  "已样式但名单没有"的差集是人工核对入口，不要当成"范围外"：

'AppBarButton' 'AppBarSeparator' 'AppBarToggleButton' 'AutoCompleteBox' 'ComboBoxItem' 'DataGridCell' 'DataGridColumnHeader' 'DataGridRow' 'DataGridRowHeader' 'MenuBarItem' 'MenuFlyoutItem' 'MenuFlyoutSeparator' 'MenuFlyoutSubItem' 'NavigationViewItemHeader' 'NavigationViewItemSeparator' 'RibbonApplicationMenu' 'RibbonApplicationMenuItem' 'RibbonApplicationSplitMenuItem' 'RibbonButton' 'RibbonCheckBox' 'RibbonComboBox' 'RibbonMenuButton' 'RibbonMenuItem' 'RibbonSeparator' 'RibbonSplitButton' 'RibbonSplitMenuItem' 'RibbonTextBox' 'RibbonToggleButton' 'StatusBarItem' 'TabItem' 'ToggleMenuFlyoutItem' 'TreeDataGrid'

<!-- generated-lines=56 sha256=b5867aa9c7acd289e2557833f4681d0419123703012eac94f98300b07690d333 -->

<!-- hand notes: 生成器（tools/Report-Control-Vacuum.ps1）原样保留这一行往下的一切内容 -->

## F. 2026-09-19 对着 26.10.9 复测：本文件 §D 的名单已经不可信

`Report-Control-Vacuum.ps1` 的名单是**按名字匹配**的快照，而且和 S0-v/S0-p 记录过的老毛病一样把"造不出实例"
和"类型不存在"混成一格。`spike/ControlCensus` 的 `OutstandingNames` pass 改成按 `Type.Name` 全程序集找、
找到之后打印基链、公开构造器、`Style`/`Template` 读回，跑出来的结果（原始日志 `s0y-outstanding-names.txt`）：

- **这一条原先手写在 §D 段里**：`MenuFlyout`、`MenuFlyoutPresenter`、`FlyoutBase` 三条是假阴性，以本节的复测为准（搬到这里，是为了让生成器重跑时不再把它删掉）。

- **§D 里至少三条是假阴性**：`MenuFlyout`（`MenuFlyout : FlyoutBase`，菜单批就是用它 `ShowAt` 开的弹层）、
  `MenuFlyoutPresenter`（`: Control`，唯一公开构造器 `MenuFlyoutPresenter(MenuFlyout)` → 无参构造不存在，
  `Activator.CreateInstance` 抛 `MissingMethodException`）、`FlyoutBase`（在 `Jalium.UI.Controls.Primitives`，
  §D 只查了 `Jalium.UI.Controls` 的名字）。**改法**：以后"缺什么类型"只按 `Type.Name` 全程序集量，
  并把"存在但构造器不友好"单独记一档。
- **确认为真缺（这些才允许起自有类型）**：`TeachingTip`、`Card`、`CardAction`、`CardGroup`、`CardElement`、
  `Divider`、`InfoBadge`、`RatingControl`、`ProgressRing`、`TabView`、`BreadcrumbBar`、`RadioButtons`、
  `PipsPager`、`Flyout`、`FlyoutPresenter`、`MenuScroller`、`MenuScrollViewer`、`RadioMenuFlyoutItem`、
  `SplitMenuFlyoutItem`。阶段 4 剩下的 `TeachingTip`/`Card` 与阶段 5、6 里挂着"(自有)"的名单，现在有了
  实测依据而不是名单推断。
- **`UseTemplateContentManagement` 是 `void`**（S0-m 那把锁）：所以它**只能被调用、不能被读回**，
  `Expander`/`NavigationView` 挂载读回都是 `style=False factoryTemplate=False`。这再次坐实 `adaptation/01`
  的更正——"零默认样式 ≠ 零默认外观"，而"这把锁开了没有"在属性面上永远没有读数，只能看像素。

这份复测**证明不了**：类型存在之后模板/行为是否够用（要逐个控件探针）、`MenuFlyoutPresenter` 到底是不是
`MenuFlyout` 那层表面（见 `audits/menu-flyout.md` §5.11）。

## G. 2026-11-25 Ribbon 全族提升为计划批

E 段仍把 Ribbon 全族列在“Jalium 独有、这份范围不覆盖”里，因为生成器按 ModernWpf 文件/目录名锚定范围，
且当前没有 Ribbon 隐式样式。**产品决定已改变**：Ribbon 是下一批要落地的原生族 Fluent 适配，
不再只是“Gallery 出现就标未样式化”。落地契约见 `audits/ribbon.md`，总批次顺序见
`audits/gap-inventory.md` §6。当前代码未动；R0 探针、R1 样式、R2 Gallery/本地化、R3 回归均未交付。
WinUI pinned commit 无 Ribbon 声明，故本批不声称 WinUI Ribbon parity；菜单派生分支自绘 ghost、
基类隐式样式继承、KeyTip/group reduction 缺席与 CLR 属性不可主题化均待探针。

## H. 2026-11-29 实测：A 段「纯模板，可完全覆盖」对 ContentControl 派生原生类型是错的

排 GroupItem 批时先量了一遍，读数推翻了 A 段那一列对这一类的判断，也更正了 F 段的一句话。

**规则（26.11.0 实测）**：没有调过 `UseTemplateContentManagement()` 的 `ContentControl` 派生原生类型，
**把模板存下来但从不构建**。三个类型同一份读数：

| 类型 | 赋模板后 `Template` | `UsesDirectContent` | 视觉子元素 | 模板部件 `ProbePart` |
|---|---|---|---|---|
| `ContentControl` | 非 null | **True** | 1（**无名** TextBlock） | **找不到** |
| `GroupItem` | 非 null | **True** | 1（**无名** TextBlock） | **找不到** |
| `NavigationViewItemHeader` | 非 null | **True** | 0 | **找不到** |
| 调过 opt-in 的子类（对照） | 非 null | **False** | 建出模板 | **找得到** |

那 1 个子元素是**直接内容元素**（字符串内容包出来的无名 TextBlock），不是模板部件——
所以「有子元素」不等于「模板建了」，只看子元素个数会把这条规则量反。

**兄弟源码不是权威**：参考树 `ContentControl.cs:388` 有
`if (!_hasExplicitContentManagement) SetContentManagement(useDirect: newTemplate == null);`，
即赋模板会自动切到模板管理；**26.11.0 没有这个切换**（普通 ContentControl 赋模板后 `UsesDirectContent` 仍是 True）。
按源码形状推断就会得出「GroupItem 可以直接上模板」的错误结论。

**更正 F 段**：那里写「这把锁开了没有在属性面上永远没有读数，只能看像素」。
现在有了：`ContentControl.UsesDirectContent` 是 **protected bool**，一个探针子类就能读回，
不需要像素。`UseTemplateContentManagement()` 本身仍是 void、不可读回，但**它的效果可读**。

**GroupItem 的第二轮读数：属性路线不完整，ContentTemplate 路线可用。**

| 路线 | 字符串头部读数 | 结论 |
|---|---|---|
| 父 `Control.Foreground` / `FontSize` | 白 `#FFFFFFFF` / 14 | 不到达 |
| 父对象直接写 `TextBlock.Foreground` / `FontSize` DP | 白 `#FFFFFFFF` / 14 | 仍不到达 |
| 父 `Control.FontWeight` 或 `TextBlock.FontWeight` | Bold | **会继承** |
| DataTemplate 内 `TemplateBinding Foreground/FontSize` | secondary 墨 / 14 | 不桥接父值 |
| Style 默认 `ContentTemplate` | 模板内的主题主墨 / 14 / NoWrap | **可用**；Light→Dark 跟随主题翻转 |
| 本地 `ContentTemplate` | 调用方模板替换默认头部 | 覆盖权保留 |
| UIElement `Content` | 原视觉元素直接成为子元素 | 绕过字符串模板 |

隐式样式生效时 `GroupItem.Style` 仍回读 null，但 `ContentTemplate` 非 null 且命名头部已建出；判据取实际模板值与视觉树，
不取 `Style`/`BasedOn` 身份。永久正向测试在 `AstraBaseControlTests`，负向属性路线在
`AstraFrameworkNameResolutionTests.GroupItem_foreground_and_font_size_on_the_parent_do_not_reach_its_generated_text`。

**对排批的后果**：
- A 段里 `ContentControl` / `HeaderedContentControl` / `UserControl` 这些 ContentControl 派生项，
  「纯模板，可完全覆盖」**先量再信**；不能按 WPF 模板形状直接搬。
- `GroupItem` 由框架的分组容器生成，**自有类型顶替不了它**，且 managed ItemsControl 当前不生成这种容器。
  pinned WinUI 的 `generic.xaml:11888-11927` 与 `generic_perf2026.xaml:11992-12031` 确有默认样式：
  `IsTabStop=False` + `HeaderContent`/`ItemsControl` 两行模板。本批因此只落下不依赖模板的 `IsTabStop` 与
  字符串头部默认 `ContentTemplate`，不发死 `ControlTemplate`；不声称完整 grouped presentation。
- **永久测试**：`AstraFrameworkNameResolutionTests.A_content_control_without_the_opt_in_stores_a_template_it_never_builds`
  （含 opt-in 子类那半对照，否则「找不到部件」可能只是走查找本身坏了）。
