# GridSplitter 审计（2026-11-24）

## 0. 权威与结论

- 运行时权威：NuGet Jalium.UI **26.11.0**（程序集 informational version 实测为 `26.11.0`，对应源码提交 `c14d1a8f42ce1355ab37c60333c3729a6b9c72ab`）。
- WinUI 参考：`microsoft-ui-xaml` @ `19e3bdc3ccf3361393d623d3a5d2667cb8f33229` 没有 GridSplitter 控件；本批不声称 WinUI GridSplitter parity。
- 外观权威：`ModernWpf` @ `23555a6c00623b2f80e67f20d7f1df49a1d28ad8` 的 WPF Fluent GridSplitter（MIT）。
- 结论：原生 `GridSplitter : Thumb : Control` 已拥有拖动、键盘缩放和模板实例化。Astra 只补资源与样式，不新增包装类型或公开 API。

## 1. 上游证据

`ModernWpf/Styles/GridSplitter.xaml`：

- `GridsplitterThumbHeight=24`、`GridsplitterThumbWidth=4`、`GridsplitterThumbRadius=2`。
- `GridsplitterMinHeight=8`、`GridsplitterMinWidth=8`、`GridsplitterPadding=4`。
- 模板由 `RootGrid` Border 与 `PART_Thumb` Rectangle 组成。
- `IsMouseOver`、`IsDragging`、`IsEnabled=False` 和 `Cursor=SizeNS` 四个条件改变背景、透明度或 thumb 方向。
- 上游 `MinWidth` setter 误引 `GridsplitterMinHeight`；两个值均为 8，Astra 保留结果值并在样式注释中记录该名字差异。

`ModernWpf/ThemeResources/Light.xaml:952-956` 与 `Dark.xaml:949-953` 在这五个 brush 别名上一致：

| 别名 | 上游目标 | Astra 目标 |
| --- | --- | --- |
| `GridsplitterBackground` | `ControlAltFillColorTransparentBrush` | 同名 |
| `GridsplitterBackgroundPointerOver` | `ControlAltFillColorTertiaryBrush` | 同名 |
| `GridsplitterBackgroundPressed` | `ControlAltFillColorQuarternaryBrush` | 同名 |
| `GridsplitterBackgroundDisabled` | `ControlAltFillColorDisabledBrush` | 同名 |
| `GridsplitterForeground` | `ControlStrongFillColorDefaultBrush` | 同名 |

## 2. 26.11.0 实测契约

`spike/NextControlProbe` 对 NuGet 程序集测得：

- 新实例 `Style=False`、`Template=True`；调用 `ApplyTemplate()` 后出现 `Border:PART_Root`，证明模板会被实例化。
- `ResizeDirection`、`ResizeBehavior`、`ShowsPreview`、`PreviewStyle`、`DragIncrement`、`KeyboardIncrement` 均为原生公开属性。
- 对 `100,6,100` 三列合成拖动 20 DIP 后，原生把相邻列改写为 Star 长度；调用方 `Background=#FFFF00FF` 的本地 SolidColorBrush 身份保持不变。
- `GridSplitter` 自己处理 Left/Right/Up/Down。`KeyEventArgs` 的真实构造函数需要 `KeyboardDevice`、`PresentationSource`、时间戳和 Key；测试使用一个最小 PresentationSource 合成路由事件，不冒充硬件输入。

## 3. 资源与模板落点

- `ThemeResources/GridSplitter.jalxaml` 发布五个 brush 别名与 `GridsplitterPadding=4`。
- 五个 `x:Double` 几何行不在资源字典中发布；24/4/2/8/8 作为样式与模板字面量，避免当前 reader 无法稳定往返的数字资源。
- `Styles/GridSplitter.jalxaml` 提供默认 thumb、最小尺寸、内边距、前景/背景和四个状态分支。状态使用 Trigger，不引入 VisualStateManager。
- 两个字典均已登记到 `Themes/Manifest.txt`；资源文件加入 `AstraResourceKeyTests.Transcribed_control_rows_are_read_by_a_template` 消费闸口。
- Gallery 在 Surfaces 页提供可拖动、可键盘操作的双面板示例；可见文案由 `GalleryText` 集中登记。

## 4. 回归与四类证据

- **构建**：聚焦 Release 命令构建产品、Localization、Gallery、Launcher 和测试程序集。
- **行为**：`AstraGridSplitterTests` 覆盖 Light/Dark 五个别名、模板部件、4×24/24×4 几何、8 DIP 最小值、4 DIP padding、按下/释放/禁用状态、相邻列拖动、调用方 Background 身份、默认 Background 不产生本地值、Right 箭头 10 DIP 缩放。
- **视觉**：`The_thumb_lands_on_the_opaque_page` 在不透明白底上要求 thumb 产生至少 60 个非底像素，并确认主要墨色与 `ControlStrongFillColorDefaultBrush` 的合成结果一致。该断言是默认静止表面的像素证据，不是所有状态或真实输入的像素 parity。
- **硬件输入**：**0 条**。没有真实鼠标拖动、触摸拖动或硬件键盘证据；合成路由事件只验证原生事件处理路径。

聚焦 Release：**10/10 通过**。完整串行闸口结果在批次验证后同步到 `ROADMAP.md`。

## 5. Known Gaps / 不声称

1. WinUI 没有该控件；外观依据是 ModernWpf 的官方 WPF Fluent 风格。
2. HighContrast 使用 Astra 的 palette remap，不照搬 ModernWpf 的 WPF `SystemColor*` 分支。
3. `ShowsPreview` 与 `PreviewStyle` 是原生属性，但本样式没有额外的预览层；不声称预览视觉 parity。
4. 没有真实指针、触摸、硬件键盘、混合 DPI 或硬件光标证据。
5. 四个状态分支中，hover 目前只有模板结构证据；按下/释放由合成鼠标路由验证，像素只覆盖静止 thumb。
