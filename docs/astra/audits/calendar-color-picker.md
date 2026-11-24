# Calendar / ColorPicker 审计（2026-11-25）

## 0. 权威与结论

- 运行时权威：NuGet Jalium.UI **26.11.0**，对应 sibling source commit `c14d1a8f42ce1355ab37c60333c3729a6b9c72ab`。
- WinUI 参考：`../microsoft-ui-xaml` @ `19e3bdc3ccf3361393d623d3a5d2667cb8f33229`，只读。
- 适配方法参考：`../ModernWpf` @ `23555a6c00623b2f80e67f20d7f1df49a1d28ad8`，只读。
- 结论：两个原生类型都由 `OnRender` 自绘，没有有效模板实例化路径。本批不重模板；Calendar 只接外层属性和三个 keyed 内部 style 的直接 setter，ColorPicker 只接属性 style。Astra 不新增这两个控件的自有类型。

## 1. 上游文件证据

| 上游文件 | blob(8) | 用途 |
|---|---|---|
| `controls/dev/CommonStyles/CalendarView_themeresources.xaml` | `237f4421` | Calendar 的资源对照权威；pinned WinUI 有 CalendarView，没有 Calendar 控件 |
| `controls/dev/CommonStyles/CalendarDatePicker_themeresources.xaml` | `37b0f815` | 日期选择器的 companion 资源对照 |
| `controls/dev/ColorPicker/ColorPicker_themeresources.xaml` | `ff69cb7e` | ColorPicker 命名资源与状态对照 |

pinned WinUI 没有 `Calendar_themeresources.xaml`。Calendar 因此登记为 Catalog 的 `no-upstream-control`，不把 CalendarView 的 API、模板或几何说成 Calendar parity。ColorPicker 有上游文件，但本宿主缺少它命名的 slider/header/thumb 部件。

## 2. Calendar 原生契约

`Calendar : Control` 自己绘制面、外框、页头、星期、日期网格、选择与 today。它没有有效代码模板，挂载后也没有可写的 primitive 子树。

`OnRender` 的读取顺序与限制：

- 外层读取 `Background`、`BorderBrush`、`BorderThickness.Left`、`Padding`、`CornerRadius` 与字号。
- `CalendarItemStyle.Background` 非空时会压过外层 `Background`，并绕过 CSS 背景路径；本批因此不发布这个 setter，否则禁用态外层背景无法到达像素。
- `CalendarButtonStyle.Background` 绘制整个页头；`Foreground` 控制页头文字和普通箭头。
- `CalendarDayButtonStyle.Background` 非空时会绘制每个未选中日期；本批只给 `Foreground`，不覆盖日期面。
- 普通日期文字优先级为本地 `Foreground`、`CalendarItemStyle.Foreground`、框架 `TextPrimary`。外层隐式 `Foreground` 不是这条解析链的最终消费者。
- hover 只读全局 `HighlightBackground`；selection/today 读 `AccentBrush`；selected text 读 `TextOnAccent`。
- 三个 style DP 默认为 null，原生 primitive 不会实例化，所以 implicit primitive style 不可靠；Astra 由外层 Calendar style 显式赋值三个 keyed style。
- `GetStyleSetterValue` 只读直接 `Setter`，会安全遍历 `BasedOn`，不读 trigger 或 `TargetName` setter。

本批不改全局 `HighlightBackground`、`AccentBrush` 或 `TextOnAccent`，不用透明度 workaround 伪造禁用选择态。

## 3. ColorPicker 原生契约

`ColorPicker : Control` 自己绘制 spectrum、slider、alpha、preview 与 compact 布局，没有有效模板。

- 背景直接读 `Background`；`BorderThickness` 用于 spectrum/slider/preview 的内描边，没有独立外框。
- `ResolveForegroundBrush()` 优先本地 `Foreground`，然后框架 `TextPrimary`，最后普通 style 值。
- `ResolveBorderBrush()` 优先本地 `BorderBrush`，然后框架 `ControlBorder`，最后普通 style 值。
- 因此隐式 `Foreground` / `BorderBrush` setter 在共享框架名存在时不会赢；本批仍发布正确的控件属性，但像素归因以原生 resolver 的共享名为准。
- 普通 `CornerRadius` 不把背景画圆；圆角需要 CSS box geometry，本批不另造裁剪面。
- 原生支持颜色、spectrum、slider、alpha、preview、compact 可见性与指针改色，但输入处理是 mouse-only。

## 4. Astra 落点

### 4.1 Calendar 资源

`ThemeResources/Calendar.jalxaml` 发布 7 个画刷别名：

| 键 | 值 |
|---|---|
| `CalendarViewBackground` | `ControlFillColorInputActiveBrush` |
| `CalendarViewBorderBrush` | `ControlStrokeColorDefaultBrush` |
| `CalendarViewFocusBorderBrush` | `AccentFillColorDefaultBrush` |
| `CalendarViewForeground` | `TextFillColorPrimaryBrush` |
| `CalendarViewCalendarItemForeground` | `TextFillColorPrimaryBrush` |
| `CalendarViewNavigationButtonBackground` | `SubtleFillColorTransparentBrush` |
| `CalendarViewHeaderNavigationButtonForeground` | `TextFillColorPrimaryBrush` |

focus 行直接接调色板强调色，而不是先接 `ControlBorderFocused`：后者是 `FrameworkRetints.jalxaml` 中的应用级别名，而 Calendar 资源在 Manifest 中先加载；直接引用会冻结成框架默认品牌绿。资源消费闸覆盖本字典。

以下行没有安全原生消费者，明确不发布：`CalendarViewCalendarItemBackground`、`CalendarViewNavigationButtonBackgroundPressed`、`CalendarViewSelectedPressedBorderBrush`、`CalendarViewSelectedDisabledForeground`、`CalendarViewDisabledForeground`。

### 4.2 Calendar 样式

`Styles/Calendar.jalxaml` 是 keyed + implicit 的纯属性 style：

- 不设 `Template`；开头设置 `TransitionProperty=None` 与零时长。
- `FontSize=14`、`Background`、`Foreground`、`BorderBrush`、`BorderThickness=1`、`Padding=8`、`CornerRadius=4`。
- 显式赋值 `AstraCalendarItemSurfaceStyle`、`AstraCalendarButtonSurfaceStyle`、`AstraCalendarDayButtonSurfaceStyle`。
- focus 写 `CalendarViewFocusBorderBrush`；disabled 最后写禁用背景与普通边框。悬停不写外层 setter，避免动全局 hover 资源。
- 不禁用 selected day，不降低整体透明度；原生“禁用后选择仍保持全强调色”的差异继续作为 Known Gap。

### 4.3 ColorPicker 样式

`Styles/ColorPicker.jalxaml` 是 keyed + implicit 的纯属性 style：`TransitionProperty=None`、零时长、14 DIP 字号、输入面背景、主文字、普通边框、1 DIP 内描边、12 DIP padding、4 DIP corner radius；悬停写次级面，禁用最后写禁用面。

不新增 `ThemeResources/ColorPicker.jalxaml`：上游 `ColorPickerSliderThumbBackground`、`ColorPickerBorderBrush` 等行在这里没有对应部件或读取路径，发布即死键。共享 `TextPrimary` / `ControlBorder` 继续由原生 resolver 消费。

## 5. Gallery 与本地化

Gallery Inputs 页新增 Calendar/ColorPicker 卡片：启用与禁用的 Calendar、启用与禁用的 ColorPicker，以及日期和颜色 readout。初始日期与颜色在代码中写入；readout 由既有 `_dynamicTextWriters` + `UiText.T` 更新，没有第二套本地化遍历。

`Gallery_calendar_and_color_readouts_switch_language_and_restore_english` 构造真实 `MainWindow`，验证初始值、禁用状态和英文 → 中文 → 英文 readout 往返。Calendar 自身硬编码的英文星期缩写不在该主张内。

## 6. 四类证据（分开记）

- **编译**：聚焦 Debug 构建覆盖产品、Localization、Gallery、Launcher 与 tests。最终聚焦组合 **85/85 通过、0 skip**；完整串行 Release 闸口尚未运行，不补写完整闸口结论。
- **行为 / 读回**：26 项 Calendar/ColorPicker 类事实覆盖 7 个别名实例、5 个 Calendar 未发布行、2 个 ColorPicker 未发布行、无模板/keyed style 契约、属性与尺寸、颜色事件、compact 尺寸收缩、禁用合成鼠标不改色、原生程序化显示范围缺口，以及 Gallery 中英往返。既有 Calendar family 继续证明自绘面、选择状态到达像素和禁用选择保持强调色。
- **像素**：Calendar 与 ColorPicker 的常态/悬停/禁用面使用不透明背板预测合成色；Calendar focus 的居中 1px 矩形描边实测为 **992 个 `#80FFC0` 半覆盖像素**，不是纯强调色边。禁用 Calendar 的普通白面从 88,068 降到 7,980；残存量对应原生 224×36 页头区域，透明页头刷在该离屏通路保留白色 RGB。证据只覆盖面与边框，不证明字形、selected text 或 WinUI 几何。
- **硬件输入**：**0 条**。Calendar 行为来自属性/焦点调用，ColorPicker 禁用测试来自合成 routed mouse；没有真实鼠标、触摸、pen、键盘、IME 或混合 DPI 证据。

Gallery Inputs 窗口 smoke：`tools/Test-AstraGallerySmoke.ps1 -Page inputs` 实测窗口标题 `FluentJalium Gallery`，**11.5 秒**内关闭，退出码 0，无残留 Gallery 进程。该证据只证明页面可构造与窗口关闭，不等于新卡片已经视觉验收。

## 7. Known Gaps / 不声称

1. 不声称完整 WinUI Calendar/ColorPicker parity：pinned WinUI 没有 Calendar 控件，CalendarView 只提供资源对照。
2. 不声称能重模板：两个控件都没有有效模板实例化路径，本批没有 `Template`。
3. Calendar pressed 状态、pill/icon transform、独立 disabled selection/text 行与 focus visual margin 未实现。
4. Calendar 禁用后 selected day 仍为全强调色，普通禁用文字也不完整变灰；这是 ROADMAP #76 的既有原生缺口。
5. Calendar 星期缩写硬编码英文；`SingleRange` 在 26.11.0 的行为与 `SingleDate` 相同。
6. Calendar 程序化 `SelectedDate` / `SelectedDates` 不执行指针 hit-test 所用的 display-date-range 校验；本批记录而不隐藏该原生缺口。
7. Calendar selected-day text 依赖 `TextOnAccent`，但字形墨不在当前捕获通路内，不能声称该资源已有像素证据。
8. ColorPicker 忽略 `Ring`，hex 只读，spectrum 仅纵向，输入为 mouse-only，内部禁用视觉缺失。
9. ColorPicker 普通 `CornerRadius` 不圆角背景；上游命名 slider/thumb/header 资源没有本原生消费者。
10. 不声称高对比逐键一致、触控完整、真实硬件输入或 Gallery 卡片已完成屏幕像素验收。
