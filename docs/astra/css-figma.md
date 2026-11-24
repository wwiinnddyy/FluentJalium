# CSS 引擎边界，与"用 Fluent Design Figma 导出 CSS 开发"的结论

日期：2026-10-16。运行时：NuGet `Jalium.UI` **26.11.0**。

## 0. 结论

**不能用 Fluent Design Figma 导出 CSS 来替代或加速 FluentJalium 的控件外观开发。**
CSS 可以在**页面级布局与试验**上省力，但它进不了控件外观这条线，有四条硬边界：

| # | 边界 | 后果 |
|---|---|---|
| 1 | 伪元素被整条规则丢弃（`::before`/`::after` 等） | Figma 导出里带伪元素的层会**整条消失**，不是降级 |
| 2 | CSS 不匹配 `ControlTemplate` 内部部件，`IncludeTemplateParts` 是**空开关** | 不能"用 CSS 给我们的模板换皮"，也拿不到上游模板的部件 |
| 3 | 层叠顺序上 `ParentTemplateTrigger` / `ParentTemplate` 永远压过 CSS | 即使绕开第 2 条，模板的 `{TemplateBinding}` 与 `TargetName` trigger 也赢 |
| 4 | 定位与布局有边界（`fixed`/`sticky`→static、`overflow:auto`→纯裁剪；`display:flex/grid` 只对 `Panel` 生效，`grid-template-*` 走 Grid 专用路径） | Figma 的"绝对定位图层汤"不能直接当成任意 Jalium 元素的布局；Grid/Flex 的实际布局行为本文未实测 |

还有一条不是引擎问题、而是本项目规则的问题：`AGENTS.md` 把外观 authority 钉在
`microsoft-ui-xaml` commit `19e3bdc3c`，门禁按**上游键名**断言（`Transcribed_control_rows_are_read_by_a_template`、
公开键清单、调色板漂移）。再引入一套 Figma 来源的 CSS 等于开第二个 authority，而它没有任何一条
闸口能验。

**CSS 真正能帮上忙的地方**见 §5。

## 1. 取证方法

全部结论读自同级只读源码树的标签 `v26.11.0`（`git --no-pager show v26.11.0:<路径>`），
不依赖 `26.11.0` 之后的提交。**本文件没有对 CSS 引擎单独跑行为或像素门禁**，所以它是源码阅读的
结论，不是实测结论——凡属推断的地方在 §7 明说。

## 2. 引擎能力（已核实）

### 2.1 API 面

命名空间是 `Jalium.UI.Styling`（不是 `Jalium.UI.Css`），入口 `src/managed/Jalium.UI.Core/Css/Css.cs:1-11, 47-83`：

| 成员 | 用途 |
|---|---|
| `Css.Style`（附加，`string`） | 内联声明块，`Css.cs:13-16` |
| `Css.Class`（附加，`string`） | 空格分隔的 class 列表，`Css.cs:18-21` |
| `Css.StyleSheet` / `Css.StyleSheets` | 子树作用域的样式表文本 / 集合，`Css.cs:63-83` |
| `Application.StyleSheets` | 应用级样式表，`Jalium.UI.Controls/Application.cs:789-811` |
| `Css.IncludeTemplateParts`（附加，`bool`） | **保留开关，无消费点**，见 §3.2 |

### 2.2 at-规则白名单是封闭的

`Css/Parsing/CssParser.cs:10`：

```csharp
internal static bool SupportsAtRule(string name) => name.ToLowerInvariant() is "import" or "namespace"
    or "layer" or "media" or "supports" or "container" or "scope" or "property" or "font-face"
    or "keyframes" or "starting-style";
```

不在表内的 at-规则按 balanced block 跳过（`CssParser.cs:4-6`）。**没有** `@page`、`@charset`、
`@view-transition`、`@counter-style`、`@custom-media`。

### 2.3 选择器

- 4 种组合子：`Css/CssSelector.cs:3-12`，解析 `Css/Parsing/CssSelectorParser.cs:106-127`。
- 类型 / class / ID / 通配：`CssSelectorParser.cs:82-85`（三档 specificity 计数）。
- 属性选择器含 `~= |= ^= $= *=` 与 `i`/`s` 标志：`CssSelectorParser.Advanced.cs:9-45`。
- 30+ 伪类（`:hover :active :focus :focus-visible :focus-within :disabled :checked :open
  :placeholder-shown :valid :invalid :modal …`）：`CssSelectorParser.cs:348-389`；函数式 `:dir() :lang()`
  在 `Advanced.cs:57-82`。
- `:is() / :where() / :not() / :has()`：`Advanced.cs:83-102`（`:where()` 贡献 0 specificity）。
- `nth-child / nth-last-child / nth-of-type / nth-last-of-type` 含 `An+B` 与 `of S`（`of S` 仅 child 变体）：
  `Advanced.cs:103-138`。
- CSS 嵌套：`Css/Parsing/CssParser.Nesting.cs`。
- **伪元素：不支持，且返回 null 让整条规则失效**，`CssSelectorParser.cs:272-277`：

  ```csharp
  pos++;
  if (pos < text.Length && text[pos] == ':')
  {
      error = "pseudo-elements are not supported";
      return null;
  }
  ```

### 2.4 属性面

属性表 `Css/CssPropertyRegistry.cs:29-57`，查找链为
"用户注册 > 别名（传递解析） > 内置 > kebab→PascalCase 回退"（`:87-128`，回退 `:188-206`）。
Core 层注册在 `Css/CssCoreProperties.cs:14-37`，Controls 层在
`Jalium.UI.Controls/Css/CssControlsProperties.cs:23-46`，**后注册覆盖先注册**（`CssPropertyRegistry.cs:65-66`）。

有真实实现的（含 Controls 层对 Core 占位的覆盖）：`flex*` / `order` / `align-self` / `align-items` /
`justify-content` / `grid-*` / `grid-area` / `gap` / `float` / `clear` / `vertical-align` / `z-index` /
`box-shadow` / `filter` / `backdrop-filter` / `clip-path` / `transform` / `transition*` / `animation*` /
`background*`（多层背景 `CssSlotAccumulator.cs:712-715`）/ `border*` / `border-radius` / `font-*` /
`line-height` / `white-space` / `text-shadow` / `outline*` / `caret-*` / `user-select` / `pointer-events` /
`cursor` / `visibility` / `opacity` / `scrollbar-gutter` / `scrollbar-width`。

渐变支持 `linear-` / `repeating-linear-` / `radial-` / `repeating-radial-` / `conic-` /
`repeating-conic-gradient`（`Css/Values/CssGradientParser.cs:19-60`）。

单位与数学函数面很宽（`Css/Values/CssLength.cs:10-40`、`Css/Values/CssMathExpression.cs:96-104`）：
`px pt in cm mm q pc` / `em rem` / `%` / `vw vh vmin vmax` / 容器单位 `cq*` / `calc min max clamp random
progress calc-mix sibling-index sibling-count round mod rem sin cos tan …`。
**但 `CssMappings.cs:92-105` 明确记录 `TryParseLength` 只认绝对单位**（`em/rem/%/vw/vh` 返回 false）——
自定义转换器那条路上相对单位会失败。

**明确不支持**（`CssCoreProperties.cs:786-807` 的占位，且未找到 Controls 层覆盖）：只有 `content`
（`"pseudo-element content generation is not supported"`，`CssCoreProperties.cs:790`）。
该表其余条目 **Core 说不支持、Controls 层实际实现了**，所以**不要按那张表下结论**。

### 2.5 诊断

五类，不抛异常、按 `(属性, 原因, 目标类型)` 去重后一次性打到 `Debug` + `stderr`
（`Css/CssDiagnostics.cs:5-12, 43-66`）：`UnknownProperty` / `UnsupportedProperty` /
`TargetPropertyMissing` / `InvalidValue` / `LossyConversion`。
判定点：未知 `CssEngine.cs:827-835`、不支持 `CssEngine.cs:837-843`、目标缺属性（多处，如
`CssMappings.cs:296-303`、`CssSlotAccumulator.cs:666-676`）。

### 2.6 编译集成

`Jalium.UI.Build/build/Jalium.UI.Css.targets:3-19` 默认打开 `EnableCssCodeGeneration` 与
`EnableDefaultCssItems`，自动收集 `**/*.css`；`GenerateCompiledCss` 挂 `BeforeTargets="CoreCompile"`
（`:84-97`），用 SHA256 指纹决定是否真的调 `jalxamlc --compile-css`（`CompileCssTask.cs:11-85`）。
`Jalium.UI.Compiler/CssCompiler.cs:13-63` 同时把 JALXAML 里的 `Css.Style` / `Css.StyleSheet`
提前编译成 C#，诊断 `JALCSS001`(warning) / `JALCSS002`(error) / `JALCSS003`。
`ResourcePath` 必须是项目相对路径，否则抛（`CompileCssTask.cs:97-98`）。

## 3. 硬边界（逐条带代码）

### 3.1 伪元素不存在

见 §2.3。`::before` / `::after` / `::marker` / `::placeholder` / `::selection` 都**没有处理分支**，
且带伪元素的规则被整体丢弃（不是选择器失配，是 parse 返回 null）。
配合 `content` 也不支持，Figma 导出里常见的"装饰层用伪元素画"这一类结构在这里会**静默消失**。

### 3.2 CSS 够不到模板部件，且开关打不开

`Css/CssMatcher.cs:3-24`：

```csharp
/// <summary>Template-generated parts do not participate in page-level CSS matching.</summary>
public static bool IsCssMatchable(CssNode element)
    => element.TemplatedParent is null;
```

`Css.cs:23`：

```csharp
/// <summary>Reserved: template-internal parts never participate in page-level CSS matching (v1).</summary>
```

在 v26.11.0 全库搜 `IncludeTemplateParts`，命中只有声明、getter、setter 三处（`Css.cs:24/41/44`），
**没有任何读取点**。所以它现在既不能让 CSS 进模板，也没有"模板拆建时同步"的逻辑可供检查。

唯一存在的、CSS 能影响模板内部的路径是**间接且需要模板作者配合**的：模板里写
`{TemplateBinding CornerRadius/BorderBrush/BorderThickness}` 时，CSS 在**被模板化控件**上的形状会被
转递进部件（`Jalium.UI.Xaml/MarkupExtension.cs:890-996`、`Css/CssBorderRadius.cs:89-95`、
`Css/CssBorderPaint.cs:94-99,186-192`）。也就是说：**CSS 只能改我们模板本来就愿意接受的那些值。**

### 3.3 层叠优先级：模板赢 CSS

`DependencyValueStore.cs` 的 `RecomputeEffective` 是权威（v26.11.0 该函数体，按 if/else 顺序）：

```
Local > ParentTemplateTrigger > ParentTemplate > CssState > StyleTrigger > TemplateTrigger > CssBase > StyleSetter > Current
```

含义：
- `CssState`（胜者选择器含动态伪类）**压过** `StyleTrigger`，所以应用的 `:hover` 能盖过我们主题里的 hover 行；
- `CssBase`（普通命中 + 内联 `Css.Style`）**压过** `StyleSetter`，所以 CSS 能盖过我们的样式 setter；
- 但两者都**压不过** `Local`、`ParentTemplate`（`TemplateBinding`）与 `ParentTemplateTrigger`
  （模板对具名部件的 trigger）。

### 3.4 布局模型降级

- `position: fixed | sticky` → 当 static 并报 lossy（`CssCoreProperties.cs:694-702`）。
- `overflow: auto | scroll` **不创建 `ScrollViewer`**，只裁剪（`CssCoreProperties.cs:514-519`）。
- `display` 的 Core 语义只切 `none`/可见（`CssCoreProperties.cs:318-340`）；Controls 层对
  `display:flex` / `display:grid` / `inline-grid` 另有覆盖，目标必须是 `Panel`，否则报 lossy
  （`CssControlsProperties.cs:208-260`），由 `CssDisplayLayout.TryMeasure/TryArrange` 分派到 Flex/Grid 布局。
  同文件 `:208-212` 的注释仍说非 `FlexPanel` 不能改模型，但 `:230-257` 的可执行代码接受任意 `Panel`；
  本文按代码判定。这不是"任意元素都能换布局模型"，也不等于本文已经实测过 Flex/Grid 的布局结果。
- `grid-template-columns / -rows / -areas` 在 Core 表里是 `Unsupported`
  （`CssCoreProperties.cs:793-800`），由 `CssGridProperties.cs:44-53,94-115` 注册并接管；
  `align-items` / `justify-content` 在 Core 表里也标 `Unsupported`，由 Controls 层接管。
- `background-attachment` 被忽略（`CssCoreProperties.Background.cs:124-131`）。

### 3.5 其它有损点

- `box-shadow` 与 `filter` **不能共存**，shadow 赢（`CssSlotAccumulator.cs:783-790`）。
- 不支持的 `transform` 函数**整条声明被丢弃**（`Values/CssTransformParser.cs:237-240`）。
- `border-radius` 要求可视元素，否则跳过（`CssSlotAccumulator.cs:681-686`）。
- 动画是主线程逐帧采样（`Css/CssAnimations.cs:109-110, 123, 145-154`），不是 GPU 合成器动画；
  声明未变时 `Update` 仍会重建采样器（`:139-146`）。
- 别名链深度上限 8（`CssPropertyRegistry.cs:59`）。

## 4. Figma 导出的 CSS 与这些边界的对照

**声明**：下表左列描述的是 Figma Dev Mode / "Copy as CSS" 那类导出的**通用形态**，
**本仓库没有实取过 Microsoft Fluent Design Figma 文件的导出内容**，所以左列是阅读性描述，
右列才是本仓库核实过的引擎事实。用它做决策前应当自己导出一次再对照。

| Figma 导出常见形态 | 在 Jalium 26.11 上的结果 |
|---|---|
| 每层一个绝对定位的框（`position:absolute; left/top`） | 支持（`CssLayoutState`/`CssAbsoluteLayout` 一线）；但百分比 offset 在静态布局下被忽略并报 lossy（`CssSlotAccumulator.cs:602-607`） |
| 到处是 `::before` / `::after` 装饰层 | **整条规则被丢弃**（§3.1）——静默丢内容，最危险的一种 |
| `grid-template-columns` 定义栅格 | 需改成在 Grid panel 上声明（§3.4） |
| `overflow: auto/scroll` 想滚动 | 只会裁剪，不产生滚动（§3.4） |
| `position: fixed/sticky`（头部/悬浮） | 降级为 static（§3.4） |
| `filter: blur()` + `box-shadow` 同框 | 只能留一个（§3.5） |
| `backdrop-filter`（毛玻璃） | 支持（`CssControlsProperties.cs:1006-1050`）——但注意本项目材质的真实天花板是运行时没有 AcrylicBrush/MicaBrush（`audits/` 与 Gallery materials 页） |
| 只有一帧的静态值、**没有 hover/pressed/disabled/focus** | 控件外观的价值几乎全在状态矩阵；Figma 导出不提供 |
| `px` 绝对值、设计稿坐标 | 与我们的键名口径（`{ThemeResource}` + 上游行值）不同源 |

## 5. CSS 真正能帮上忙的三处

1. **页面级布局与一次性试验**。`Application.StyleSheets` 与 `Css.StyleSheet` 都能在**不改任何字典**的
   前提下试样式，改错了删掉一行即可。这适合 Gallery 页、spike 页与"先看看长什么样"的场合。
2. **应用级覆盖**。因为 `CssBase > StyleSetter`（§3.3），使用方可以写 CSS 盖过我们的样式 setter，
   不必 fork 我们的 `ThemeResources`。这是本项目愿意背的一条正路——但它盖不过模板 `TemplateBinding`
   与 `TargetName` trigger，所以能改的是"控件自己的属性面"，不是模板内部部件。
3. **局部主题实验**。自定义属性 + `var()` + `@media`/`@container` 可以按窗口宽度或容器宽度做
   Spike 级自适应，用来发现"上游某行在某尺寸下不够用"，再回到键名口径落地。

## 6. 与上游对齐时更有效的做法

Figma 文件对本项目最有价值的用法**不是导出 CSS**，而是当**量测参照**：

- 用设计稿的几何/色值去问"我们这行字是不是该是 14 不是 13"，然后回到上游 XAML 的行值核对，
  把结论落成键名 + 断言（这正是 `docs/astra/audits/*.md` 现在在做的事）；
- 需要像素读数时用现成仪器：`tools/AstraPagePixels`（页面级，39 条腿）与各
  `spike/*Probe`（控件级）；
- 门禁按**键名**断言，不按像素——这就是为什么"从 Figma 灌一吨 CSS"在本项目里换不来闸口，
  也就换不来可信度。

## 7. 未取证 / 不声称

- **本文件没有对 CSS 引擎跑过任何行为、像素或宿主门禁。** 所有结论来自 v26.11.0 源码与注释阅读。
- 没有实取 Microsoft Fluent Design Figma 文件的导出 CSS（§4 左列是通用描述）。
- `transform` 支持的函数清单没有逐条枚举（只知道不支持时报 lossy 并丢弃整条声明）。
- `box-sizing` 的实现位置、`text-overflow` 是否注册，都没有逐条核实。
- `@charset` 是否被编码预处理吞掉没有验证。
- 没有验证工作树与 `v26.11.0` 标签逐字一致（本文件的引文取自 `git show v26.11.0:`，因此是标签内容）。
