# GroupBox 审计（2026-11-24）

## 0. 权威与结论

- 运行时权威：NuGet Jalium.UI **26.11.0**。本批所有行为断言都挂载该程序集；`Jalium.UI` sibling 源码只用于解释形状，不修改参考仓。
- WinUI 参考：`microsoft-ui-xaml` @ `19e3bdc3ccf3361393d623d3a5d2667cb8f33229`。对该提交按名字检索，`GroupBox` 文件与类型均为 **0**，因此本批不声称 WinUI GroupBox parity。
- 外观依据：`ModernWpf` @ `23555a6c00623b2f80e67f20d7f1df49a1d28ad8`（MIT）的 Fluent GroupBox。
- 结论： Jalium 原生 `GroupBox` 已具备模板内容管理与两个功能部件契约，本批只重模板，不新增 GroupBox 类型。内部新增的 `GroupBoxHeaderPresenter` 是一个窄适配器，不是公开 API。

## 1. 上游证据

`ModernWpf/Styles/GroupBox.xaml`：

- 7–10 行发布 `GroupBoxPadding`、`GroupBoxHeaderFontSize`、`GroupBoxHeaderMargin`、`GroupBoxBorderThickness`。
- 12–50 行是 Fluent 风格：透明外框、`Auto` 标题行 + `*` 内容行、标题 `RecognizesAccessKey=True`、20 DIP 标题字号。
- `ThemeResources/Light.xaml:1081-1084` 与 `Dark.xaml:1078-1081` 把背景/描边指向 `SystemControlTransparentBrush`，标题前景指向 `TextFillColorPrimaryBrush`。
- `ThemeResources/HighContrast.xaml:1061-1064` 改为 `SystemColorButtonFaceColorBrush` / `SystemColorButtonTextColorBrush`。Astra 当前没有照搬这一组高对比落点，偏差见 §6。

## 2. 原生契约与两个实测缺口

原生 `GroupBox : HeaderedContentControl`，构造函数调用 `UseTemplateContentManagement()`。`OnApplyTemplate()` 只接受：

- `PART_HeaderBorder`：`Panel`；`Header == null` 时折叠，并写入 `HeaderBackground ?? Background`。
- `PART_ContentBorder`：`Border`。
- `OnAccessKey` 在非多重触发时把焦点移入第一个后代。

模板还必须保留 `Header`、`HeaderTemplate`、`HeaderTemplateSelector`、`HeaderStringFormat` 与 `Content` 的独立呈现。

**缺口 A：原生隐式样式留下非空 `HeaderBackground`。** 26.11.0 的 `Containers.jalxaml` 给该属性一个卡片色。只重写 `Background` 时，原生更新逻辑优先使用那个非空值，Light 表面因此残留一块不透明白。Astra 样式显式发布 `HeaderBackground={x:Null}`，恢复 `HeaderBackground ?? Background`；应用本地值仍优先。

**缺口 B：标题字号与显式模板不能直接落在同一个普通 `ContentControl` 上。**

- 普通 `ContentControl` 默认直接管理内容，自定义 `Template` 不实例化，所以 `RecognizesAccessKey=True` 的内层 presenter 根本不会出现。
- 原生 `Label` 调用 `UseTemplateContentManagement()`，可作为标题宿主；`Focusable=False` 保持 Tab 顺序落在内容控件。
- `ContentPresenter` 生成默认文字时读取 `TemplatedParent` 的字号，这是 20 DIP 标题所需；但它也会把显式模板根 `TextBlock`/`AccessText` 的本地字号与前景改写为宿主值。`GroupBoxHeaderPresenter.ChooseTemplate()` 只把这两类根节点包进一层透明 `Border`，避免覆盖，其他模板根保持原父子关系。默认字符串仍走原生 `AccessText` 路径，因此格式与 mnemonic 不受影响。

## 3. 资源去向

| ModernWpf 行 | Astra 落点 |
| --- | --- |
| `GroupBoxPadding=0,0,0,16` | `ThemeResources/GroupBox.jalxaml` → `GroupBox.Padding` |
| `GroupBoxHeaderFontSize=20` | 不发布数字资源；`Label.FontSize=20` 字面量 |
| `GroupBoxHeaderMargin=0,4,0,12` | 标题宿主 `Margin` |
| `GroupBoxBorderThickness=0` | `GroupBox.BorderThickness` |
| `GroupBoxBackground` | `ControlFillColorTransparentBrush` 等价透明别名 |
| `GroupBoxBorderBrush` | `ControlFillColorTransparentBrush` 等价透明别名 |
| `GroupBoxHeaderForeground` | `TextFillColorPrimaryBrush` 别名 |

上游 `SystemControlTransparentBrush` 是原生运行时键，不在 Astra 的声明集合里。直接引用会被
`Every_referenced_key_is_declared` 抓住；Astra 不反向声明这个名字，因为那会接管全进程资源。本批改用已发布的
`ControlFillColorTransparentBrush`，它在 Light / Dark / HighContrast 都解析为透明笔刷，外观等价且不绕过闸口。

`ThemeResources/GroupBox.jalxaml` 已进 `Themes/Manifest.txt`，并加入 `AstraResourceKeyTests.Transcribed_control_rows_are_read_by_a_template` 的消费闸口。

## 4. 模板与行为映射

- `PART_ContentBorder` 绑定 `Background` / `BorderBrush` / `BorderThickness`，保持原生 `Border` 契约。
- `PART_HeaderBorder` 是 `Grid`（`Panel`），原生代码控制可见性与头部背景。
- `PART_Header` 是 `Label`，绑定四个 `Header*` 属性；本地模板只含 `GroupBoxHeaderPresenter`。
- `PART_ContentPresenter` 使用 `ContentSource=Content`，字体保持 GroupBox 的 14 DIP。
- 空标题折叠/恢复、头部背景回退/覆盖、显式模板、选择器、选择器返回 null、标题/正文格式、对象身份、错误部件类型均有回归。
- 访问键测试只证明 `AccessText.AccessKey` 与手工注册后的原生焦点移动；它**不是**自动注册或硬件输入证据。

## 5. 四类证据

- **构建**：聚焦 Debug 测试命令构建产品、Gallery、Launcher 与测试程序集，`AstraGroupBoxTests` 17/17 通过；首轮完整 Release 套件 1707/1709，修后聚焦 Release 19/19，第二轮完整 Release 闸口 exit 0，结果记在 `ROADMAP.md` 当前段。
- **行为**：`AstraGroupBoxTests` 覆盖资源别名身份、样式/模板身份、部件类型、几何、空标题、背景回退、20/14 DIP、显式模板字号与前景、选择器及 null 回退、字符串格式、对象身份、负控制部件、合成访问键焦点移动。
- **视觉**：`The_light_group_box_keeps_the_borderless_fluent_surface` 拒绝原生不透明白；`The_group_box_background_token_reaches_pixels` 直接把运行时透明笔刷改成哨兵色并确认超过 20,000 像素。文字字形墨不在离屏捕获通路内，不声称标题像素 parity。
- **硬件输入**：**0 条**。没有真实鼠标、触摸或 Alt+G 输入。

Fail-before/pass-after：产品实现前 16 项中 13 失败；第一次模板 11/16；定位内容管理与头部背景后 14/16；处理显式模板根字体覆盖并补选择器 null 回退后 **17/17**。首轮完整 Release 闸口又抓住资源声明与前景清单两条红；透明别名改走已发布键、前景 TemplateBinding 计数 7→8 后，聚焦 Release 19/19，完整闸口 1709/1709 + 39 腿像素全绿。

## 6. Known Gaps / 不声称

1. WinUI 参考没有 GroupBox；本批的外观权威是 ModernWpf，不是 WinUI 控件实现。
2. HighContrast 仍使用透明背景与 `TextFillColorPrimaryBrush`，未采用 ModernWpf 的 ButtonFace/ButtonText 系统色。
3. `AccessKeyManager.Register` 的自动调用与真实 Alt+G 分发未证明；当前只有合成 dispatch。
4. 没有真实指针、触摸、键盘焦点序列或混合 DPI 证据。
5. 标题文字没有可捕获的字形像素证据；20 DIP 与访问键只到生成元素属性层。
6. 不声称内部呈现器与上游 `ContentPresenter` 在所有陌生模板场景下完全等价；它只隔离本运行时已复现的根文字字体/前景覆盖。
