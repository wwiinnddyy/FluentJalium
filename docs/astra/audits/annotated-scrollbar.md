# AnnotatedScrollBar 审计（2026-11-25）

## 0. 权威与范围

- 运行时权威：NuGet Jalium.UI **26.11.0**。本批修正模板解析、ToolTip 部件发现、默认 Labels 集合、chevron 可视树与合成路由输入的 Source/OriginalSource 判定；滚动与标注布局算法保持不变。
- WinUI 参考：`microsoft-ui-xaml` @ `19e3bdc3ccf3361393d623d3a5d2667cb8f33229` 的
  `controls/dev/AnnotatedScrollBar/AnnotatedScrollBar.xaml`（blob `5e84a8dfe4481d88b8fabec7602990ddb3e0a9e5`）
  与 `AnnotatedScrollBar_themeresources.xaml`（blob `dd312445431351223d46afdf1006bd87de06ea0a`）。
- Jalium sibling 源码只作只读解释；程序集元数据记录的源码提交为
  `c14d1a8f42ce1355ab37c60333c3729a6b9c72ab`。

## 1. 解析根因

原模板使用 `<Border.ToolTipService.ToolTip>`。26.11.0 的
`Jalium.UI.Xaml/XamlReader.cs:1584-1590` 在 `ParsePropertyElement` 中把属性元素名按 `.` 分割，
并只接受两个片段；三段名字直接抛出
`Invalid property element syntax: Border.ToolTipService.ToolTip`。

`ToolTipService.ToolTipProperty` 在 `Jalium.UI/Controls/ToolTip.cs:461-471` 由
`FrameworkElement.ToolTipProperty.AddOwner(typeof(ToolTipService))` 创建。对已安装程序集做公开反射核对，
两个入口暴露的是同一个依赖属性实例，因此 `<Border.ToolTip>` 与
`ToolTipService.GetToolTip(PART_ToolTipRail)` 读取同一存储。

## 2. 最小适配

- `Styles/AnnotatedScrollBar.jalxaml`：把属性元素名改为 `<Border.ToolTip>`，保留
  `PART_ToolTipRail`、`PART_DetailLabelToolTip`、`PART_TooltipContentPresenter`、默认详情模板、
  `Placement=Top` 与原有几何。
- RepeatButton 模板的根从直接承载 `Path` 的 `ContentPresenter` 改为 `Border` + `Path`。本运行时没有把该
  直接 `Path` 暴露为可视后代；Border 根同时让 hover/pressed/disabled 触发器能真实修改 `Path.Stroke`。
- `FluentAnnotatedScrollBar` 先按模板名找 ToolTip，再回退到 `PART_ToolTipRail` 的附加属性；presenter
  优先按模板名查找，找不到时读取 `ToolTip.Content`。ToolTip 是属性值而不是滚动栏的可视后代，正常命名
  部件查找仍是第一路径。
- 默认 `Labels` 改为稳定 `ObservableCollection<FluentAnnotatedScrollBarLabel>`；调用方显式赋值的集合仍按原值保留。
- 鼠标与触摸开始交互前同时接受 `OriginalSource` 或 `Source`。合成路由事件可能只在 `Source` 上带网格，
  与真实路由事件的判定保持一致；笔路径已经采用同一入口。
- 现有工作语法证据：`Jalium-UI-Gallery/.../Themes/Pages/ToolTipPage.jalxaml:129-140`
  使用 `<Button.ToolTip><ToolTip>...</ToolTip></Button.ToolTip>`。
- `AstraAnnotatedScrollBarTests` 已修正默认 Labels 断言（不再先赋入 List），并覆盖 ToolTip、chevron 与
  mouse/touch/pen 路由输入。

## 3. 证据与未验证项

- **代码审查/公开 API 检查**：完成。属性元素名规则、共享依赖属性身份、模板名称范围、可视树查找与路由 Source 语义均已核对。
- **构建**：`dotnet build FluentJalium.slnx -m:1 --no-restore` 0 warning / 0 error。
- **行为**：13 个 `AstraAnnotatedScrollBarTests` 全部通过，最终组合回归 121/121 通过；覆盖数值契约、默认集合、ToolTip、chevron、标签详情、mouse/touch/pen 与键盘路径。
- **Gallery 冒烟**：`navigation` 页正常挂载并关闭，耗时 33.1 s，无残留进程。
- **视觉/像素**：未做截图或像素比较。chevron 存在与触发器目标读回是结构证据，不是视觉等价证据。
- **硬件输入**：未做真实鼠标、触摸、笔或硬件键盘验证。合成路由输入不等于硬件输入；本次没有以鼠标 DragMove 替换触摸捕获。
