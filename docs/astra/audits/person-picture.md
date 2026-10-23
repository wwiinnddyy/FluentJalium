# PersonPicture 审计（阶段 6 状态控件批，2026-10-23）

运行时权威：NuGet Jalium.UI **26.11.0**。上游权威：`../microsoft-ui-xaml` commit
`19e3bdc3ccf3361393d623d3a5d2667cb8f33229`。方法参照：`../ModernWpf` commit
`23555a6c00623b2f80e67f20d7f1df49a1d28ad8`。引用仓库全程只读，未做任何 checkout/patch。

## 1 上游文件与 blob

| 文件 | blob | 行 | 这一层用到什么 |
| --- | --- | --- | --- |
| `controls/dev/PersonPicture/PersonPicture.xaml` | `1bd0a1c6f84ab4565c2b2c8fd10ba092e4ebb98c` | 79 | 隐式行（:3）；`DefaultPersonPictureStyle`（:4-79）的 10 条 setter（:5-14，本层留下 8 条）；模板（:17-76）；`CommonStates` 四态（:19-44）；`BadgeStates` 三态（:45-63） |
| `controls/dev/PersonPicture/PersonPicture_themeresources.xaml` | `228efb45b2e22ae1d482304ecf9b2a6af1496011` | 43 | 11 个键 × 三套字典（Default :4-16 / Light :17-29 / HighContrast :30-42） |
| `controls/dev/PersonPicture/PersonPicture.cpp` | `fa62c1631427dec8bd0c3e92b9bb4e9fac9fd067` | 625 | 状态选择、徽标选择、自动化名、方形化度量，行号见下表 |
| `controls/dev/PersonPicture/PersonPicture.h` | `0cfd9681cf281c930fddda4cf772bb97ac629d6a` | 136 | DP 声明与模板部件指针 |
| `controls/dev/PersonPicture/PersonPicture.idl` | `2a8c30e3824074adf4a7ca8238f307de8590283c` | 46 | 10 个 DP（含 `Contact`）；只读 `TemplateSettings` |
| `controls/dev/PersonPicture/PersonPictureTemplateSettings.h` | `80fb805c112d99aa5106bf8af92074eb6e1bf934` | 13 | `ActualInitials` / `ActualImageBrush` 两个载体 |
| `controls/dev/PersonPicture/PersonPictureAutomationPeer.cpp` | `60e636281541e844a97827a563e5ed46b2cfc716` | 26 | `GetAutomationControlTypeCore` 返回 `Text`；类名即类型名 |
| `controls/dev/PersonPicture/InitialsGenerator.cpp` | `7747fd1000a0db817a7ceba76c70b1b61199eb6f` | 584 | 显示名路径的全部：分类、拆分、括号剥离、首全字符 |
| `controls/dev/PersonPicture/InitialsGenerator.h` | `b06f4d3b551bdcac851d840b5adc1ab0af052d40` | 99 | 三个入口函数的声明 |
| `controls/dev/PersonPicture/Strings/en-US/Resources.resw` | — | — | `Person` / `Group` / 7 个复数桶 / `icon` / 两条 override 格式串 |

`PersonPicture.cpp` 行图：

| 行 | 函数 | 这一层对应 |
| --- | --- | --- |
| :26-85 | `LoadImageAsync` | **无**（联系人专用，见 §6 第 1 条） |
| :87-90 | `OnCreateAutomationPeer` | **无**（见 §6 第 3 条） |
| :92-106 | `OnApplyTemplate` | `FluentPersonPicture.OnApplyTemplate` `:252-274` |
| :108-122 | `GetInitials` | `:296-298` |
| :124-134 | `GetImageSource` | `:304` 起（只剩 `ProfilePicture`） |
| :136-183 | `UpdateIfReady` | `:300-350` |
| :185-216 | `UpdateBadge` | `:352-373` |
| :218-245 | `UpdateBadgeNumber` | `ShowBadgeNumber` `:394-415` |
| :247-267 | `UpdateBadgeGlyph` | `ShowBadgeGlyph` `:417-436` |
| :269-291 | `UpdateBadgeImageSource` | `ShowBadgeImage` `:438-459` |
| :293-366 | `UpdateAutomationName` | `:546-584` |
| :368-407 | `GetLocalizedPluralBadgeItemStringResource` | 不抄（en-US 七桶同串，见 §6 第 3 条） |
| :409-503 | `UpdateControlForContact` | **无**（联系人专用） |
| :505-534 | `OnPropertyChanged` | 每个 DP 的 `PropertyMetadata` 回调（`:86-138`） |
| :536-541 | `OnDisplayNameChanged` | `OnDisplayNameChanged` `:288-294` |
| :543-561 | `OnContactChanged` | **无** |
| :563-617 | `OnSizeChanged` | `:473-498` + `ApplyMetrics` `:500-544` |
| :619-625 | `OnUnloaded` | **无**（没有可取消的异步读） |

运行时面：`spike/ControlCensus`（26.11.0）读到 **163** 个公开具体 `Control` 派生类型，
`[OUTSTANDING] PersonPicture: no type with this name`。原始日志
`docs/astra/adaptation/s6t-person-picture-census.txt`（探针工程原先钉在 26.10.9，本批改为跟随
`$(JaliumPackageVersion)`，这份读数因此是运行时权威版本的第一手读数）。

## 2 键账：11 个上游键，这一层发 7 个

| 上游键 | 类型 | Default = Light | HighContrast | 消费点 | 这一层 |
| --- | --- | --- | --- | --- | --- |
| `PersonPictureForegroundThemeBrush` | 别名 → `TextFillColorPrimaryBrush` | 同左 | `SystemControlForegroundBaseHighBrush` | 样式 :5 | 发 |
| `PersonPictureEllipseBadgeForegroundThemeBrush` | 别名 → `TextOnAccentFillColorPrimaryBrush` | 同左 | 内联 `SolidColorBrush` `SystemColorButtonTextColor` | 模板 :71, :73 | 发 |
| `PersonPictureEllipseBadgeFillThemeBrush` | 别名 → `AccentFillColorDefaultBrush` | 同左 | 内联 `SolidColorBrush` `SystemColorButtonFaceColor` | 模板 :69 | 发 |
| `PersonPictureEllipseBadgeStrokeThemeBrush` | 别名 → `ControlFillColorTransparentBrush` | 同左 | 内联 `SolidColorBrush` `SystemColorButtonTextColor` | 模板 :69 | 发 |
| `PersonPictureEllipseFillThemeBrush` | 别名 → `ControlAltFillColorQuarternary` | 同左 | 别名 → `SystemColorHighlightTextColorBrush` | 样式 :6 | 发，但指向 `ControlAltFillColorQuarternaryBrush`（调色板里同名裸色是 `Color`，`Shape.Fill` 收不了；ModernWpf 同样替换） |
| `PersonPictureEllipseFillStrokeBrush` | 别名 → `CardStrokeColorDefaultBrush` | 同左 | `CardStrokeColorDefaultBrush`（未改指） | 样式 :7 | 发 |
| `PersonPictureEllipseBadgeStrokeOpacity` | `x:Double` | 1 | 1 | 模板 :69 | **不发** → 字面量 1 |
| `PersonPictureEllipseBadgeImageSourceStrokeOpacity` | `x:Double` | 1 | 1 | 模板 :55 | **不发** → 代码写 1 |
| `PersonPictureEllipseStrokeThickness` | `x:Double` | 1 | 1 | 样式 :8 | **不发** → 字面量 1 + `BorderThickness` 元数据回调 |
| `PersonPictureEllipseBadgeStrokeThickness` | `x:Double` | 2 | 2 | 模板 :69 | **不发** → 字面量 2 |
| `PersonPictureBadgeGridMargin` | `Thickness` | `0,-4,-4,0` | 同左 | 模板 :68 | 发 |

四行 `x:Double` 不发是量出来的限制（`adaptation/00` §S1-r）：这种行第一种拼法让整份字典解析失败，
第二种拼法解析成功但读回该类型的默认值。四个数在三套上游字典里**完全相同**（1 / 1 / 1 / 2），
所以写成字面量不丢任何一档主题的值；反过来，一条读回 0 的"已发布令牌"会让所有消费者看起来都正常。

高对比落点对照（上游 HC 字典 `_themeresources.xaml:31-40` vs `ThemeResources/HighContrast.map`）：

| 键 | 上游 HC | 本层 HC 实际落点 | 结论 |
| --- | --- | --- | --- |
| `PersonPictureForegroundThemeBrush` | `SystemControlForegroundBaseHighBrush` | `TextFillColorPrimaryBrush` → `SystemColorWindowTextColor` | 标准方案下同为窗口文字槽 |
| `PersonPictureEllipseBadgeForegroundThemeBrush` | `SystemColorButtonTextColor` | `TextOnAccentFillColorPrimaryBrush` → `SystemColorWindowTextColor` | **不同槽**（按钮文字 vs 窗口文字） |
| `PersonPictureEllipseBadgeFillThemeBrush` | `SystemColorButtonFaceColor` | `AccentFillColorDefaultBrush` → `SystemColorWindowColor` | **不同槽**（按钮面 vs 窗口底） |
| `PersonPictureEllipseBadgeStrokeThemeBrush` | `SystemColorButtonTextColor` | `ControlFillColorTransparentBrush` → `Transparent` | **不同**（上游画一圈按钮色描边，本层无描边） |
| `PersonPictureEllipseFillThemeBrush` | `SystemColorHighlightTextColorBrush` | `ControlAltFillColorQuarternaryBrush` → `SystemColorButtonFaceColor` | **不同槽**（高亮文字 vs 按钮面） |
| `PersonPictureEllipseFillStrokeBrush` | `CardStrokeColorDefaultBrush` | `CardStrokeColorDefaultBrush` → `SystemColorWindowTextColor` | 同键同槽 |

这是调色板层的既有形态（InfoBadge / ProgressRing / PipsPager 同样把 HC 重指压在别名下面），
不是这一层的静默等价；要逐键对齐上游 HC，得改 `HighContrast.map`，那会影响所有消费者。

`ThemeResources/PersonPicture.jalxaml` 里新增 7 行（6 个别名 + 1 条 Thickness），
`Styles/PersonPicture.jalxaml` 发布两条 Style（`DefaultPersonPictureStyle` + 隐式行），
行数账由 `Report-AstraResourceKeys.ps1` 的 `keys.md` 闸口打印，不在此预填。

## 3 基类与自有类型的理由

`PersonPicture` 在 26.11.0 里没有类型（§1 的 census 读数），因此没有可重模板的原生宿主：
运行时的任何一种原生控件都不画"圆形头像 + 首字母 + 角标"这一组。基类跟上游用 `Control`
（`PersonPicture.idl:9`），不是 `ContentControl`——上游没有内容槽，四个状态各自写自己的固定部件。

**公开 API 偏离**（不是风格问题，逐条有理由）：

1. 上游 10 个 DP，这一层 9 个：`Contact` 不声明。运行时没有
   `Windows.ApplicationModel.Contacts.Contact`，且本库同时目标 `net10.0` 与 `net10.0-windows`，
   声明它会让非 Windows 目标编不过。
2. `PreferSmallImage` 按上游声明（`idl:20`），但它是惰性的：上游只在联系人四档图片里选一档
   （`PersonPicture.cpp:436`），没有 `Contact` 就没有可选的集合。宿主直接设 `ProfilePicture`。
3. `PersonPictureTemplateSettings` 按上游发布（`ActualInitials` / `ActualImageBrush`，只读）。
   上游模板绑这两个值，本层模板由代码驱动，所以它们不是承重件；发布它们是因为它们是
   "控件算出了什么"的可读答案，测试读它不会把同一个来源断言两遍。
4. `DisplayState` 是这一层加的公开属性（`FluentPersonPictureDisplayState`，私有 setter）。
   上游把这四个判断藏在 `UpdateIfReady` 里不外露；这运行时的模板触发器要有一个可读属性，
   而 `DependencyPropertyKey` 不交回可绑定的属性。
5. 自动化名走 `AutomationProperties.SetName`，没有 `AutomationPeer`（见 §6 第 3 条）。

## 4 状态映射：4 个 CommonStates + 3 个 BadgeStates → 1 个属性 + 2 个触发器

| 上游状态 | 上游写的部件（`PersonPicture.xaml`） | 这一层 |
| --- | --- | --- |
| `Photo`（:22-26） | `PersonPictureEllipse.Fill` = `ActualImageBrush` | 代码写 `PersonPictureEllipse.Fill`；`DisplayState=Photo` |
| `Initials`（:28） | 无 setter | 代码写 `InitialsTextBlock.Text` = 首字母；`DisplayState=Initials` |
| `NoPhotoOrInitials`（:29-35） | 字体换 `SymbolThemeFontFamily` + `Text` = `E77B` | 触发器换字体 + 代码写 `E77B`；`DisplayState=NoPhotoOrInitials` |
| `Group`（:37-43） | 字体换 `SymbolThemeFontFamily` + `Text` = `E716` | 触发器换字体 + 代码写 `E716`；`DisplayState=Group` |
| `NoBadge`（:46） | 无 setter（`BadgeGrid` 初值 `Collapsed`） | `ShowNoBadge`：Collapsed + 清数字/字形 + 撤图片层 |
| `BadgeWithoutImageSource`（:47-51） | `BadgeGrid.Visibility=Visible` | `ShowBadgeNumber` / `ShowBadgeGlyph`：Visible + 写文本 |
| `BadgeWithImageSource`（:52-62） | Visible + `BadgingEllipse.Opacity=1` + `Fill`=新 `ImageBrush` | `ShowBadgeImage`：Visible + Opacity=1 + 复用刷子重指源 |

状态优先级照 `UpdateIfReady`（:136-183）：`IsGroup` > 有图 > 首字母非空 > 占位符。
图源照 `GetImageSource`（:124-134）：`ProfilePicture` 优先，本层没有联系人这一档。
徽标优先级照 `UpdateBadge`（:185-216）：图 > 数字非零 > 字形 > 无。
属性路由照 `OnPropertyChanged`（:505-534）：三个徽标属性 → `UpdateBadge`，`BadgeText` → 只刷自动化名，
`DisplayName` → 重算首字母并整体刷新，`ProfilePicture` / `Initials` / `IsGroup` → 整体刷新，
`PreferSmallImage` 什么都不做。`OnApplyTemplate` 先 `UpdateBadge` 再 `UpdateIfReady`（同 :101-105）。

两条上游怪癖按原样复现，不当缺陷修：

- `ShowBadgeImage` **不**清数字/字形文本（上游 :269-291 同样不清）。先数字后图片的徽章会把旧文本留在图片下面。
- 模板被应用到一块已经量过尺寸的控件时不会再有 `SizeChanged`。上游同样有这条盲区；
  这一层在 `OnApplyTemplate` 末尾补一次 `ApplyMetrics`（`:268-273`），代价是一次调用。

尺寸数学（`PersonPicture.cpp:563-617` → `FluentPersonPicture.cs:473-544`）：

| 上游 | 这一层 |
| --- | --- |
| 两轴都变 → 取 `min(NewSize.Width, NewSize.Height)`（:570-575） | `:479-483` |
| 只宽变 → 取宽（:577-580） | `:484-487` |
| 只高变 → 取高（:581-584） | `:488-491` |
| `Width = Height = 方值`（:587-590） | `:507-508` |
| 首字母字号 `max(1, Width × 0.42)`（:593-602） | `:510-514` |
| 徽标盘 `min(NewSize.Width, NewSize.Height) × 0.5`（:604-616） | `:516-532` |
| 徽标字号 `max(1, 盘 × 0.6)`（号码与字形各一份，:613-615） | `:534-543` |

注意徽标盘的基数是**事件自己的 `NewSize`**，不是被方形化之后的边长；`ApplyMetrics` 因此收两个参数
（`squareSize` / `badgeSize`），不重算。

**结构偏离**（都写在 `Styles/PersonPicture.jalxaml` 头部，这里只列事实）：

1. 两个 `VisualStateGroup` 变成代码 + 2 个模板触发器。只有 `Group` 与 `NoPhotoOrInitials` 需要触发器
   （换字体）；`Photo` / `Initials` / 三个徽标态都由代码写部件。
2. `FontFamily` setter（:11）不写：`ContentControlThemeFontFamily` 这一层不发布，`Typography.jalxaml`
   已经定了"界面字体归宿主"。
3. `AutomationProperties.AccessibilityView`（:14, :66, :71, :73）不写：运行时没有这个附加属性，
   写了会让整份字典解析失败。
4. `BorderThickness`（:8）写成字面量 1，因为 `PersonPictureEllipseStrokeThickness` 是 `x:Double`。
   控件仍把宿主设的 `BorderThickness` 复制到圆环的单个数字上（元数据回调），但单笔画只有
   **一个**数，所以四边不等的 `Thickness` 只取 `Left`（§6 第 9 条）。
5. `x:DeferLoadStrategy="Lazy"`（:67, :69, :70, :71, :73）全部去掉：延迟建件会让
   `OnApplyTemplate` 拿不到部件，而这层的一切都靠那几个指针。
6. `TextLineBounds="Tight"` 与 `IsTextScaleFactorEnabled="False"`（:66, :71）去掉：运行时 `TextBlock`
   没有这两个成员。
7. `SymbolThemeFontFamily` 不存在，两处字形字体直接写 `"Segoe Fluent Icons"`（本仓库惯例）。
8. 首字母 `Text` 由代码写，不绑 `TemplateSettings.ActualInitials`（:66）。属性仍然发布，理由见 §3 第 3 条。
9. 徽标图片刷由代码建（:56-60 是上游的 VisualState setter）。
10. `BackgroundEllipse` 带名（上游 :65 无名），因为 `Thickness` → `double` 的 TemplateBinding
    在这运行时静默失败，控件必须够得着部件才能写 `StrokeThickness`。
11. 徽标 `FontIcon`（:73）不写 `FontWeight`：26.11.0 的 `FontIcon` `DeclaredOnly` 公开成员只有
    `Glyph` / `FontFamily` / `FontSize`（`adaptation/s6t-person-picture-surface.txt`）。
    首字母与徽标数字的 `TextBlock` 仍写 `FontWeight`。

## 5 像素与读数

直接捕获（`PixelHarness.Render`，96×96 盒）：

| 读数 | 值 |
| --- | --- |
| 8×8 不透明绿 `#12AB34` 作 `ProfilePicture`，`UniformToFill` 铺进圆 | **6956 / 9216** 像素为绿（75.5%） |
| 其余像素 | 圆盖不住的四角 + 双线性边缘 |
| 同一盒、不设 `ProfilePicture`、只给显示名 | 绿色 **0**，`DisplayState=Initials` |

第二条是第一条的证伪腿：绿色只可能来自图片层。这条只到"照片画进了圆"，
**没有**到"首字母/字形/数字印出来了"——见下一条。

字形墨：本基座的两条捕获通路（`Render` 与整窗 `Host`）都拿不到任何字形墨
（`adaptation/00` §S1-r 第 3 条；#50 未结）。所以首字母、群组字形、占位符、徽标数字/字形
这几态的证据在树上：`Text`（或 `Glyph`）、`FontFamily`、`FontSize`、`Visibility`、
刷子身份与度量盒。`AstraPersonPictureTests` 的这些断言按这个退让写，不冒充像素。

圆环与徽标的填充色本批没有做像素断言：它们的证据是 `SolidColorBrush` / 别名指向的树级读数
（§2 的键账与 §6 的高对比表）。

## 6 Known Gaps

1. **没有 `Contact`，也没有异步图片路径。** `PersonPicture.idl:17` 声明 `Contact`，`PersonPicture.cpp:409-503` 从联系人读显示名与四种图片，`LoadImageAsync`（:26-85）与 `OnUnloaded` 的取消（:619-625）都随之缺失。本层只认 `ProfilePicture` + `DisplayName`。
2. **`PreferSmallImage` 是惰性的。** 它只在 `PersonPicture.cpp:436` 被读，用来在联系人的四档图片里选；没有联系人就没有可选的集合。属性保留（API 形状），行为没有。
3. **没有 AutomationPeer。** 上游 `PersonPictureAutomationPeer` 报 `ControlType.Text` 与类名；本层只写 `AutomationProperties.Name`。名称字符串是 en-US 字面量（`Person` / `Group` / `item` / `items` / `icon` / `BadgeText` 左右两式），没用资源表；上游七个复数桶在 en-US 里是同一个 "items"，所以本层的二选一对英文忠实，**对其他语言的复数规则不忠实**（阿拉伯语等）。上游自动化名在联系人名字之前会先看 `Contact.DisplayName`，本层没有这一支；显示名/首字母的优先级与上游一致（`Initials()` 只读显式属性，不读生成的缩写）。
4. **四行 `x:Double` 发不出去。** 1 / 1 / 1 / 2 写成字面量；四个数三套上游字典里相同，所以没有丢主题差，但宿主改不了这四个值（除非重模板）。
5. **`FontFamily` setter 不写。** 上游默认字体来自 `ContentControlThemeFontFamily`，这一层不发布这个键；宿主设的 `FontFamily` 仍通过 `TemplateBinding` 到达首字母与徽标数字（徽标字形固定字体）。
6. **高对比下 5 个别名里 3 个落点与上游不同**（逐键对照见 §2）：徽标前景是窗口文字而不是按钮文字、徽标底是窗口色而不是按钮面、圆环底是按钮面而不是高亮文字、徽标描边是 `Transparent` 而不是按钮文字；只有圆环描边同键同槽。这是调色板层的既有形态（InfoBadge / ProgressRing / PipsPager 同样把 HC 重指压在别名下面），不是这一层的静默等价；要逐键对齐上游 HC，得改 `HighContrast.map`，那会影响所有消费者。
7. **字形墨不可测。** §5 的退让；首字母、群组、占位符、徽标数字/字形都没有像素证据。
8. **圆环与徽标的填充没有像素断言。** 只有照片层做了直接捕获；`Background` / `BorderBrush` / 徽标盘的证据是刷子身份。
9. **`BorderThickness` 只支持四边相等。** 单笔画一个数，四边不等时取 `Left`；上游的 `Thickness`→`double` 绑定由框架做转换，本层没有转换。
10. **输入列为零。** 上游没有事件，样式设 `IsTabStop=False`；本层同样。这不等于指针通路已验。
11. **`DisplayState` 是本层新增的公开面。** 它不是上游 API；移除它会同时拆掉两个模板触发器。

## 7 四类证据

1. **构建**：串行闸口 `tools/Test-AstraGates.ps1` 的读数记在 `docs/astra/ROADMAP.md` 的
   PersonPicture 块里（不在此预填）。
2. **行为**：`tests/FluentJalium.Tests/AstraPersonPictureTests.cs`，17 个 `[Fact]` + 5 个
   `[Theory]`（39 行 `InlineData`）= 22 个方法 / 56 个用例。覆盖：9 部件身份、8 条默认 setter、
   `BorderThickness` 到达圆环、6 个别名逐条指向、Thickness 行可用、6 个自造名反向 theory、
   首字母路径 16 行（含汉/阿/希不生成、25 词上限、括号剥离）、显式 `Initials` 优先且不改大小写、
   图 > 首字母、组 > 图、无首字母落占位符、两个字形态的字体触发器与退态后绑定恢复、
   徽标优先级、数字 1/99/100/0/-4 五档、清徽标还原三层、42%/60% 与方形化、
   `TemplateSettings` 刷子重指不重建、自动化名 6 行 + 组/字形两态、`Contact` 缺席、
   `PreferSmallImage` 惰性、照片像素与证伪腿。
   这些是**结构性条数**，通过与否以闸口打印的那一行为准。
3. **视觉**：照片层 6956/9216 绿 + 无照片 0 绿（§5）；其余含字形墨的状态没有像素主张。
4. **硬件输入**：**零**（§6 第 10 条）。
