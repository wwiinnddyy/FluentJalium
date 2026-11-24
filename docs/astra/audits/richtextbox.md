# RichTextBox 审计（2026-11-25）

## 0. 权威与结论

- 运行时权威：NuGet Jalium.UI **26.11.0**，对应 sibling source commit `c14d1a8f42ce1355ab37c60333c3729a6b9c72ab`。
- WinUI 参考：`../microsoft-ui-xaml` @ `19e3bdc3ccf3361393d623d3a5d2667cb8f33229`。
- 适配方法参考：`../ModernWpf` @ `23555a6c00623b2f80e67f20d7f1df49a1d28ad8`。
- 结论：原生类型是 WPF 形状的 `RichTextBox : TextBoxBase`，不是 WinUI `RichEditBox`。Astra 只补样式与状态格，不重模板，也不声称完整 RichEditBox 平价。

## 1. 26.11.0 原生契约

`../Jalium.UI/src/managed/Jalium.UI.Controls/RichTextBox.cs:16` 声明 `RichTextBox : TextBoxBase, IImeSupport`。它自绘文档与外围，没有代码模板、`OnApplyTemplate`、`DefaultStyleKey` 或 editing-host part；`OnRender`（`:1397-1462`）依次负责背景、边框、文档、IME、选区与光标。

`Themes/Controls/TextControls.jalxaml:289-317` 的原生 RichTextBox style 只有 setter/trigger，没有 `Template`；其中 `TransitionProperty='Background, BorderBrush'`、`TransitionDuration=0:0:0.12`。行号按当前 sibling 工作树；权威 commit `c14d1a8` 的同段为 `351-379`，内容一致。

`spike/NextControlProbe` 的 native-only 输出：

- 未应用 Astra 样式时 `style=False`、`template=False`，原生表面为 **320×120**。
- 全选后把选区文本改为 `Changed`，文档读回 `Changed\r\n`；`Undo()` 后读回 `Original\r\n`，原 Run 的 `Foreground` 画刷引用与 `Bold` 均恢复。
- `Focus()` 使 `IsKeyboardFocused=True`，但原生 `BorderBrush` 不随焦点改变。

## 2. Astra 落点

`src/FluentJalium/Styles/TextInput.jalxaml:95-130` 新增 keyed `DefaultRichTextBoxStyle` 与隐式 `RichTextBox` style：

- 不设 `Template`，不造 `PART_ContentHost` 或编辑宿主；直接复用既有 `TextControl*` 别名与度量。
- `Padding=10,5,6,6`、`BorderThickness=1`、`MinHeight=32`、`MinWidth=64`。
- hover/focus/disabled 三格均写控件自身；focus 使用 `TextControlBorderBrushFocused`，形成**整圈强调色边框**，不是 WinUI 的非对称底边。
- 在画刷 setter 之前设 `TransitionProperty=None`、`TransitionDuration=0:0:0`，避免别名实例被插值成临时画刷。

原生 style 首次应用仍可能在 Astra setter 稳定前启动一次画刷过渡；测试先 pump rendered frames，再做精确别名实例断言，不把启动瞬间的动画值当作最终契约。

## 3. 资源与 Gallery

- 没有新增资源行或 manifest entry：`ThemeResources/TextBox.jalxaml` 已有别名与度量，`Styles/TextInput.jalxaml` 也已登记加载。
- Gallery `Inputs` 页已接入 RichTextBox 示例；FlowDocument 的 Run 文案走现有 `UiText` 与 dynamic text writers，不建立第二套本地化机制。`tools/Test-AstraGallerySmoke.ps1 -Page inputs` 实测窗口标题为 `FluentJalium Gallery`，19.7 秒内响应关闭，退出码 0，未遗留 Gallery 进程；该证据只证明页面可构造与窗口关闭，不是 Inputs 页面像素验收。
- `Gallery_rich_text_runs_switch_language_and_restore_english` 构造真实 `MainWindow`，验证两段 Run 的中英文往返；本批仍没有 Inputs 页面渲染证据，不以样式或控件测试替代页面可见结果。

## 4. 四类证据（分开记）

- **编译**：聚焦 Debug 构建覆盖产品、Gallery、Localization、Launcher 与 tests；SelectorBar/AutoSuggestBox/RichTextBox/Localization 合并回归 **238/238、0 skip**。本批最终完整 gate 尚未运行，不补写完整闸口结论。
- **行为 / 读回**：`AstraTextInputTests` 当前 **29/29 通过**，含 style/no-template 契约、挂载度量与别名实例身份、编辑+undo 保留原 Run 画刷引用与 Bold、focus/disabled 读回、Gallery Run 文案中英文往返；另有 native probe 的表面、编辑/undo 与焦点读数。
- **像素**：静息格验证表面 token 且强调色为 0；聚焦格验证聚焦面 token 与边框。原生边框是居中的 1px rectangle pen，160×64 样本的聚焦哨兵边框实测为 **444 px** 的 `#8080C0`（`#FF00FF` 与 `#00FF80` 各半覆盖），不是纯 `#00FF80`。这不是 WinUI 像素平价。
- **硬件输入**：**0 条**。没有真实键盘、鼠标、触摸或 IME 输入证据；`Focus()` 与程序化选区编辑只是行为/读回证据。

## 5. Known Gaps / 不声称

1. 没有完整 WinUI `RichEditBox` 平价；本机 API、文档模型与自绘路径都是 WPF 形状。
2. 没有工具栏或格式化命令入口，不把原生内部格式化能力算作已交付 UI。
3. 没有 placeholder、header、delete button，也没有 WinUI 的非对称聚焦底边。
4. 没有真实硬件键盘/鼠标/触摸/IME/无障碍证据；选区、光标闪烁与中文组合输入均未实测。
5. 不声称样式 setter 证明字形墨：当前像素证据只覆盖静息/聚焦表面与边框。
6. 不声称 Gallery Inputs 页已经渲染正确；页面证据仍欠。
