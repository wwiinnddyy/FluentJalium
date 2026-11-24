# DatePicker / TimePicker 审计（2026-11-25）

## 0. 权威与结论

- 运行时权威：NuGet Jalium.UI **26.11.0**，对应 sibling source commit `c14d1a8f42ce1355ab37c60333c3729a6b9c72ab`。
- WinUI 参考：`../microsoft-ui-xaml` @ `19e3bdc3ccf3361393d623d3a5d2667cb8f33229`，只读。
- 适配方法参考：`../ModernWpf` @ `23555a6c00623b2f80e67f20d7f1df49a1d28ad8`，只读。
- 结论：两个原生类型都直接继承 `Control`、由 `OnRender` 自绘，挂载后也没有有效代码模板。本批只落属性样式、有序触发格和共享画刷名，不重模板，不声称 WinUI 拾取器或弹层平价。

## 1. 上游文件证据

| 上游文件 | blob(8) | 用途 |
|---|---|---|
| `controls/dev/CommonStyles/DatePicker_themeresources.xaml` | `8d19f300` | DatePicker 常态、悬停、禁用、聚焦、按下、标题与弹层行 |
| `controls/dev/CommonStyles/DatePicker_themeresources_perf2026.xaml` | `2ac8bf44` | 同一表面的 `VisualState.Setters` 版本 |
| `controls/dev/CommonStyles/TimePicker_themeresources.xaml` | `2cfb8a7d` | TimePicker 自有文字、悬停、禁用、聚焦与按下行；静息面借用 DatePicker |
| `controls/dev/CommonStyles/TimePicker_themeresources_perf2026.xaml` | `9c1d6ba5` | 同一表面的 `VisualState.Setters` 版本 |
| `controls/dev/CommonStyles/DateTimePickerFlyout_themeresources.xaml` | `78caa8f6` | 原生弹层没有可对应的 WinUI 几何、选择器与高亮面 |

状态资源从普通 `*_themeresources.xaml` 读取；perf2026 只作为键名/值一致性参考。本运行时没有可用的 `VisualState.Setters`，两组状态统一落为有序 `Trigger`。

## 2. 26.11.0 原生契约

`DatePicker` 与 `TimePicker` 都直接继承 `Control`。两者均没有 `OnApplyTemplate`、模板部件或 `TemplateSettings` 的实例化路径；原生隐式 style 只有 setter/trigger，没有 `Template` setter。因此保存或设置 `ControlTemplate` 不能把上游模板嫁接到这两个控件上。

原生绘制直接读取以下属性或框架资源：

- `Background`、`Foreground`、`BorderBrush`、`BorderThickness`、`Padding`、`CornerRadius`、字号与控件尺寸。
- 焦点边框绕过调用者的 `BorderBrush`，使用 `ControlBorderFocused`；已有 `FrameworkRetints.jalxaml` 将它接到强调色面。
- placeholder 使用 `TextPlaceholder ?? TextFillColorTertiaryBrush`；本批在共享 retint 字典发布 `TextPlaceholder -> TextFillColorTertiaryBrush`，不新增第二套 placeholder 资源族。
- 图标使用 `TextSecondary`，禁用文字使用 `TextDisabled`，弹层文字/选中面使用 `TextPrimary` / `AccentBrush`；这些既有转发继续生效。

DatePicker 的属性面包含 `SelectedDate`、`DisplayDate`、`DisplayDateStart/End`、`BlackoutDates`、`DateFormat`、`Header`、`PlaceholderText`、`CalendarStyle` 与开合状态；事件包含 `SelectedDateChanged`、`CalendarOpened/Closed`、`DateValidationError`。TimePicker 包含 `SelectedTime`、`MinuteIncrement`、字符串 `ClockIdentifier`、`Header`、`PlaceholderText` 与开合状态；`SelectedTimeChanged` 提供 `OldTime/NewTime`。

## 3. Astra 落点

### 3.1 资源

`ThemeResources/DatePicker.jalxaml` 发布 9 个画刷别名和 1 个 Thickness：

| 键 | 值 |
|---|---|
| `DatePickerBorderThemeThickness` | `1` |
| `DatePickerButtonBackground` | `ControlFillColorDefaultBrush` |
| `DatePickerButtonBackgroundPointerOver` | `ControlFillColorSecondaryBrush` |
| `DatePickerButtonBackgroundDisabled` | `ControlFillColorDisabledBrush` |
| `DatePickerButtonForeground` / `PointerOver` | `TextFillColorPrimaryBrush` |
| `DatePickerButtonForegroundDisabled` | `TextFillColorDisabledBrush` |
| `DatePickerButtonBorderBrush` / `PointerOver` / `Disabled` | `ControlStrokeColorDefaultBrush` |

`ThemeResources/TimePicker.jalxaml` 发布 7 个画刷别名：悬停/禁用背景、常态/悬停/禁用文字、悬停/禁用边框。静息背景、边框和线宽按上游来源直接借用 DatePicker 行，不复制 `TimePickerButtonBackground` 或 `TimePickerButtonBorderBrush`。

合计拾取器字典为 **16 个画刷别名 + 1 个 Thickness**；共享 retint 另发布 `TextPlaceholder`。四个字典均已登记到 `Themes/Manifest.txt`，资源消费闸口覆盖 DatePicker 与 TimePicker。

### 3.2 样式与状态

`Styles/DatePicker.jalxaml` 与 `Styles/TimePicker.jalxaml` 都是 keyed + implicit 的纯属性 style：

- 不设 `Template`，不造编辑宿主、日历部件或弹层部件。
- 开头设置 `TransitionProperty=None`、`TransitionDuration=0:0:0`，后续主题切换只离散替换调色板实例。
- `FontSize=14`、`Padding=10,6`、`CornerRadius=4`、`MinHeight=32`、`BorderThickness=1`。
- DatePicker `Width/MinWidth=296`、TimePicker `Width/MinWidth=242`，两者 `MaxWidth=456`；这些上游尺寸以字面量落位，因为本 reader 不能可靠 round-trip `x:Double` 资源行。
- 常态 setter 先落面、字、框；悬停格写三个 pointer-over 行；禁用格最后写三个 disabled 行。禁用因此压过悬停。
- 不写 `IsPressed` 或焦点属性。焦点强调边框由原生 `ControlBorderFocused` 路径负责。

### 3.3 值替换与未发布行

1. 上游 elevation-border 别名包含渐变；本库按现有文本/组合控件的处理，以实底 `ControlStrokeColorDefaultBrush` 替换，不声称渐变平价。
2. 不发布 pressed/focused 面行：原生没有对应模板部件，焦点也不读 `BorderBrush`，增加行会成为无消费者资源。
3. 不发布独立 header/empty foreground、spacer、selector、flyout background/overlay/highlight 与宿主列度量：原生弹层由代码搭建，WinUI 的那些元素在这里没有落点。
4. `TextPlaceholder` 是共享框架名转发，不是把上游四行 placeholder 资源搬进来；当前 placeholder 墨色仍是 tertiary token。

## 4. Gallery 与本地化

Gallery `Inputs` 页新增 Date/Time 卡片，包含启用的 DatePicker、TimePicker 和两个禁用示例，并用同一 readout 显示当前日期与 24 小时制时间。初始选择在代码中写入，避免依赖未取证的标记类型转换。

`Header` 与 `PlaceholderText` 不在 `TextSweeper` 当前识别的 string slots 内，因此 Gallery 使用既有 `_dynamicTextWriters` + `UiText.T` 显式更新这些属性；readout 也由同一动态 writer 更新。没有另建本地化遍历或文案表。

`Gallery_picker_labels_and_readout_switch_language_and_restore_english` 构造真实 `MainWindow`，验证启用/禁用控件的 Header、PlaceholderText 与 readout 的英文 → 中文 → 英文往返。

## 5. 四类证据（分开记）

- **编译**：聚焦 Debug 构建覆盖产品、Localization、Gallery、Launcher 与 tests；`AstraPickerTests` **50/50 通过、0 skip**。本批最终完整 Release gate 尚未运行，不补写完整闸口结论。
- **行为 / 读回**：50 项覆盖别名实例身份、未发布行、无模板契约、尺寸/内边距、悬停与禁用优先级、焦点释放、placeholder resolver、选择事件、自定义格式、显示范围夹取、blackout 拒绝、有效/无效文本提交、合成鼠标/键盘开合、TimePicker 步进与午夜环绕，以及 Gallery 中英往返。
- **像素**：DatePicker 与 TimePicker 的常态、悬停、禁用面分别在各自尺寸下离屏捕获，要求表面预测色至少达到 4000 / 3000 px 且 `Stable=True`；两种聚焦控件要求强调色边框至少 100 px，并确认调用者的哨兵 `BorderBrush` 不出现。证据只覆盖面与边框，不证明字形、placeholder 或 WinUI 弹层像素。
- **硬件输入**：**0 条**。开合使用合成 routed mouse/keyboard，选择/步进使用属性或合成键盘；没有真实鼠标、触摸、键盘或 IME 输入证据。

Gallery 冒烟：`tools/Test-AstraGallerySmoke.ps1 -Page inputs` 实测窗口标题 `FluentJalium Gallery`，**11.6 秒**内关闭，退出码 0，无残留 Gallery 进程。该证据只证明 Inputs 页可构造与窗口关闭，不是新卡片或页面的像素验收。

## 6. Known Gaps / 不声称

1. 不声称完整 WinUI DatePicker/TimePicker 平价：本机类型、绘制与弹层都是 Jalium 原生形状。
2. 不声称能重模板：两个控件没有有效模板实例化路径，本批没有 `Template`。
3. 不声称 pressed/focused 资源行已适配：它们没有可测消费者；焦点边框复用原生 `ControlBorderFocused`。
4. 不声称 DatePicker 文本编辑面与 WinUI 一致：原生缺少上游的可编辑文本部件。
5. 不声称弹层几何、selector、highlight、AM/PM 本地化或列度量一致；TimePicker 只有 `"24HourClock"` 选择会切到 24 小时显示。
6. 不声称触控完整：两个原生控件没有注册 WinUI 触摸处理路径。
7. 不声称 Alt+方向键行为与 WinUI 对称：本批只测 Enter/Space/Escape 与 TimePicker Up/Down。
8. **原生 DatePicker 范围校验缺口**：`ValidateSelectedDate` 调用 `Calendar.IsDateSelectableForSelection`，后者只检查 `BlackoutDates`，不检查 `DisplayDateStart/End`；范围检查只在 interaction 路径。因此 26.11.0 会接受程序化设置在显示范围外的 `SelectedDate`。本批记录该缺口，不用产品 guard 掩盖它。
9. 不声称 Gallery 新卡片已经视觉验收：当前只有真实窗口构造/关闭与文案往返。
10. 不声称字形墨、placeholder 墨、光标、IME 或弹层条目像素已证明。
11. 不声称高对比逐键一致：本批只有调色板级重映射。
