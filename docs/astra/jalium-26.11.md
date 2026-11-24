# Jalium 26.11.0 升级记录

本文件取代 `jalium-26.11-preview.md`。升级完成日期：2026-10-16。

## 1. 发包状态与版本 pin

`26.11.0` 已在 NuGet 发布，且 FluentJalium 引用的四个包有共同的 `26.11.0`：
`Jalium.UI`、`Jalium.UI.Controls`、`Jalium.UI.Xaml`、`Jalium.UI.Desktop`。

`Directory.Build.props` 的 `JaliumPackageVersion` 由 `26.10.9` 改为 `26.11.0`，由项目自带脚本写回：

```powershell
powershell -File tools/Update-JaliumPackages.ps1 -Check   # 只查询
powershell -File tools/Update-JaliumPackages.ps1          # 还原 + 串行 Release 构建通过后写回 pin
```

脚本按 NuGet 版本规则排序（不按字符串），并用 `-p:JaliumPackageVersion=` 覆盖校验候选版本后再改文件，
落笔内容包括 `Directory.Build.props` 与 `AGENTS.md` / `README.md` 里 `**26.10.9**` 的运行时权威行。
产品、Localization、Gallery、Launcher 与 `tools/AstraPagePixels` 继续共享同一个 pin。

**一个附带收益**：`26.10.9` 的还原带 25 个 `NU1903` 高危告警（传递依赖
`System.Security.Cryptography.Xml` 10.0.10，GHSA-c399-9853-6jmj / GHSA-r955-8q5j-3h83）；
`26.11.0` 下同样的串行 Release 构建是 **0 警告 0 错误**。

## 2. 行为变更与代码适配

10 条门禁在换 pin 后变红，全部来自上游行为变化，逐条如下。全部适配都是"我们这一侧的模板/样式/门禁"，
没有一条是绕过检查。

### 2.1 `ScrollViewer.ScrollInfo` 需要 `CanContentScroll` 显式开启（4 条）

上游把 `ScrollViewer.OnContentChanged` 里的一行

```csharp
ScrollInfo = ContentElement as IScrollInfo;
```

改成了

```csharp
ScrollInfo = CanContentScroll ? ContentElement as IScrollInfo : null;
```

（提交 `e72379aa` "fix: honor content scrolling and hosted scrollbar automation"，
`ScrollViewer.CanContentScroll` 仍是 `RegisterAttached`，默认 `false`）。同一提交给上游自带的
`ComboBox` / `ListBox` / `ListView` / `TreeView` 样式补了
`<Setter Property="ScrollViewer.CanContentScroll" Value="True" />`，并在模板的 `ScrollViewer` 上写
`CanContentScroll="{TemplateBinding ScrollViewer.CanContentScroll}"`。

我们的模板把 `ItemsPresenter` 直接挂在 `ScrollViewer` 下，以前靠运行时的自动识别拿到逻辑滚动；换 pin 后：

- `ScrollToVerticalOffset(400)` 不再移动任何行（`AstraListBoxTests.Scrolling_moves_the_items_presenter_inside_our_scroll_viewer`）；
- `IScrollItemProvider.ScrollIntoView` 不再移动行（`A_row_partly_off_the_bottom_can_be_brought_fully_into_view`）；
- `Auto` 的竖条不再实化，`ListView` / `TreeView` 里按类型找不到 `ActualHeight > 0` 的 `ScrollBar`。

适配：在 `Styles/ListBoxes.jalxaml`、`ListViews.jalxaml`、`TreeViews.jalxaml`、`Selection.jalxaml`
的 `ScrollViewer` part 上各加一个字面量 `CanContentScroll="True"`。这与同处三个 scroll 开关走的是同一条
已证路线（attached-name setter 到不了 part，见 `ListBoxes.jalxaml` 原有注释），字面量直接写在 part 上，
`ScrollViewer` 的实例属性与 attached 属性是同一个 DP。

### 2.2 框架 ListBox 样式的 `Padding=2` 漏进了行内缩（1 条）

上游 `DefaultListBoxStyle` 根本不声明 `Padding`（`ListBox_themeresources.xaml`，模板里的
`ScrollViewer Padding="{TemplateBinding Padding}"` 因此读到 0），而 Jalium 自带主题的 ListBox 样式
声明了 `Padding="2"`。`26.11` 让模板里的 `{TemplateBinding Padding}` 真正解析到宿主（`26.10.9` 没有），
那个 2 就变成行左右各 2 DIP 的内缩，`AstraListBoxTests.A_row_spans_the_surface_with_equal_gaps` 的
`left < 1.5` 变红（读数为 2）。

适配：`DefaultListBoxStyle` pin `Padding="0"`，与上游"list 表面不留 padding"的几何一致。

### 2.3 非顶层菜单行高度 = `ItemHeight` + 样式 padding（1 条）

`MenuFlyoutItem.MeasureOverride` 由

```csharp
return new Size(contentWidth, Math.Min(ItemHeight, availableSize.Height));   // ItemHeight = 32
```

改成

```csharp
var insets = CssBoxMetrics.ContentInsets(this, ...);
return new Size(..., ItemHeight + insets.Top + insets.Bottom);
```

我们的样式给 `MenuFlyoutItemThemePadding`（`11,8,11,9`）当 `Padding`，于是行高从上游的 38 变成
`32 + 17 = 49`；`MinHeight` 只是下限，拦不住。

适配：`MenuFlyoutItem` / `ToggleMenuFlyoutItem` / `MenuFlyoutSubItem` 三份样式在 `MinHeight="38"` 旁
各加 `MaxHeight="38"`，把这一行钉回上游的 38（`LayoutRoot` 因此仍是 `38 - 4 边距 = 34`）。这与
`MenuFlyoutSeparator` 用 `Height="3"` 钉住 9 DIP 缺陷测量是同一手法。

### 2.4 `AutoCompleteBox.MaxDropDownHeight` 默认值 200 → 220（1 条）

上游自带主题 `Themes/Controls/TextControls.jalxaml` 里该行由 `200` 改成 `220`。我们的
`DefaultAutoCompleteBoxStyle` 不设这一行，所以控件读到 220。这个值在 AutoCompleteBox 上是惰性的
（`audits/autosuggestbox.md` §6.1 已量过：改成 120/700 表面都不动），能管住高度的仍是我们写在标记里的
374 字面量。适配：门禁值改成 220，注释改正（原先写"默认 200"）。

### 2.5 文本控件获得 `PlaceholderText`（1 条）

`TextBox` 与 `PasswordBox` 在 `26.11.0` 都声明了 `PlaceholderText`（`26.10.9` 只有 `ComboBox`、
`AutoCompleteBox`、`NumberBox`、`DatePicker`、`TimePicker` 有）。门禁
`AstraTextInputTests` 的第 2 条正是为这一天写的（"if Jalium ever gives the text controls a placeholder
property … this fails and the dictionary has to be re-decided"），如期变红。

重决定的结果：**四条上游 `TextControlPlaceholder*` 行仍然不进字典，但理由换了**。运行时自己在
`OnRender` 里画占位符，取色顺序是 `TryFindResource("TextPlaceholder") ?? TryFindResource("TextFillColorTertiaryBrush")`，
上游那四条（`…PlaceholderForeground` → `TextFillColorSecondaryBrush`，另加 PointerOver/Focused/Disabled）
没有任何属于我们的消费点，写进去就是死键，撞 `Transcribed_control_rows_are_read_by_a_template` 闸口。
占位符因此已经吃到我们的调色板（`TextFillColorTertiaryBrush` 是 Light `#72000000` / Dark `#87FFFFFF`），
但用的是 tertiary 而不是上游的 secondary——这是一条记在案的偏差，不是升级缺陷。`Header` 仍不存在。

### 2.6 Expander 折叠态也持有 `RenderTransform`（1 条）

`Expander` 现在无条件调用 `ExpandCollapseAnimator.EnsureRotateTransform(_chevron)`（折叠时 Angle 0、
展开时 90），而 `26.10.9` 只在展开时创建 transform。门禁里 `Assert.Null(chevron.RenderTransform)` 变成
"是个 Angle 0 的 `RotateTransform`"。适配：门禁改成断言静止态 Angle 0，展开态仍断言 90。

### 2.7 `IconSource` 家族与 `BitmapIcon` / `ImageIcon` 落地（1 条）

`26.11.0` 新增 `IconSource`（抽象）、`FontIconSource`、`SymbolIconSource`、`PathIconSource`、
`BitmapIconSource`、`ImageIconSource`、`IconSourceElement`，以及 `BitmapIcon`、`ImageIcon`。
`AstraIconFamilyTests.The_runtime_exports_three_icons_and_none_of_the_kinds_upstream_also_has`
原先断言这些类型**不存在**，现在是它们存在。适配：门禁改成断言整族存在。

**这是一条偏差的降级，不是缺陷修复**：`FluentInfoBadge.Icon` 仍是 `IconElement`，而上游的 `InfoBadge`
收 `IconSource`。`FluentInfoBadge` 的类注释与 gate 都同步说明了这一点；把 `Icon` 换成 `IconSource`
（上游靠 `TemplateSettings.IconElement` 物化，本运行时现在有 `IconSourceElement`）是一次带独立取证的
后续改动，不混进本次升级。`IconElement` / `SymbolIcon` / `FontIcon` / `PathIcon` 的成员面没有变化
（`Each_type_declares_the_members_the_audit_names_and_no_others` 仍绿）。

## 3. 本次验证

- 版本：`Directory.Build.props` pin `26.11.0`；`obj/project.assets.json` 里 `Jalium.UI.*` 全族 `26.11.0`
  （升级脚本自己也做了这条混合版本检查）。
- 构建：`dotnet build FluentJalium.slnx -c Release --no-restore --maxcpucount:1` → **0 警告 0 错误**
  （`26.10.9` 下同样的命令是 25 个 `NU1903` 告警）。
- 运行时时长：全套 `FluentJalium.Tests` **1630 项**，换 pin 后第一轮 10 红 → 适配后 0 红。
  完整一轮结束后有 2 条像素用例报 `capture never settled`，报错文本里带
  `cursor=… INSIDE-host` —— 那是物理鼠标停在测试宿主窗口上，像素门禁自带的宿主限制；单独重跑
  `AstraSplitButtonTests|AstraComboBoxTests` 为 **125/125 绿**，与本次改动无关。
- 红→绿对照（10 条）：

| # | 用例 | 原因 | 修法 |
|---|---|---|---|
| 1 | `AstraListBoxTests.Scrolling_moves_the_items_presenter_inside_our_scroll_viewer` | 2.1 | `CanContentScroll="True"` |
| 2 | `AstraListBoxTests.A_row_partly_off_the_bottom_can_be_brought_fully_into_view` | 2.1 | 同上 |
| 3 | `AstraListBoxTests.A_row_spans_the_surface_with_equal_gaps` | 2.2 | `Padding="0"` |
| 4 | `AstraListViewTests.The_overlay_bar_paints_a_thin_thumb_and_keeps_a_wide_hit_area` | 2.1 | 同上 |
| 5 | `AstraTreeViewTests.An_overflowing_tree_does_not_give_one_side_more_room_than_the_other` | 2.1 | 同上 |
| 6 | `AstraMenuTests.The_flyout_rows_measure_upstreams_heights` | 2.3 | `MaxHeight="38"` |
| 7 | `AstraAutoSuggestBoxTests.A_long_result_set_is_capped_by_the_list_and_not_by_the_card` | 2.4 | 门禁 200→220 |
| 8 | `AstraTextInputTests.The_placeholder_property_arrived_and_the_rows_are_still_held_out_for_their_own_reason` | 2.5 | 门禁重写 |
| 9 | `AstraExpanderInfoBarTests.Expanding_rotates_the_named_chevron_and_shows_the_named_content` | 2.6 | 门禁重写 |
| 10 | `AstraIconFamilyTests.The_runtime_exports_the_element_types_and_now_the_whole_icon_source_family_too` | 2.7 | 门禁重写 |

## 4. 页面像素门禁：槽内颜色数阈值按新运行时的实测重订

`tools/AstraPagePixels`（13 页 × 3 主题 = 39 条腿）在换 pin 后先报了 4 条违规：

```
materials Light: the page slot holds 34 colours, a plate not a page
materials Dark: ... 26 colours
materials HighContrast: ... 29 colours
menus Dark: ... 24 colours
```

阈值是 `MinSlotDistinctColors = 40`。**光看这 4 条会以为是 `materials` 页坏了**，但把两版完整
`--report` 拉齐之后，结论相反：**39 条腿里几乎每一条都掉了颜色**。

| 页面 | Light 26.10.9→26.11 | Dark 26.10.9→26.11 | HC 26.10.9→26.11 |
|---|---|---|---|
| overview | 88→57 | 124→78 | 136→100 |
| tokens | 268→258 | 313→303 | 121→103 |
| materials | **48→34** | **49→26** | **41→29** |
| motion | 67→61 | 62→54 | 60→49 |
| buttons | 130→104 | 92→74 | 183→173 |
| inputs | 284→262 | 208→211 | 199→206 |
| selection | 253→262 | 223→211 | 201→206 |
| navigation | 156→143 | 180→160 | 195→183 |
| surfaces | 178→175 | 213→180 | 184→167 |
| status | 399→430 | 287→301 | 180→175 |
| menus | 80→69 | **48→24** | 93→87 |
| command-bar | 53→46 | 52→45 | 84→91 |
| settings | 118→102 | 99→74 | 143→125 |

区间：26.10.9 是 Light `48..399` / Dark `48..313` / HC `41..201`；26.11.0 是 `34..430` /
`24..303` / `29..206`。多个文字占比高的小页面掉色 30–50%（`overview` −35%、`materials` −29%、
`menus` Dark −50%），内容较重的页面与部分 input/selection 腿则持平或上升（`tokens` 268→258、
`inputs` Light 284→262，但 Dark/HC 上升，`status` Light 399→430）。这是读数上的相关性，
不能据此建立“掉色量与文字占比成比例”的因果规律。

槽内已绘制像素数也**不是逐腿不变**：`materials` Light 为 338,822→338,820（−2），
`menus` Dark 为 335,671→337,232（+1,561）。因此能确认的是直方图中不同颜色值的数量变化，
不能仅凭这组对照断言具体哪个光栅化阶段发生了变化。`materials` 与 `menus` Dark 只是原本离旧下限
最近的两条（41 与 48）。

**样式隔离实验**：`git stash push -- src/FluentJalium/Styles` 把本次全部模板/样式适配撤下，
在 26.11.0 上重建重跑，得到**完全相同的 4 条与完全相同的读数**（34 / 26 / 29 / 24）。这排除了
本仓这批样式适配作为解释；它没有进一步隔离运行时的具体渲染阶段，所以证据只到“26.11 运行时的
颜色直方图发生变化”，不到某条绘制指令或混合实现。

**处置**：把 `MinSlotDistinctColors` 由 40 改为 **23**（= 新最小值 24 − 1，与旧值 40 = 旧最小值
41 − 1 的关系一致），并在 `tools/AstraPagePixels/Program.cs` 就地写下两版读数、样式隔离实验与
"为什么降低后仍然有牙"。**这条下限只负责"画了很大一片却只有极少数颜色"的形状，不是页面身份验证**：
它两侧的检查分别拒绝空槽没有被真正清空（`Painted(emptySlot) != 0`）、页面没印出空槽没有的东西
（`slot.Histogram.Count <= emptySlot.Histogram.Count`）、以及槽内已绘制像素 `< 150,000`。
这些检查互补，但一块大面积双色板仍可通过；因此不能把当前下限表述成"精确识别平板不是页面"。

改后 `PASS 13 pages x 3 variants, 0 offender(s)`。仍然**不声称像素 parity**：上表本身就是
26.11.0 与 26.10.9 在颜色分布上的真实差异，只是它已经不再被这条下限判成缺陷。

**2026-11-24 当前树复测**：PersonPicture 与 Gallery 文案清洗之后，39 条腿的最小值变为 Light 29、
Dark 22（`materials`）、HighContrast 26。`materials Dark` 仍往 `788x568` 槽内绘制 161,522 像素，
空槽是 1 色 / 0 像素；也就是说“空槽没清空”“页面没印出新东西”“槽内绘制量不足”三条独立判据全部通过，
失败的只是沿用首次 26.11 读数（24）钉下的 23 下限。当前把常量改为 **21**（= 22 − 1），判据本身和
其他阈值不变；这是更新过期基线，不是把页面闸的牙齿拿掉。

### 4.1 2026-11-24：NavigationView 度量突变与页面闸复查

页面闸曾在 `status Light` 给出不完整的整帧读数：整帧本档底色约 141,404 像素，而页槽却量到
`788x568`。这与 NavigationView 的几何突变吻合：打开时
`1086 - 240 - 8 - 2 - 48 = 788`，紧凑时同一内容面变成 `980`，两者相差的 `192x266 = 51,072`
层像素足以解释约 141,404 设备像素的底色再分配。`RenderTargetBitmap` 顺序捕获使用当时几何，
因此这不是缓存把同一张图误报成两种宽度；原始那一帧的具体触发仍未捕获。

根因落在 `FluentNavigationView.MeasureOverride`：它用本次 `availableSize.Width` 调 `AdaptPane`，
会在**度量阶段**改写 `_lastNarrow` 与 `IsPaneOpen`。父布局完全可以用临时窄约束做一次不落盘的度量，
随后仍按宽尺寸排列；旧的 `ActualWidth` 此时还是上一次排列宽度，所以原读数不能证明这个状态迁移是安全的。
NuGet 26.11.0 的 Grid 自动列会跟随面板 desired width，面板从 240 收到 48 就让内容面横向多出 192 DIP。

修法只删度量阶段的调用，保留 `SizeChanged` 的已排列宽度适配，并给
`CompactModeThresholdWidth` 加 `ActualWidth` 回调。新增两条回归：临时 `Measure(788x820)` 不得收起
1100 宽的已打开面板；固定 400 宽时改阈值仍须开合。第一条初次误绿是因为 `PixelHarness.Build`
设置了显式 `Width=1100`，后续度量被夹到该宽度；清成 `double.NaN` 后才真正施加 788 约束。
在旧实现上它红在 `Assert.True(view.IsPaneOpen)`（Expected True / Actual False），修后两条均通过。
这是**根因修复与回归证据**，不是对历史瞬态触发条件的完整归因。

修后单次完整 Debug 页面闸为 `PASS 13 pages x 3 variants, 0 offender(s)`：整帧本档底色均越过
800,000 地板（最低 `selection Dark` 848,083），空槽均为 1 色 / 0 像素；`materials` 三档槽色数为
29 / 22 / 26，`menus Dark` 为 25。几何读数始终为打开面板 240、内容面约 838.29、页槽 788，
没有再次出现 980 宽页槽或整帧底色不足。导航修复后的 Debug 构建又连续完成 **10 次完整 39 腿复查，
10/10 通过**。`status` 两档的槽稳定位仍可为 `True/False`，但槽稳定性本来就不参与判定；视口稳定性
继续单独检查。**Known Gap：原始 `status Light` 异常帧未捕获，所以历史 #90 不据本次修复宣称完全结清。**

同日 Release 总闸首轮在调色板步骤被编排脚本自身判红：Windows PowerShell 5.1 的数组 splat 把 `-Check`
错绑为 `SourceRoot`，不是产品漂移。`3a38c48` 改成显式命名调用后，完整串行重跑 exit 0：Release 构建
0 警告 / 0 错误，1691 测试全过，13 页 × 3 主题像素 0 offender，pinned 调色板与三项生成物库存全部通过。
这是闸口编排修复；它没有改变产品代码，也不改变本节对历史瞬态和硬件输入的证据边界。

## 5. 受影响的审计文档（其读数是 26.10.9 的，本文是 26.11.0 的差异账）

`audits/listbox.md`、`audits/listview.md`、`audits/treeview.md`、`audits/scrollviewer.md`（§2.1、§2.2）、
`audits/menu-flyout.md`（§2.3）、`audits/autosuggestbox.md`（§2.4）、
`audits/textbox-passwordbox.md`（§2.5）、`audits/expander.md`（§2.6）、
`audits/icon-family.md`、`audits/info-badge.md`（§2.7）。
这些文件里的数值仍是当时在 `26.10.9` 上量到的读数，不要按本文反向改写；需要新读数时重测。

## 6. 上游 26.11 的 CSS 支持（26.10.9 没有）

本节只记"这个能力存在"，**逐条的边界、取证与"能否用 Fluent Design Figma 导出 CSS 开发"的结论
在 [css-figma.md](css-figma.md)**（那份文件的引文全部取自 `v26.11.0` 标签）。

| 能力 | 已有源码入口 |
|---|---|
| 内联声明、class、子树样式表 | `Css.Style`、`Css.Class`、`Css.StyleSheet`、`Css.StyleSheets` |
| 应用级样式表 | `Application.StyleSheets` |
| 选择器与层叠 | 类型/class/ID、组合关系、30+ 伪类、`:is()` / `:where()` / `:not()` / `:has()`、`nth-*`、CSS 嵌套；层叠层与作用域 |
| 条件与资源规则 | `@media`、`@supports`、`@container`、`@scope`、`@layer`、`@import`、`@font-face`、`@property`、`@keyframes`、`@starting-style`（白名单封闭，`CssParser.cs:10`） |
| 值计算 | 自定义属性、`var()`、长度/颜色/数学函数（`calc`/`min`/`max`/`clamp`/`round`/`mod`/三角函数/`random`/`progress`…） |
| 布局 | flex、grid、gap、float、`z-index`、绝对定位 |
| 绘制与排印 | 多层背景、六种渐变、`box-shadow`、`filter`、`backdrop-filter`、`clip-path`、`transform`、`text-shadow`、outline |
| 动画 | transitions、`@keyframes`、`@starting-style`（主线程逐帧，非合成器） |
| 构建 | `JaliumCss` 自动收集 `**/*.css`；静态 CSS 与 JALXAML 内联 CSS 都编译成 C#，诊断 `JALCSS001/002/003` |

三条最容易误判的地方（详证在 `css-figma.md`）：**伪元素整条规则被丢弃**（不是降级）；
**`IncludeTemplateParts` 是空开关**，CSS 明确不匹配 `ControlTemplate` 内部部件；
层叠顺序是 `Local > ParentTemplateTrigger > ParentTemplate > CssState > StyleTrigger >
TemplateTrigger > CssBase > StyleSetter`，模板的 `TemplateBinding` 与 `TargetName` trigger 永远赢 CSS。

**不能把"支持 CSS 语法"解读为完整浏览器兼容**，也不能据此认定 FluentJalium 的 `ControlTemplate`
可以直接由 CSS 替代——本次升级没有把任何模板改写成 CSS。

## 7. 来源

- [NuGet Jalium.UI 版本索引](https://api.nuget.org/v3-flatcontainer/jalium.ui/index.json)
- 上游提交（同级只读源码树 `../Jalium.UI`，标签 `v26.10.9` → `v26.11.0`）：
  - `e72379aa` fix: honor content scrolling and hosted scrollbar automation（`ScrollViewer.CanContentScroll`、上游四份选择控件样式）
  - `660e7f60` feat: prepare 26.11.0 preview (#174)（CSS、控件与输入、滚动与主题回归修复、SVG 文本与裁剪、构建与源生成）
  - `10160c7e` feat: implement macOS Window and text integration (#175)
  - `8cf44a8b` / `30b04a37` 渲染批（D3D12 ink 批处理与 PSO 去重）
- `MenuFlyoutItem.MeasureOverride` / `ExpandCollapseAnimator.EnsureRotateTransform` /
  `IconSource.cs` / `BitmapIcon.cs` / `ImageIcon.cs` / `Themes/Controls/TextControls.jalxaml` /
  `Themes/Controls/SelectionControls.jalxaml` 的 `v26.11.0` 侧源码。
