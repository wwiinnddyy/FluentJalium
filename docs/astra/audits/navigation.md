# NavigationView 九步出口审计（阶段 5 第七段，2026-09-20）

## 0 · 依据

- 上游：`microsoft-ui-xaml` @`19e3bdc3ccf3361393d623d3a5d2667cb8f33229`
  - `controls/dev/NavigationView/NavigationView_themeresources.xaml`，blob `aa3ff11b2c3128dd198d7140417594cfa6fe5c74`
    （ThemeDictionaries：Default 5-68、Light 71-134、HighContrast 137-200；度量行 203-265；左栏 presenter 样式 440-500；
    指示条 602）
  - `controls/dev/NavigationView/NavigationBackButton.xaml` 26-52（`NavigationViewButton*` 六行的真正消费者）
- 方法参照：`ModernWpf` @`23555a6c00623b2f80e67f20d7f1df49a1d28ad8`
  - `ModernWpf/ThemeResources/{Light,Dark,HighContrast}.xaml` 各发 52 条 `NavigationView*` 行（Light 1382 起、Dark 1379 起、
    HC 1357 起），三条指示条度量行它**没有**发、直接写死在模板里；
  - `ModernWpf.Controls/NavigationView/NavigationView.xaml:176`：左栏条目 `CornerRadius = {DynamicResource OverlayCornerRadius}`
    ——与上游 :447 同一把读法。两家权威在这条上完全一致，这是 §3 判定的根据。
- 运行时：NuGet Jalium.UI 26.10.9（不是隔壁源码树）。这是下文原始测量的基线；2026-11-25 的 26.11.0
  返回按钮键样式补批见 §12，不把旧读数倒写成新版本证据。

## 1 · 上游键清单（逐条数过，不是目测）

用脚本数 `x:Key=` 的出现次数：

| 位置 | 行数 | 内容 |
| --- | --- | --- |
| ThemeDictionaries / Default | 64 | 全部是 `<StaticResource>` 别名行，0 条 SolidColorBrush |
| ThemeDictionaries / Light | 64 | 与 Default **同名同目标**：按 (name → target) 排序后的多重集完全相等 |
| ThemeDictionaries / HighContrast | 64 | 名字集合与 Default 相同，目标改指 `SystemControl*` / `SystemColor*` |
| ThemeDictionaries 之外 | 63 | 40 条 `Thickness` + 20 条 `x:Double` + 3 条 `CornerRadius` |

两条结论直接影响本批的形状：

1. **Light 与 Default 完全同文**，所以本库发一份与主题无关的别名层就是忠实的转录，不需要复制两份（这正是
   `ThemeResources/ComboBox.jalxaml` 早就落地的判法）。高对比不是"另一份"，而是**同名改指**；我们的
   `ThemeResources/HighContrast.map` 已经在别名目标的下面把 `SubtleFillColorSecondaryBrush` 这类 token 重映射，
   所以"往下指一层"在高对比下自动跟上，不必抄第二块。
2. **63 条度量行里 20 条是 `x:Double`**，而本 reader 对 `x:Double`/`x:Int32`/`x:String` 资源行的实测行为是
   **整份字典炸掉**（`adaptation/00` S0-b 更正后的读数）。也就是说指示条那三个可读的名字（`Width` 3 / `Height` 16 /
   `Radius` 2，上游 220-222 且 602 行真的在消费它们）**在本运行时不可能成为资源行**，只能以字面量进模板。
   隔壁 TabView 批量的六条同类账、DataGrid 批量的 `ListAccentLowOpacity` 都是同一条锁。

## 2 · 差分：64 条别名行里落 26 条，38 条按组给理由

当前落地清单（`Styles/Navigation.jalxaml` 消费；§12 另补五个返回按钮状态别名与一个独立返回按钮背景别名）：
条目填充 8 名（`NavigationViewItemBackground{,PointerOver,Pressed,Disabled,Selected,SelectedPointerOver,SelectedPressed,SelectedDisabled}`）、
条目文字 8 名（同一套后缀的 `Foreground` 版）、宿主 3 名（`NavigationViewContentBackground`、
`NavigationViewContentGridBorderBrush`、`NavigationViewSelectionIndicatorForeground`）。

未落地的 38 条，按"为什么这里没有它"分组，**每条**都在
`AstraNavigationTests.A_row_this_control_does_not_build_is_not_published` 里被钉成"不得发布"（38 条别名 + 5 个读不动的度量名 = 43 例）：

| 组 | 条数 | 理由 |
| --- | --- | --- |
| `TopNavigationViewItem*` | 13 | 顶部导航条这一形态本控件根本不构建（无 top mode）。发一条没人读的名字只会显得可覆盖 |
| 条目 `BorderBrush*` | 12 | 上游左栏根是 `Grid`（:451），它不画边框：12 条里有 8 条别名到 `SubtleFillColorTransparentBrush`，另外 4 条 checked 版同属一个不存在的描边。描边厚度行 `NavigationViewItemBorderThickness`=1 也是这个不存在的面的 |
| `NavigationViewItem*Checked*`（bg 4 + fg 4） | 8 | 我们的 `FluentNavigationItem` 只暴露 `IsSelected`，没有 checked 态。上游那四条走的是 `NavigationViewItemPresenter` 的 Checked 视觉态，本类型没有那个状态 |
| `NavigationViewButtonBackgroundDisabled` | 1 | 上游返回按钮禁用态只写字形前景，不写背景；发布它只会成为死键。其余五个状态由 §12 的公开键样式消费 |
| 三条 pane 背衬（`DefaultPaneBackground`/`ExpandedPaneBackground`/`TopPaneBackground`） | 3 | 值分别是 `AcrylicInAppFillColorDefaultBrush`/透明/透明：那是**材质**，属于并行任务"材质参数与生效范围摸底"，本批不猜它的生效范围。 pane 现在落在 `SolidBackgroundFillColorBaseBrush` 上，差异记进 §6 |
| `NavigationViewItemIconBackground` | 1 | 别名到 `SystemControlTransparentBrush`，上游给图标盒用；我们的图标格是 `ContentPresenter`，没有可着的盒 |

度量行那边：`NavigationViewItemButtonMargin`（`4,2`，228）落地并被条目 `Margin` 消费，且断言"落在条目上"而不只是"声明在字典里"；
其余 39 条 `Thickness` 属于 top/overflow/auto-suggest/header 这些本控件没有的面；3 条 `CornerRadius` 是上游内容网格
（`8,0,0,0` 那一族）的形状，我们的卡片由自己的模板画。剩下 20 条 `x:Double` 全部以字面量进模板，本批把其中
6 个值和它们的落点对上号：36（条目 MinHeight）、40（图标列宽 / pane 按钮宽）、16（图标与指示条高）、48（compact 宽，
在代码侧 `CompactPaneLength` 默认值上）、3 与 2（指示条宽与圆角）。

## 3 · 结清一条自造名：`NavigationViewItemCornerRadius`

这条是本批存在的理由，也是 `ThemeResources/Metrics.jalxaml` 头注释里挂着的那笔欠账。实测：

- `git grep NavigationViewItemCornerRadius` 在 19e3bdc3c 的整个 `microsoft-ui-xaml` 里 **0 命中**；
- 上游左栏条目样式 `MUX_NavigationViewItemPresenterStyleWhenOnLeftPane`（:440-451）把 `CornerRadius` 设成
  `{ThemeResource OverlayCornerRadius}`；现代 WPF 权威（`NavigationView.xaml:176`）也是 `OverlayCornerRadius`；
- 我们发的那行是 `4`——**恰好等于 `ControlCornerRadius`**，也就是"ControlCornerRadius 的值穿了个导航的名字"。
  上游的 `OverlayCornerRadius` 是 8。

处理：撤名（`Metrics.jalxaml` 里那行删掉，字典数 48→49 但 `Metrics` 少一行），模板改读 `{StaticResource OverlayCornerRadius}`
（它是与主题无关的度量，不是调色板 token，所以 `StaticResource` 不违反"token 不得冻进 StaticResource"那条闸口）。
读回与像素各量一次：条目 `CornerRadius` 与模板 `Root` 边框的 `CornerRadius` 都等于 `OverlayCornerRadius`，
且断言它**不等于** `ControlCornerRadius`——这条会抓住"哪天又滑回 4"；被撤的名字由测试钉成"不得再发布"。

顺带一条同源发现：这条账不是"多写了个名字"，而是**一条视觉缺陷**——库里的侧栏条目圆角从 Astra 落地那天起就比 WinUI 少一半。
它属于用户点名的那一族问题（"有的这种控件，它的圆角好像都不对"），所以 §6 把它单列，而不是混在键清单里。

## 4 · 上游视觉态 → 本运行时触发器映射

上游是 `VisualStateManager` 的一态一 setter 块；这里是 `ControlTemplate.Triggers`，靠**声明顺序**决定谁赢，
所以映射表必须带顺序。左栏 presenter（:455-470 的 PointerStates / DisabledStates）对应：

| 上游态 | 本批写法 | 落点 |
| --- | --- | --- |
| Normal | 样式 setter | `Root.Background` ← `…Background`，父级 `Foreground` ← `…Foreground` |
| PointerOver | `Trigger IsMouseOver` | 同上 |
| Pressed | `Trigger IsPressed` | 同上 |
| Disabled | `Trigger IsEnabled=False` | 同上（本批新加填充；原先只有文字） |
| Selected（左栏即"选中就有 pill"） | `Trigger IsSelected` | 同上 |
| Selected+PointerOver | `MultiTrigger`（三个条件含 `IsEnabled=True`） | 两名分别指到 `…SelectedPointerOver` |
| Selected+Pressed | `MultiTrigger` | `…SelectedPressed` |
| Selected+Disabled | `MultiTrigger`（本批新增） | `…SelectedDisabled` |

**为什么这两格不是混合出来的**：`…BackgroundPressed`=Tertiary 而 `…BackgroundSelectedPressed`=Secondary，
即"在选中行上按下"会把填充**退回一档**；文字同理从 Primary 退到 Secondary。上游为每一对单独发一个名字，
就是在说这不是透明度可以合成出来的东西——所以必须两名两触发器，不能一条通用 alpha。

前景的落点是父级控件而不是某个 presenter：`ContentPresenter.Foreground` 在本运行时是哑写（`adaptation/00` S1-g
那条"前景要写在真的画字的东西上"），而控件自身 `Foreground` 的继承确实把字与图标一起带走了（Gallery 侧栏一直在用）。
图标是否被继承带走**没有量**，见 §6。

## 5 · 四类证据

- **构建**：串行闸口 `tools/Test-AstraGates.ps1`（本批末尾一次），`docs/astra/adaptation/s1k-navigation-raw.txt` 收了读数。
- **行为/结构**：`AstraNavigationTests` 81 例（4 例原有布局契约 + 74 例本批 + 2 例 #94 + 1 例 #95 的折叠开关字形）：
  19+1 条键逐名"已发布"、45+5 条逐名"不得发布"、别名**同一实例**（8 条 `Assert.Same`）、
  半径读回（条目 + 模板 `Root`，且 ≠ `ControlCornerRadius`）、`NavigationViewItemButtonMargin` 落到 `item.Margin`、
  指示条几何钉在动画器常数上（`NavigationIndicatorAnimator.RestingHeight` == 模板 16 == 上游行 16）、
  一个别名行跨主题变色（Light↔Dark 不同色，因为变的是目标）。
  写的时候踩到两条闸口外的账：见下面"两条 harness 读数"。
- **像素**：选中行相对未选中的**同一个色键增量** 8 220 px（`#EAEAEA` = SubtleFillColorSecondary 5.54% 叠在 pane 的
  `#F3F3F3` 上），阈值取 6 000；品牌绿 `#207245` 0 px；指示条那 1×8 那个点采样到的就是强调色刷的 RGB。
  #94 另加两条：实时换档把条目的墨交给图标（删掉交付那一行即红），图标自带前景时不被覆盖（去掉判据即红）。
- **视觉/Gallery**：`Catalog.json` 两条 `NavigationView`/`NavigationItem` 行改指本审计并补齐 gaps；
  Gallery 侧栏就是这个控件本身，`Test-AstraGallerySmoke.ps1` 跑 `navigation` 页干净关窗。

两条 harness 读数（都各花了一个周期，已写进 `adaptation/06`）：
`PixelHarness.Host()` 把主体挂到它自己的窗口上，所以走过 `Build()` 的元素再走 `Host()` 会抛
"The logical child already has a parent"；而**第一次** `Host()` 的读数与后续不同源（同一对捕获在两次运行里
分别量到 30 054 与 16 624 个变化像素，差在窗体背衬自己还没稳），所以本批的像素断言只用**单色键增量**，
不用整张直方图差值。

## 6 · Known Gaps（不声称）

1. **hover / press 零真输入证据**：状态格子只能量到"触发器在位且写在对的要素上"，指针进出的实际帧没有采过
   （并行任务 #13 还没通）。
2. **圆角只量到属性，没量到像素**：`Root` 边框的 `CornerRadius` 读回 8，8 DIP 圆角在角上真的把填充留出去了，
   这一条没有采样（`PixelAt` 的角点采样在下一批补，宁可不写也不猜）。
3. **图标是否跟着前景状态变色**：条目前景换档时图标不重着色这条已经读到像素并修掉了（#94，见 §10），
   pane 折叠开关那枚字形是同一处的残留，本批量到 168 px 并接上（§11）；仍未读的是 hover / pressed 状态下
   图标跟不跟标签一起变（§10 与 §11 的测点都只覆盖 Light↔Dark），高对比档下跟不跟同样没量——
   页闸那三档跑的是静态挂载，看不见这类只在活树上浮现的缺陷。
4. **pane 背衬是纯色不是亚克力**：上游 `NavigationViewDefaultPaneBackground`=`AcrylicInAppFillColorDefaultBrush`；
   本批不接（材质摸底未做），差一层透明/模糊。
5. **高对比未测**：本层的别名向下指到 `HighContrast.map` 已重映射的 token，但导航这一族在 HC 下的读数一次都没量。
6. **没有 top mode**（§2 那 13 条 `TopNavigationViewItem*` 键就是这个面）；
   分组头与分隔线已在 §13 落地，内建设置项已在 §14 落地，返回按钮实例已在 §15 落地。
   条目也没有 `IsChecked`，所以 8 条 checked 键在这个类型上没有对应状态。
7. **虚拟化/超长列表**：本控件是 `StackPanel` 摆条目，没有回收路径，条目多了会全部实例化。
8. **20 条 `x:Double` 度量值是字面量**，不是可覆盖的行；换主题不能改它们，应用侧也覆盖不了。

## 9 · 仍是自有类型（带读数的判断）

运行时 26.10.9 有 `Jalium.UI.Controls.NavigationView`（普查 `adaptation/01:92-95`：`style=False render=False
parts=0`；`s0y-outstanding-names.txt:16`：`templateLock=Void:null-or-void`，16 个自声明属性），也就是
**类型在、样式与部件树不在**。因此"换成原生重模板"省不下任何事——整棵模板照样要自己写，还要另外量清那 16 个
属性的契约，而这一棵树的每一格都已经由 `FluentNavigationView` 量过、并且是 Gallery 侧栏正在用的那条路径。

本批按这个判断继续用自有类型。`Catalog.json` 的 `parity` 因此不再写 `own-type`（legend 对它的措辞是"Jalium
没有这个原生类型"，这句在 NavigationView 上不成立），改写 `audited`，并把这条判断连它的读数写在 §9，
而不是留在标签里当结论。

## 10 · 用户可见缺陷 #94：实时换档时侧栏图标不重新着色

用户报的现象：浅色下侧栏图标不是黑的，切到深色这些图标还是黑的。两边都对上了，只是方向相反——
**图标停在它第一次落笔那一档的墨上**，标签照常换，图标不动。

读数分三层，各占一类证据：

1. **解析层（不是缺陷）**：从派生类调 `GetEffectiveForeground()`，在一棵活树上挂载 Light、翻 Dark、再翻回 Light，
   三次读到的都是**当前档**的刷（`#E4000000` / `#FFFFFFFF` / `#E4000000`），而图标自己的 `Foreground` 一直是
   `<null>`（`spike/NavIconRecolor/probe-ink.log`）。也就是说框架那条"沿视觉树上溯到某个 `Control` 的 `Foreground`"
   是通的，答案一直是对的。
2. **像素层（缺陷在这）**：进程内 `RenderTargetBitmap` 看不见它——它重跑一遍渲染，拿到的永远是当前档。
   只有抓屏能回答"用户看见什么"。`spike/NavIconRecolor/shoot.ps1` 把 Gallery 的起始档钉在开窗之前，
   再在活窗口上翻档，两次抓屏按图标列（物理 x 349-415、y 200-610，只有 pane 底色、选中胶囊与字形墨）数颜色：

   | 腿 | pane 底色 | 字形墨 | 判读 |
   |---|---|---|---|
   | 无修法：Light 起手、未翻档 | `#F3F3F3` 21567 | `#1A1A1A` 463 | 挂载时是对的 |
   | 无修法：同一窗口实时翻到 Dark | `#202020` 21563 | `#030303` 463、`#0B0B0B` 129 | **深色 pane 上一片黑墨** |
   | 有修法：Light → Dark | `#F3F3F3` / `#202020` | `#1A1A1A` 463 → `#FFFFFF` 545 | 跟档 |
   | 有修法：Dark → Light | `#202020` / `#F3F3F3` | `#FFFFFF` 545 → `#1A1A1A` 463 | 跟档 |

   早一版脚本把起始档放在 `window.Show()` 之后才应用，于是首帧是 Dark，六枚图标全部量到 `#FFFFFF` 636 落在
   `#F3F3F3` 的 pane 上——同一个缺陷的反方向。两条腿的计数逐行对得上（`545 / 127 / 119 / 103 / 91 / 89`），
   这说明量的确实是同一批像素。
3. **机制**：`IconElement` 只在**自己**的 `Foreground` 变化时 `InvalidateVisual()`；换档改的是条目的属性，
   图标没有属性变化就没有重绘，屏幕上留着上一次落笔的墨。所以修法不是"补一次 `InvalidateVisual()`"，
   而是把条目的墨交给图标的 `Foreground`——这条运行时里只有"值变了"这一条路既换值又标脏，而且留下一个
   读得到的值给回归事实（`Controls/IconInk.cs` 的 `Apply`，由 `FluentNavigationItem.OnIconChanged` 调用；
   #95 把这处抽成两个宿主入口都走得通的公共接线，见 §11）。图标自带前景时不覆盖：
   那是本地值，上游也让它优先。

突变见证（`spike/NavIconRecolor/mutate.py` + `teeth95.sh`，四条图标事实各自只被自己的突变弄红，读数在
`mut-95.log`）：交付那一行换成空块 → 只有换档那条红，报 "the pane icon carries `<null>` while its item moved to
`#E4000000`"；去掉"图标自带墨"的判据 → 只有保留那条红（`Expected: SolidColorBrush(#FF336699) / Actual:
SolidColorBrush(#E4000000)`）。每一腿都打印测试工程输出目录里 `FluentJalium.dll` 的 sha1 并断言它与上一腿不同，
证明跑的就是重建后的那份；腿与腿之间先跑一次不突变的基线（四条图标事实全绿），突变构建失败则整腿作废。
这两条在 #95 把机制搬进 `IconInk` 之后重跑过一遍——见证要对着出货的那段代码，不是对着它搬家前的位置。

一条踩过的坑要留字：第一次做这个 A/B 时只 `dotnet build src/FluentJalium` 再用 `dotnet test --no-build` 跑，
测试进程加载的还是上一版 `FluentJalium.dll`，突变根本没进被测进程，于是把一条有牙的事实读成了哑的。
要刷新生效的是**测试工程**的构建，且必须有"消费到的 DLL 变了"的见证。

## 11 · #95：同一处缺陷在侧栏还剩一枚，别处还有六枚宿主（2026-09-23）

§10 结的是**条目图标**这一枚。把同一把尺子（`spike/NavIconRecolor/census.sh`：起始档钉在开窗前，同一活窗口翻档，
前后两张抓屏逐像素比"两边都近黑 / 两边都近白"的冻结墨）铺到 Gallery 全部 13 页，读数记在三份文件里：
`spike/NavIconRecolor/census-before.log`（本批接线剪掉后重测）、`census-after.log`（接上"走视觉树"那一版后重测，
那一版没出货）、`census-route-b.log`（接上出货那一版后重测——下表"接上之后"那一列引的就是这一份）：

| 读数 | 剪掉接线 | 接上之后 | 那是谁 |
|---|---|---|---|
| 每一页都是 168 px，桶位 x 0..59 / y 0..59+60..119 | 168 | **0** | pane 折叠开关那枚 `GlobalNavButton` 字形——它是**外壳**的，所以 13 页都带着它，不是 13 个缺陷 |
| `command-bar` 额外 519 px，桶位 y 480..539 三格 | 687（=168+519） | **0** | 应用条那一排的 `AppBarButton` 图标墨 |
| 其余 11 页 | 只有那 168 | **0** | 没有第二种冻结墨 |

三条要说清的界限：

1. **折叠开关是 #94 的残留**，不是新缺陷形状：同一个 `IconElement`、同一处"上溯给值、不给重绘"。
   它在 `Styles/Navigation.jalxaml` 的模板里，是枚 `SymbolIcon`，修法就落在标记上——
   `Foreground="{Binding Foreground, RelativeSource={RelativeSource AncestorType=Button}}"`。
   这条绑定有事实（`The_pane_toggle_glyph_carries_the_button_ink_through_a_live_switch`，去掉那行即红）。
2. **普查的读者是"这一页上有没有不跟档的墨"，不是"这一族有没有接线"**。菜单族三处与 `TabView` 一处接的是同一条
   附着通路，但它们在普查里**一个像素都没露过面**（弹层静止时是关着的；页签图标那页量到的冻结集合是空的）。
   所以那四处只有"机制同样成立 + 与已量宿主同一条码路"的依据，没有各自的像素读数——本条按 #92 立的"不外推"处理，
   写进 Known Gaps。
3. **普查抓的是整屏**，谁盖在窗口上都算墨。三次大数读数（一轮 `settings` 33755、一轮 `surfaces` 28325 + 131、
   出货那一版 `motion` 的 light-in-both 1200）都不重演，而 168 与 519 每次都精确重演；`frozen.ps1` 因此加了
   `-Mask`/`-Crop`，把最脏那个桶的图块留成文件，下次再出现大数就能看而不是猜。`motion` 那一枚一开始连图块都没有：
   裁块只定位 dark-in-both 的桶，而它落在 light-in-both 那一组——补上 light 的桶与裁块后连测两轮 `motion` 各 `0 0`
   （`motion-light.log`），并用 `-Light 0` 把那条新路跑出读数，确认"复测读回 0"不是"新路没跑"。这三次读数不计入
   任何宿主的主张，也不当成本批修好了什么——它们是 #47/#90 那一族"只在某一次跑里现身"的又一个成员。

接线本身还有一处不是像素的账，而且它换过一回。第一版走的是视觉树：附着属性只有一个（`IconInk.Source`），挂在包住
图标的要素上，宿主 `Loaded` 之后广度优先把墨交给身下每一枚 `IconElement`。串行闸口的套件步把它拦下了——
`AstraGateTests` 那条结构闸按 AGENTS.md 的三条禁令把 `VisualTreeHelper` 整个挡在库外（`spike/NavIconRecolor/gate-95.log`，
管道在套件步红并停在那里）。改法不是放宽那条闸，而是换成 `IconInk.Carrier` + `IconInk.Icon` 这一对普通绑定：
不需要"找到元素"，也就没有树可走。换完反而把原来只能写进 Known Gap 的那一条解决了——**子树落过之后才换上去的图标
没人补交墨**现在有人交了，而且钉了一条事实：
`An_icon_swapped_onto_the_host_after_it_was_built_is_handed_the_ink_too`（把回调改成"只认第一个值"即红，
而首帧那条宿主事实照旧绿，`mut-95b.log` 的 `onceonly` 腿）。

## 12. 26.11.0 公开返回按钮键样式补批（2026-11-25）

本批不改变 `FluentNavigationView` 的组合树，只补 NavigationView 模板可以直接消费的公开表面：

- `NavigationBackButtonNormalStyle` / `NavigationBackButtonSmallStyle` 均以原生 `Button` 为目标；
  normal 为 40×36、16 字号、`E72B`、`Margin=4,2`，small 只把 margin 改为 `4,2,0,2`。
  **40×36 这个声称直到 §15 才真的落地**：本运行时的 `Button` 回答 `MinWidth=60`，压过 `Width=40` 的 setter，
  在窗格里排出来是 60 DIP。上游不设 MinWidth（它依赖基样式不强加），本层必须显式 `MinWidth=0`。
  原先那条测试只断言 `button.Width` 这个**设置值**、且把约束建成 40×36（正好夹住），所以从没量到这件事。
- `NavigationView_themeresources.xaml:63-68` 的六个 `NavigationViewButton*` 别名中，返回按钮实际消费的五个逐名落到同名 token；
  `NavigationViewButtonBackgroundDisabled` 保留不发布，因为上游返回按钮禁用态只写字形前景。
  `NavigationBackButton_themeresources.xaml:5` 的 `NavigationViewBackButtonBackground` 单独落到
  `SubtleFillColorTransparentBrush`。因此主文件 64 条别名中发布 26 条、保留 38 条；本字典另有 1 条返回按钮背景。
- 状态由模板触发器映射：PointerOver / Pressed 同时写背景与字形前景，Disabled 只写字形前景；不能为了
  “每个键都有人读”而给返回按钮硬加禁用填充。

运行时没有 `AnimatedIcon` / `AnimatedBackVisualSource`，因此用 16 DIP `FontIcon` 的 fallback 字形代替整个动画图标。
不声称 pointer/pressed 动画、RTL 图标镜像或 `AnimatedIcon.State`。`FontFamily` 用上游 fallback 的
“Segoe Fluent Icons”字面量；`NavigationBackButtonWidth/Height` 两个 `x:Double` 仍按本运行时限制落在样式字面量。

行为测试逐条断言六个别名与目标刷同实例、两个键样式 TargetType/BasedOn、40×36 与 margin、`E72B`、
16 DIP 字形、正常/禁用前景和禁用时仍透明的背景。**没有像素断言、真实指针、触摸或硬件键盘证据**；
§15 起 `FluentNavigationView` 已组合返回按钮，这些键有了视图内的消费者；仍不代表完整 WinUI 返回动画。


## 13. 窗格分组头与分隔线（2026-11-29）

`MenuItems` / `FooterMenuItems` 从 `Collection<FluentNavigationItem>` 改成 `Collection<object>`，
与 WinUI 的 `MenuItems` 是对象列表同形：分组头与分隔线和目标共用一份顺序，但不可选中。
`FluentNavigationItemCollection.ValidateNewItem` 现在要求 `UIElement`，并保留"已有父亲/已有 Owner 就先摘下来"那条。
视图侧 `AllItems()` 只取 `FluentNavigationItem`（选择、键盘遍历、指示条都只认目标），
新增 `AllContent()` 与 `DetachContent()` 处理非目标内容。

### 两条键落地，一条自有类型，理由是实测

发布 `NavigationViewItemHeaderForeground` → `TextFillColorSecondaryBrush`、
`NavigationViewItemSeparatorForeground` → `DividerStrokeColorDefaultBrush`
（上游 `NavigationView_themeresources.xaml:46-47` / `:112-113`；HC 的 `:178-179` 指向
`SystemColorWindowTextColor` / `SystemControlForegroundBaseHigh`，而 `HighContrast.map` 已经把这两个目标
送到同一处，所以向下别名一层就到 HC，不需要第二份块）。§2 的保留名单从 40 条降到 38 条，
`A_row_this_control_does_not_build_is_not_published` 从 45 例降到 43 例。

**两个原生类型在这个运行时行为不同，这是量出来的不是假设：**

| 类型 | 基类 | 模板 | 视觉子元素 |
|---|---|---|---|
| `NavigationViewItemSeparator` | `Control` | 建 | 1（`SeparatorLine` 活） |
| `NavigationViewItemHeader` | `ContentControl` | **存而不用** | **0** |
| `FluentNavigationHeader`（自有） | `NavigationViewItemHeader` | 建 | 1（`HeaderText` 活） |

根因：`ContentControl` 默认走**直接内容管理**，模板被绕过；`UseTemplateContentManagement()`
（`ContentControl.cs:348`，protected）把 `_hasExplicitContentManagement` 置真才走模板。
原生 `NavigationViewItem` 在 ctor 里调了它（`NavigationViewItem.cs:210`），header/separator 没有。
`IsEnabled` 置真再 `ApplyTemplate()` 也是 0 → 0，与禁用无关。

**这条规则后来在 GroupItem 批里被量得更准，见 `adaptation/05-native-control-vacuum.md` §H**：
普通 `ContentControl` 与 `GroupItem` 赋模板后同样不建部件，它们那 1 个视觉子元素是**无名的直接内容 TextBlock**，
不是模板部件——所以「有子元素」不等于「模板建了」。`UsesDirectContent`（protected bool）可以用探针子类读回，
赋模板后仍是 True；参考树 `ContentControl.cs:388` 那个「赋模板自动切换」在 26.11.0 上**不存在**。
永久测试：`AstraFrameworkNameResolutionTests.A_content_control_without_the_opt_in_stores_a_template_it_never_builds`。

所以 `FluentNavigationHeader` 是**为这一行调用存在的自有类型**，符合"只在证明了行为缺口时加自有控件"。
原生 header 的 Astra 行因此**只发属性**（Foreground/IsEnabled/IsTabStop/MinHeight/HorizontalContentAlignment），
模板挂在自有类型上——给原生行发模板就是发死行。
`AstraNavigationTests.The_native_header_stores_a_template_it_never_builds_and_the_separator_does_not`
把这条缺口钉住，防止日后有人把自有类型"简化"掉。

### 形状与适配

- 分隔线用 `Border` 不用上游的 `Rectangle`：1 DIP Rectangle 在本运行时印不出东西（Divider 批已量）。
  Height 1、Margin `0,3,0,4` 取自上游 `NavigationViewItemSeparatorHeight`(:223) 与 `NavigationViewItemSeparatorMargin`(:247)。
- header 的 40 DIP 内格、`16,0` 边距、文字 `0,-1,0,-1`、14/SemiBold/NoWrap 取自上游 `InnerHeaderGrid`(:565)
  与 `NavigationViewItemHeaderTextStyle`(:1080-1085)。`x:Double`/`Thickness` 行按既有理由以字面量进模板。
- header 的 `IsEnabled=False` 是上游的，但本运行时会用 `TextDisabled` 名回答禁用控件的前景色，
  所以模板里 `TextBlock.Foreground` 显式 `TemplateBinding`；测试钉的是它解析到 secondary 那个**同一实例**，
  且**不等于** `TextFillColorDisabledBrush`。
- 上游 `PaneStates` / `DisplayModeStates` 视觉态组不转录（本运行时没有 VSM）：紧凑窗格由
  `FluentNavigationView.SetContentCompact` 整个收起 header，分隔线保留（它仍然分隔图标列）。

### 验收

`AstraNavigationTests` **91 条全绿**，其中本批新增 8 条：顺序保留、非目标不可选中且不是键盘停点、
紧凑收起 header 保留 separator、header 保住 secondary 行、原生 header 缺口对照、
分隔线是 1 DIP 的 Border 且落在 divider stroke 上、移除内容不动选择、两条新键发布而 top-mode 那条仍不发布。
Catalog 三条（`NavigationViewItemHeader` / `FluentNavigationHeader` / `NavigationViewItemSeparator`），
Gallery navigation 页新增一台 320×260 的样例窗格与中英目录。

### 两条验收自身的教训（都是这批红过之后改的）

1. **缺口对照那条必须把模板显式喂进去，否则它是平凡真。** 第一版把模板从原生行挪走之后，
   断言顺手改成了 `Assert.Null(native.Template)` + 0 子元素——可模板为 null 时**任何**控件都是 0 子元素，
   这条断言于是证明不了"存而不用"，自有类型的理由也就没了牙。现在同一份 `ControlTemplate` 实例
   分别喂给原生类型与自有子类：原生 `Template` 非 null 仍 0 子元素，子类建出 `HeaderText`；
   另起一个裸原生 header 断言已发布的行确实只给属性。
2. **`PreviewKeyDown` 会把焦点提示闸门拨到进程级「开」，且没人拨回来。**
   `FocusVisualManager` 在 `UIElement.PreviewKeyDownEvent` 上注册了类处理器，
   Tab/方向键/Home/End/PgUp/PgDn 一律 `SetShowFocusCues(true)`（`FocusVisualManager.cs:94-125`），
   只有 `PreviewMouseDown` 会置回 false，而 `ShowFocusCues` 是只读的。
   本批的键盘遍历走的正是 PreviewKeyDown（视图自己挂的就是这个事件），于是把闸门留给了后面的测试：
   `AstraFocusVisualTests.A_pointer_press_keeps_keyboard_focus_without_raising_the_ring`
   在**指针按下之前**就断言 0 个 adorner，读到 2 个而红。
   既有 flyout 测试发的是 `Keyboard.KeyDownEvent`，绕过那个预览处理器，所以以前全跑是绿的——
   **同一件事换个路由事件名就会污染全进程**，这是本批实测出来的。
   修法是在该测试的 `finally` 里用一个**游离的** `Border` 发 `PreviewMouseDown` 把闸门拨回去
   （在窗格里按会选中目标，所以不能用窗格内的元素）。
   A/B 已做：只跑导航+焦点两个类，改前 1 红/109 绿（13 秒复现），改后连同 ComboBox 共 182 条全绿。
3. **新增一条 `TemplateBinding` 前景行会撞全库普查。**
   `AstraForegroundAuditTests.The_attribute_shape_names_exactly_the_keys_the_layer_publishes`
   数的不是导航这一族，而是**整层**"控件把自己的墨带进模板、不点名任何键"的行数。
   header 模板里那句 `Foreground="{TemplateBinding Foreground}"` 让它从 12 变 13，
   而这条断言是确定性的（与上面两条不同，单独跑也红）。已按实测把 12 改成 13 并在注释里点名新增的是哪一行。
   **加这类行时必须同时更新它**，否则门禁红的地方离改动很远。

### 仍不声称

- Known Gap: top mode 的横向 header 边距与竖分隔线未构建，`TopNavigationViewItemSeparatorForeground` 等行仍保留不发布。
- Known Gap: 设置项与返回按钮实例仍未组合进 `FluentNavigationView`。
- Known Gap: 原生 `NavigationViewItemHeader` 的直接内容管理缺口只由自有子类绕过，上游类型本身仍不建模板；本层不改框架。
- Known Gap: header/separator 这一族在 HighContrast 下的实测读数一次都没量，只靠别名向下指到已重映射的 token。
- Known Gap: 字形墨像素受 #50 限制，header 文字与分隔线都只有几何/刷实例读数，没有字形像素证据。
- Known Gap: 真实鼠标/触摸/笔/键盘未验；键盘遍历那条用的是合成路由事件。

## 14. 内建设置项（2026-11-29）

`IsSettingsVisible`（bool，默认 **true**，与 WinUI 同）+ 只读 `SettingsItem`。
上游在代码里创建它、追加到 footer 源之后（`NavigationView.cpp:866-907`），本层照做：
ctor 里建一个 `FluentNavigationItem`（Content/ToolTip "Settings"、`SymbolIcon Symbol=Setting`），
`Owner` 指向视图但**不进任何公开集合**，`RefreshItems` 末尾把它补到 footer 面板最后。
`FluentNavigationSelectionChangedEventArgs` 增加 `IsSettingsSelected`，与上游同形。

### 五条判断

1. **它必须在 `DefaultStyleKey` 之前创建。** 第一版放在之后，当场 22 条红：
   设 `DefaultStyleKey` 会应用隐式样式 → `OnApplyTemplate` → `RefreshItems` → `SyncSettingsItem`，
   而那时字段还是 null，`UIElementCollection.Add(null)` 抛 `ArgumentNullException`。
   **构造期顺序是这条的承重墙**，不是风格问题。
2. **不进集合，所以 `SynchronizePanel` 每次都会把它摘掉**，由 `SyncSettingsItem` 补回。
   把它塞进 `FooterMenuItems` 会让宿主能删掉它、也能把它移到中间，而上游它是视图自己的。
3. **`Owner` 常驻**，于是 `ValidateNewItem` 那条"已有 Owner 就先摘下来"顺带禁止宿主把它加进
   `MenuItems`/`FooterMenuItems`——不需要第二条规则。
4. **隐藏时若它正被选中，必须清选择**，否则留下一个不在屏上的孤儿选中项。
5. **`AllItems()`/`AllContent()` 都带上它**，所以选择同步、键盘遍历（End 落在它上面）、
   紧凑态与指示条都自动覆盖；键盘遍历本来就按 `IsVisible` 过滤，隐藏时自然跳过。

### 字形与文案

`Symbol.Setting = 0xE713`，实测 ink 317（`spike/GlyphInkProbe/glyph-ink-symbol.csv:23`），不是凭记忆写的码点。
标签与 ToolTip 是英文字面量，与视图自己的 "Collapse navigation"/"Expand navigation" 同一处理；
上游经宿主本地化，本层不接（记进缺口）。

### Gallery

主壳 `NavigationRoot` **显式 `IsSettingsVisible="False"`**：它按 Catalog 页面导航，
`OnNavigationChanged` 对映射不到页面的项直接 return，留着设置项就是一个"选中了但什么都不显示"的死目标。
库默认仍是 WinUI 的 true；样例窗格（320×300）演示它，并把它写进说明文案。

### 验收

`AstraNavigationTests` **98 条全绿**（本批新增 7 条）：footer 末尾且不进集合、
点击路径 + `IsSettingsSelected` 事件形状、隐藏摘除并清选择、End 落点与紧凑态、
加进公开集合被拒、字形是实测的 Setting、实例唯一且 DP 只读。
发导航键那条在 `finally` 里拨回焦点提示闸门（§13 教训 2）。

### 仍不声称

- Known Gap: 设置项的标签与 ToolTip 是英文字面量，未接宿主本地化。
- Known Gap: 上游设置项在 top mode 下的位置与溢出行为未构建（top mode 本身没有）。
- Known Gap: 设置项在 HighContrast 下的读数未量。
- Known Gap: 真实鼠标/触摸/笔未验；点击走的是自动化 peer 的 Invoke，键盘走合成路由事件。
- Known Gap: 字形墨像素受 #50 限制，Setting 图标只有码点与实测 ink 表读数，没有本批的像素证据。

## 15. 返回按钮实例：一个「已发布」的键原来没落地（2026-11-29）

`IsBackButtonVisible`（bool，默认 **false**）+ `IsBackEnabled`（bool，默认 false）+ `BackRequested` 事件。
模板第 0 行改成横向 `StackPanel`，`PART_BackButton` 排在 `PART_PaneToggle` 左边，
样式直接点 §12 已发布的 `NavigationBackButtonNormalStyle`——那五个 `NavigationViewButton*` 状态别名
从此有了**视图内**的消费者，而不只是一个可覆盖的公开命名样式。

### 四条判断

1. **默认 Collapsed 而不是 Hidden**：Hidden 仍会占掉 toggle 旁边那 40 DIP，把窗格第一行与下面的图标列错开。
   默认收起时它 `ActualWidth` 为 0，像素腿因此不动。
2. **`IsBackButtonVisible` 是 bool，不是上游的三态 `Auto`**。上游的 Auto 对着导航返回栈解析，
   而这个控件没有返回栈；提供 Auto 就等于提供一个永远解析不出来的档位。差异记进缺口，不假装对齐。
3. **视图不导航**：点击只发 `BackRequested`，「返回」是什么意思由宿主决定。测试钉它**不动选择**。
4. **模板重建要拆钩子**：`ReleaseTemplateParts` 里 `_backButton.Click -= OnBackClicked` 并置 null，
   与 toggle 同一条规矩。

### 顺带修掉一个「已发布但没落地」的声称

本批第一次量 `ActualWidth` 就红了：样式设 `Width=40`，排出来却是 **60**。
诊断读数 `width=40 min=60 actual=60`——**本运行时的 `Button` 回答 `MinWidth=60`**，压过了 Width setter。
上游 `NavigationBackButton.xaml` 不设 MinWidth（它依赖基样式不强加），所以这是必须显式做的适配：
命名样式补 `MinWidth=0`。

§12 那条测试为什么没抓到：它只断言 `button.Width` 这个**设置值**，而且把约束建成 40×36——
正好夹住排列，MinWidth 再大也量不出来。**牙现在放在视图内那条**（`Showing_the_back_button_composes_the_published_normal_style`
量 `ActualWidth==40`，修前红 60、修后绿），§12 那条改为直接钉 `MinWidth==0` 这条适配行。
（把独立按钮建在 200 宽约束下会被拉伸到 200，那不是这个样式的账，所以牙不放在那里。）

### 验收

`AstraNavigationTests` **102 条全绿**（本批新增 4 条）：默认收起且不占宽、
显示时点的是已发布命名样式且字形为实测 `E72B`、`IsBackEnabled` 到达按钮且禁用时保持透明填充、
点击只发 `BackRequested` 不动选择且重新显隐后仍是同一个已接线的实例。
Gallery 样例窗格开启返回按钮并加一条「已请求返回」读数（中英登记）。

### 仍不声称

- Known Gap: `IsBackButtonVisible` 是 bool，上游三态 `Auto` 未提供（本控件没有导航返回栈）。
- Known Gap: 字形是 `E72B` 的 `FontIcon` fallback；运行时没有 `AnimatedIcon`/`AnimatedBackVisualSource`，返回动画、RTL 镜像与 `AnimatedIcon.State` 均未声称。
- Known Gap: 返回按钮在 HighContrast 下的读数未量。
- Known Gap: 真实鼠标/触摸/笔未验；点击走自动化 peer 的 Invoke。
- Known Gap: 字形墨像素受 #50 限制，`E72B` 只有码点与样式读数，没有本批的像素证据。
- Known Gap: 返回按钮与 top mode 的组合位置未构建（top mode 本身没有）。
