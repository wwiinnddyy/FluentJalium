using FluentJalium.Localization;

namespace FluentJalium.Gallery;

/// <summary>
/// Every user-visible string the Gallery shows, in both languages.
/// </summary>
/// <remarks>
/// <para>
/// The English half of each pair is the literal the page already declares - in <c>MainWindow.jalxaml</c> for markup
/// text, in <c>MainWindow.jalxaml.cs</c> for the report lines and the generated menu, command bar and tab labels.
/// <see cref="TextSweeper"/> matches on that literal, so this file is the translation index rather than a second
/// copy of the copy: a string that leaves the page without leaving here shows up in
/// <see cref="UiText.MissingChinese"/> and fails the coverage test.
/// </para>
/// <para>
/// Technical identifiers stay in English on purpose - token names, control type names, resource keys, enum members,
/// file paths and version numbers are the vocabulary the rest of the documentation is written in, and translating
/// them would break every cross-reference in <c>docs/astra</c>. The prose around them is translated.
/// </para>
/// <para>
/// A string with no letters in it is an icon code point rather than prose, and the coverage test skips those.
/// </para>
/// </remarks>
internal static class GalleryText
{
    /// <summary>Registers every Gallery string. Idempotent.</summary>
    public static void Register()
    {
        RegisterShell();
        RegisterOverview();
        RegisterTokens();
        RegisterMaterials();
        RegisterMotion();
        RegisterButtons();
        RegisterInputs();
        RegisterSelection();
        RegisterCollections();
        RegisterNavigation();
        RegisterSurfaces();
        RegisterStatus();
        RegisterMenus();
        RegisterCommandBar();
        RegisterRibbon();
        RegisterSettings();
        RegisterRuntimeText();
    }

    private static void RegisterShell()
    {
        Add("FluentJalium  /  Gallery", "FluentJalium  /  画廊");
        Add("{0} · {1}", "{0} · {1}");
        Add("Explore familiar Windows controls, built on Jalium.", "探索熟悉的 Windows 控件，构建于 Jalium 之上。");
    }

    private static void RegisterOverview()
    {
        Add("FluentJalium", "FluentJalium");
        Add("Astra", "Astra");
        Add("A shared design language", "一套共享的设计语言");
        Add("Try the controls, navigate with a keyboard, and switch themes while your input stays in place.",
            "试用这些控件、用键盘导航，并在切换主题时保持输入状态不变。");
        Add("Start exploring", "开始探索");
        Add("Buttons and selection", "按钮与选择");
        Add("Pointer, pressed, disabled, selected, and focus states.",
            "指针、按下、禁用、选中与焦点状态。");
        Add("Navigation that follows you", "随你而动的导航");
        Add("Resize the window and watch the shared selection indicator.", "调整窗口尺寸，观察共享的选中指示器。");
        Add("Every page scrolls through this host. Scroll the box to see the bar.",
            "每一页都通过这个宿主滚动。滚动方框即可看到滚动条。");
        Add("Scroll this box. The bar appears only while it is needed.", "滚动这个方框。滚动条只在需要时出现。");
        Add("Shown resting; hover is not wired here.", "以静止状态显示；此处未接入悬停。");
        Add("Solid flyout surface, 1px stroke, 320 DIP cap", "实色浮出层表面、1px 描边、320 DIP 上限");
        Add("Cards are Borders with a fill and a stroke.", "卡片是带填充与描边的 Border。");
        Add("The three fills share the same 1 DIP stroke.", "三种填充共用同一条 1 DIP 描边。");
    }

    private static void RegisterTokens()
    {
        Add("Tokens", "令牌");
        Add(
            "{0} palette tokens resolved, {1} painted, none missing.",
            "{0} 个调色板令牌已解析，{1} 个已绘制，无缺失。");
        Add("{0} of {1} tokens painted; unresolved: {2}", "已绘制 {1} 个令牌中的 {0} 个；未解析：{2}");
        Add("Every brush token the gallery paints with. An unresolved token leaves a hole and is named below.",
            "画廊使用的全部画刷令牌。无法解析的令牌会留下空洞，并在下方列名。");
        Add("Switch the theme on Settings and come back: the whole grid follows.",
            "在设置页切换主题再回来：整个网格都会跟随。");
    }

    private static void RegisterMaterials()
    {
        Add("Materials", "材质");
        Add("SolidBackgroundFillColorBaseBrush  →  LayerFillColorDefaultBrush (#80FFFFFF)",
            "SolidBackgroundFillColorBaseBrush  →  LayerFillColorDefaultBrush（#80FFFFFF）");
        Add("CardBackgroundFillColorDefaultBrush (#B3FFFFFF) with CardStrokeColorDefaultBrush (#0F000000) on its edge",
            "CardBackgroundFillColorDefaultBrush（#B3FFFFFF），边缘为 CardStrokeColorDefaultBrush（#0F000000）");
        Add("Alpha fills shown as nested layers: base, layer, then card.",
            "透明度填充以嵌套层展示：基底、层、卡片。");
        Add("The same stroke reads darker over the base than over the card.",
            "同一条描边在基底上比在卡片上更深。");
    }

    private static void RegisterMotion()
    {
        Add("Motion", "动效");
        Add("Beat", "触发");
        Add("ControlFasterAnimationDuration", "ControlFasterAnimationDuration");
        Add("ControlFastAnimationDuration", "ControlFastAnimationDuration");
        Add("SplitViewPaneAnimationOpenDuration", "SplitViewPaneAnimationOpenDuration");
        Add("{0} = {1}", "{0} = {1}");
        Add("{0} unresolved", "{0} 未解析");
        Add("reduce motion on", "减少动效：开");
        Add("reduce motion off", "减少动效：关");
        Add("Press Beat to run three animation durations side by side.",
            "按「触发」并排运行三个动画时长。");
        Add("The reduce-motion switch is on the Settings page.", "「减少动效」开关在设置页。");
    }

    private static void RegisterButtons()
    {
        Add("Buttons", "按钮");
        Add("Choose the emphasis that matches an action.", "选择与动作相称的强调级别。");
        Add("Emphasis", "强调");
        Add("Click a button to see its action in the live output below.", "点击按钮，动作会显示在下方实时输出中。");
        Add("Standard", "标准");
        Add("Accent", "强调");
        Add("Subtle", "轻淡");
        Add("Disabled", "禁用");
        Add("The rest of the family", "这一族的其余成员");
        Add("Toggle", "切换");
        Add("Checked", "选中");
        Add("Three state", "三态");
        Add("Click, drag, or press Space to toggle.", "点击、拖动或按空格键切换。");
        Add("Repeat", "重复");
        Add("Hold the repeat button to see it fire.", "按住重复按钮看它连续触发。");
        Add("Repeat button fired {0} times.", "重复按钮已触发 {0} 次。");
        Add("Split", "拆分");
        Add("More", "更多");
        Add("Left half acts, right half opens.", "左半部分执行，右半部分展开。");
        Add("Split primary action ran {0} time(s).", "拆分按钮的主操作已执行 {0} 次。");
        Add("Split flyout opened - the left half did not run.", "拆分按钮的浮出层已展开——左半部分未执行。");
        Add("Split flyout closed.", "拆分按钮的浮出层已关闭。");
        Add("Drop-down opened; IsExpanded={0}.", "下拉已展开；IsExpanded={0}。");
        Add("Drop-down closed; IsExpanded={0}.", "下拉已关闭；IsExpanded={0}。");
        Add("Disabled split", "禁用的拆分按钮");
        Add("Disabled text field", "禁用的文本框");
        Add("This field is disabled", "此字段已禁用");
        Add("Use Tab to move between buttons and Space or Enter to activate the focused action.",
            "用 Tab 在按钮间移动，用空格或 Enter 激活当前焦点上的动作。");
        Add("Navigation that follows you", "随你而动的导航");
        Add("Hyperlink", "超链接");
        Add("Keyboard", "键盘");
        Add("{0} button activated. Total actions: {1}.", "「{0}」按钮已激活。累计操作：{1} 次。");
        Add("Toggle, repeat and hyperlink buttons. The three-state toggle cycles off, on, mixed; mixed looks like off.",
            "切换、重复与超链接按钮。三态切换在关、开、混合间循环；混合态看起来与关闭态相同。");
        Add("Only the left half of a split button acts; the divider and chevron open the flyout.",
            "拆分按钮只有左半部分执行动作；分隔线与箭头打开浮出层。");
    }

    private static void RegisterInputs()
    {
        Add("Inputs", "输入");
        Add("Edit text, choose a value, and adjust native controls.", "编辑文本、选择数值，并调整原生控件。");
        Add("Display name", "显示名称");
        Add("Astra", "Astra");
        Add("You can press Enter here", "在此处按 Enter 即可");
        Add("Only the number of password characters is shown in the output.", "输出中只显示密码字符的数量。");
        Add("Quantity", "数量");
        Add("Blueberry", "蓝莓");
        Add("Number boxes", "数字框");
        Add("Compact spinners", "紧凑的微调按钮");
        Add("Tick marks and a disabled slider", "刻度与禁用的滑块");
        Add("Suggested text", "建议文本");
        Add("Fruit", "水果");
        Add("Focus and selection", "焦点与选择");
        Add("Focused", "已聚焦");
        Add("Independent options, a single choice, and a list.", "多个独立选项、单选，以及一个列表。");
        Add("Check boxes", "复选框");
        Add("Show a preview", "显示预览");
        Add("Include details", "包含详细信息");
        Add("Three-state option", "三态选项");
        Add("Unchecked", "未选中");
        Add("Radio buttons", "单选按钮");
        Add("Comfortable", "宽松");
        Add("Compact", "紧凑");
        Add("Radio button list", "单选按钮列表");
        Add("Transport", "出行方式");
        Add("Two columns", "两列");
        Add("Train", "火车");
        Add("Ferry", "轮渡");
        Add("Tram", "有轨电车");
        Add("Cycle", "自行车");
        Add("On foot", "步行");
        Add("Bus", "公交车");
        Add("Radio list choice: {0}.", "单选列表选择：{0}。");
        Add("Radio list choice: none.", "单选列表选择：无。");
        Add("Combo boxes", "组合框");
        Add("Window side", "靠窗一侧");
        Add("Aisle side", "靠走道一侧");
        Add("Left", "左侧");
        Add("Right", "右侧");
        Add("Note", "备注");
        Add("Apply values", "应用数值");
        Add("Reset", "重置");
        Add("Input values reset.", "输入数值已重置。");
        Add("Density choice: Comfortable.", "密度选择：宽松。");
        Add("Density choice: Compact.", "密度选择：紧凑。");
        Add("This text box wraps at its width and grows within its line limits.",
            "此文本框按宽度换行，并在行数限制内增高。");
        Add("Date and time", "日期和时间");
        Add("Choose a date or time; the readout follows selection.",
            "选择日期或时间；读数会随选择更新。");
        Add("Date", "日期");
        Add("Select date", "选择日期");
        Add("Time", "时间");
        Add("Select time", "选择时间");
        Add("Disabled date", "禁用的日期");
        Add("Disabled time", "禁用的时间");
        Add("Not selected", "未选择");
        Add("Date: {0} · Time: {1}", "日期：{0} · 时间：{1}");
        Add("Calendar and color", "日历和颜色");
        Add("Choose a day or adjust a color with the native controls.",
            "使用原生控件选择日期或调整颜色。");
        Add("Selected day: {0}", "所选日期：{0}");
        Add("Color: {0}", "颜色：{0}");
        Add("Rich text", "富文本");
        Add("Edit the document, then undo to restore its original formatting.",
            "编辑文档后撤销，可恢复原有格式。");
        Add("Astra notes", "Astra 笔记");
        Add("Rich text keeps character formatting while you edit and undo.",
            "编辑和撤销时，富文本会保留字符格式。");
        Add("Rich text changed: {0} characters.", "富文本已更改：{0} 个字符。");
        Add("The four number boxes share the implicit style. The compact spinner opens on keyboard focus.",
            "四个数字框共用隐式样式。紧凑框的微调按钮在键盘聚焦时展开。");
        Add("Type in the first box to open the suggestion list.", "在第一个框中输入即可展开建议列表。");
        Add("The first slider uses the implicit style.", "第一个滑块使用隐式样式。");
        Add("Generated radio buttons with a header; the check box switches to two columns.",
            "带标题的生成式单选按钮；勾选后切换为两列。");
        Add("Each combo uses the implicit style.", "每个组合框都使用隐式样式。");
    }

    private static void RegisterSelection()
    {
        Add("Selection", "选择");
        Add("List selection", "列表选择");
        Add("First", "第一项");
        Add("Second", "第二项");
        Add("List selection: {0}.", "列表选择：{0}。");
        Add("List view", "列表视图");
        Add("List view selection: {0}.", "列表视图选择：{0}。");
        Add("Go to Overview", "转到概览");
        Add("Go to Settings", "转到设置");
        Add("Toggle pane", "切换窗格");
        Add("Selector bar", "选择栏");
        Add("Home", "主页");
        Add("Documents", "文档");
        Add("Settings", "设置");
        Add("Select with a click, touch, Enter, Space, or the arrow keys.", "使用点击、触摸、Enter、空格或方向键进行选择。");
        Add("Navigation pane expanded.", "导航窗格已展开。");
        Add("Navigation pane compact.", "导航窗格已收起。");
        Add("Tab view", "选项卡视图");
        Add("Add button", "添加按钮");
        Add("Select first", "选中第一个");
        Add("Document", "文档");
        Add("Icon", "图标");
        Add("No close", "不可关闭");
        Add("Disabled", "禁用");
        Add("New tab", "新建标签页");
        Add("Tab {0}", "标签页 {0}");
        Add("Added by the + button as {0}.", "由 + 按钮添加，序号 {0}。");
        Add("{0} closed; {1} left.", "「{0}」已关闭；剩余 {1} 个。");
        Add("{0} selected.", "已选中「{0}」。");
        Add("Nothing selected.", "未选中任何项。");
        Add("Document selected.", "已选中「文档」。");
        Add("Pips pager", "页码点导航器");
        Add("Vertical", "垂直");
        Add("Hide the arrows", "隐藏箭头");
        Add("Next page", "下一页");
        Add("Page 1.", "第 1 页。");
        Add("Only a disabled row dims; disabling the list does not reach the cells.",
            "只有禁用的行会变暗；禁用整个列表不会作用到单元格。");
        Add("Expand a node with the chevron; each level indents by 16 DIP.",
            "用箭头展开节点；每级缩进 16 DIP。");
        Add("Click a column header to sort.", "点击列标题排序。");
        Add("The first column is the tree; expanding here is API-driven.",
            "第一列是树列；此处的展开由 API 驱动。");
        Add("The line under the strip stops at the selected tab.", "选项卡条下方的线在选中的选项卡处停下。");
        Add("A tab icon takes a 16 DIP column in the header.", "选项卡图标在标题中占 16 DIP 的一列。");
        Add("This tab has no close button.", "此选项卡没有关闭按钮。");
        Add("A disabled tab keeps its resting fill.", "禁用的选项卡保留静止填充。");
        Add("Click a tab to select it, Ctrl+Tab to move the selection, or the arrow keys to move focus. " +
            "Closing raises a request; the tab stays until the page removes it.",
            "点击选项卡选中，Ctrl+Tab 移动选择，方向键移动焦点。关闭只会发出请求；在本页移除之前选项卡仍保留。");
        Add("Ten pages in a five-pip window. The arrows move one page and disable at the ends; clicking a pip selects it.",
            "五点窗口中的十页。箭头每次移动一页并在两端禁用；点击页码点即可选中。");
        Add("Drag the width slider to collapse the head of the path behind the ellipsis.",
            "拖动宽度滑块，把路径开头收进省略号之后。");
    }

    private static void RegisterCollections()
    {
        Add("Collections", "集合");
        Add("Non-virtualizing layouts and the native items pipeline.", "非虚拟布局与原生条目管线。");
        Add("Stack layout", "堆叠布局");
        Add("Uniform grid", "均匀网格");
        Add("Flow layout", "流式布局");
        Add("Items repeater", "条目重复器");
        Add("Items view", "条目视图");
        Add("{0} items selected.", "已选中 {0} 个条目。");
        Add("{0} items selected; {1} invoked.", "已选中 {0} 个条目；已调用「{1}」。");
        Add("Item one", "条目一");
        Add("Item two", "条目二");
        Add("Item three", "条目三");
        Add("Item four", "条目四");
        Add("Item five", "条目五");
        Add("Item six", "条目六");
        Add("{0} elements prepared.", "已准备 {0} 个元素。");
        Add("Every item is realized; this foundation does not recycle viewport elements.",
            "每个条目都会实例化；此基础实现不回收视口元素。");
    }

    private static void RegisterNavigation()
    {
        Add("Navigation", "导航");
        Add("Adaptive pane", "自适应窗格");
        Add("One moving indicator", "一个会移动的指示器");
        Add("The selection marker stays with the active page until a destination is activated.",
            "在某个目标被激活之前，选中标记会一直留在当前页面上。");
        Add("Keyboard focus, selection, and the adaptive pane.", "键盘焦点、选择与自适应窗格。");
        Add("Move between menu and footer items to see the indicator settle.", "在菜单项与页脚项之间移动，观察指示器落定。");
        Add("Resize below 800 DIPs or use the pane toggle.", "把窗口缩到 800 DIP 以下，或使用窗格切换按钮。");
        Add("Native tabs", "原生选项卡");
        Add("The native strip keeps its selected content and indicator.", "原生选项卡条保留其选中内容与指示器。");
        Add("Back button", "返回按钮");
        Add("Pane headers and separators", "窗格分组头与分隔线");
        Add("Library", "库");
        Add("Pane selection: {0}.", "窗格选中：{0}。");
        Add("Top pane", "顶部窗格");
        Add("Top pane selection: {0}.", "顶部窗格选中：{0}。");
        Add("Top mode is a separate host, not a rotated left pane: the destinations run across a horizontal strip and the indicator travels along it.",
            "顶部模式是独立的宿主，而不是旋转过的左侧窗格：目标横向排成一条，指示器沿着它移动。");
        Add("Overflow into a flyout is not implemented, and LeftCompact and LeftMinimal are not offered.",
            "溢出到浮出层尚未实现，也不提供 LeftCompact 与 LeftMinimal。");
        Add("Back requested.", "已请求返回。");
        Add("Back not requested yet.", "尚未请求返回。");
        Add("A header and a separator share the item order. Neither is a destination: arrow keys step over them, and the compact pane collapses the header while the separator stays. The built-in Settings item trails them and is a destination.",
            "分组头与分隔线和条目共用同一份顺序。两者都不是目标：方向键会跨过它们，紧凑窗格收起分组头而保留分隔线。内建的「设置」项排在它们后面，它是一个目标。");
        Add("The named styles use a static back glyph.", "这两个命名样式使用静态返回字形。");
        Add("Two-pane view", "双窗格视图");
        Add("Navigation pane", "导航窗格");
        Add("Content pane", "内容窗格");
        Add("Two-pane mode: {0}.", "双窗格模式：{0}。");
        Add("Resize the window to switch between wide, tall, and single-pane modes.",
            "调整窗口大小，在宽、高和单窗格模式之间切换。");
        Add("Split view", "拆分视图");
        Add("Display mode", "显示模式");
        Add("Overlay", "覆盖");
        Add("Inline", "内联");
        Add("Compact overlay", "紧凑覆盖");
        Add("Compact inline", "紧凑内联");
        Add("Split view: {0}; pane open.", "拆分视图：{0}；窗格已打开。");
        Add("Split view: {0}; pane closed.", "拆分视图：{0}；窗格已关闭。");
        Add("Annotated scroll bar", "标注滚动条");
        Add("Scroll content", "滚动内容");
        Add("Scroll offset: {0}.", "滚动偏移：{0}。");
        Add("Offset {0}", "偏移 {0}");
        Add("Pager control", "分页控件");
        Add("Input", "输入方式");
        Add("Pages", "页数");
        Add("Auto", "自动");
        Add("ComboBox", "ComboBox");
        Add("NumberBox", "NumberBox");
        Add("Button panel", "按钮面板");
        Add("Infinite", "无限");
        Add("Hide edge buttons", "隐藏边缘按钮");
        Add("Keep first and last pages", "保留首页和末页");
        Add("Switch inputs without losing the selection. Infinite mode removes the total and last-page button.",
            "切换输入方式不会丢失选中页。无限模式会隐藏总页数和末页按钮。");
    }

    private static void RegisterSurfaces()
    {
        Add("Surfaces", "表面");
        Add("Base surfaces", "基础表面");
        Add("WinUI 3 styling · Jalium layout, input, and rendering", "WinUI 3 样式 · Jalium 的布局、输入与渲染");
        Add("Cards", "卡片");
        Add("Expander", "展开器");
        Add("Weekly digest", "每周摘要");
        Add("State inside the body survives a collapse", "主体内的状态在折叠后依然保留");
        Add("Collapsed.", "已折叠。");
        Add("Group box", "分组框");
        Add("Display options", "显示选项");
        Add("Choose how compact the list appears.", "选择列表的紧凑程度。");
        Add("Compact spacing", "紧凑间距");
        Add("Comfortable spacing", "宽松间距");
        Add("The header uses display type; the options stay at body size.", "标题使用展示字号，选项保持正文字号。");
        Add("Grid splitter", "网格分隔条");
        Add("Details", "详细信息");
        Add("Drag the divider, or focus it and use the arrow keys.", "拖动分隔条，或聚焦后使用方向键。");
        Add("Group item", "分组项");
        Add("Section header", "章节标题");
        Add("Visual content", "可视内容");
        Add("String content receives the default header template; visual content stays direct. This runtime does not generate GroupItem containers for grouped ItemsControl data.",
            "字符串内容使用默认头部模板；可视内容保持直接呈现。本运行时不会为分组的 ItemsControl 数据生成 GroupItem 容器。");
        Add("Native base controls", "原生基础控件");
        Add("Label, Frame and Page use the implicit styles.", "Label、Frame 和 Page 使用隐式样式。");
        Add("Frame content", "帧内容");
        Add("Page content", "页面内容");
        Add("Info bar", "信息栏");
        Add("Weekly digest ready", "每周摘要已就绪");
        Add("Informational", "信息");
        Add("Success", "成功");
        Add("Warning", "警告");
        Add("Error", "错误");
        Add("Show again", "再次显示");
        Add("Closable", "可关闭");
        Add("Nothing closed yet.", "尚未关闭任何内容。");
        Add("IsOpen=true again.", "IsOpen 已重新置为 true。");
        Add("Info bar closed.", "信息栏已关闭。");
        Add("Content dialog", "内容对话框");
        Add("Three buttons", "三个按钮");
        Add("Two buttons", "两个按钮");
        Add("Only Cancel", "仅取消");
        Add("Default is primary", "默认项为主操作");
        Add("Full size", "全尺寸");
        Add("Nothing shown yet.", "尚未显示任何内容。");
        Add("Dialog closed: {0}.", "对话框已关闭：{0}。");
        Add("Teaching tip", "教学提示");
        Add("Show the tip", "显示提示");
        Add("Point from the right", "从右侧指出");
        Add("Point at nothing", "指向空处");
        Add("Tail", "尖角");
        Add("Both buttons", "两个按钮");
        Add("Not shown.", "未显示。");
        Add("Divider", "分隔线");
        Add("Two lines of type, one rule between them.", "两行文字，中间一条分隔线。");
        Add("Containers, dialogs and tips.", "容器、对话框与提示。");
        Add("The body holds any content.", "主体可以容纳任意内容。");
        Add("Click the header, or Tab to the expander and press Space.", "点击标题，或按 Tab 聚焦展开器后按空格。");
        Add("Each severity paints its own icon and text colours.", "每种严重级别绘制各自的图标与文字颜色。");
        Add("Pick a button layout; the dialog is created when you click.", "选择按钮布局；对话框在点击时创建。");
        Add("The tail follows the chosen edge.", "尖角跟随所选边缘。");
        Add("Preferred sides that do not fit fall back to one that does.", "放不下的首选方向会回退到放得下的方向。");
    }

    private static void RegisterStatus()
    {
        Add("Status", "状态");
        Add("Command surfaces", "命令表面");
        Add("Ready", "就绪");
        Add("Saved", "已保存");
        Add("Native item panels keep their own layout.", "原生条目面板保留其布局。");
        Add("Progress bar", "进度条");
        Add("Progress ring", "进度环");
        Add("Ring: 40 of 100.", "进度环：100 中的 40。");
        Add("40 of 100.", "100 中的 40。");
        Add("Indeterminate", "不确定");
        Add("Progress: indeterminate.", "进度：不确定。");
        Add("Progress: determinate.", "进度：确定。");
        Add("{0} of {1}.", "{1} 中的 {0}。");
        Add("InfoBadge", "信息徽章");
        Add("Balanced", "平衡");
        Add("In review", "评审中");
        Add("In progress", "进行中");
        Add("Blocked", "已阻塞");
        Add("Ready to ship", "可以发布");
        Add("Rating control", "评分控件");
        Add("Person picture", "个人头像");
        Add("Initials, a photograph, a group, a number badge, a glyph badge, and a name with no letters to shorten.",
            "首字母、照片、群组、数字徽标、字形徽标，以及一个没有字母可缩写的名字。");
        Add("Retro", "复古");
        Add("Relaxed", "放松");
        Add("Progress, badges, rating and icons.", "进度、徽章、评分与图标。");
        Add("Drag the slider to move the fill. Indeterminate holds the block still on this runtime.",
            "拖动滑块移动填充。不确定态在本运行时保持方块静止。");
        Add("Determinate, indeterminate, 64 DIP, and inactive.", "确定、不确定、64 DIP 与未激活。");
        Add("The first four badges carry icons or dots; the last two carry values.", "前四个徽章带图标或圆点；后两个带数值。");
        Add("Click or drag a star to rate; the samples cover a half star, read-only, ten stars and disabled.",
            "点击或拖动星形评分；示例涵盖半星、只读、十星与禁用。");
        Add("Symbol, font and path icons at several sizes.", "多种尺寸的符号、字体与路径图标。");
        Add("A 1 DIP rule in the palette's divider colour.", "一条 1 DIP 的分隔线，取调色板的分隔线颜色。");
    }

    private static void RegisterMenus()
    {
        Add("Menus", "菜单");
        Add("A bar with commands", "带命令的菜单栏");
        Add("View", "视图");
        Add("Help", "帮助");
        Add("No bar item opened yet.", "尚未展开任何菜单栏项。");
        Add("Flyout and context menu", "浮出层与上下文菜单");
        Add("Open the flyout", "打开浮出层");
        Add("Open the context menu", "打开上下文菜单");
        Add("Nothing chosen yet.", "尚未选择任何项。");
        Add("Flyout closed.", "浮出层已关闭。");
        Add("Rename", "重命名");
        Add("Archive", "归档");
        Add("Show read receipts", "显示已读回执");
        Add("Share with", "共享给");
        Add("Team channel", "团队频道");
        Add("Direct link", "直接链接");
        Add("Delete", "删除");
        Add("Copy path", "复制路径");
        Add("Open containing folder", "打开所在文件夹");
        Add("Properties", "属性");
        Add("Menu bars, flyouts and context menus.", "菜单栏、浮出层与上下文菜单。");
        Add("Both bars follow the theme; item highlights and check marks are drawn by the framework.",
            "两条菜单栏都跟随主题；项高亮与勾选标记由框架绘制。");
        Add("The flyout opens beside the button; its items support hover, disable and check.",
            "浮出层在按钮旁展开；其条目支持悬停、禁用与勾选。");
    }

    private static void RegisterCommandBar()
    {
        Add("Command bar", "命令栏");
        Add("A bar with commands", "带命令的菜单栏");
        Add("Open the overflow", "打开溢出区");
        Add("Compact the buttons", "紧凑化按钮");
        Add("Show the labels", "显示标签");
        Add("Clear the check", "清除勾选");
        Add("Nothing invoked yet.", "尚未调用任何命令。");
        Add("Save", "保存");
        Add("Bold", "加粗");
        Add("Share", "共享");
        Add("No icon", "无图标");
        Add("Version history", "版本历史");
        Add("A disabled bar button answered a click.", "一个禁用的命令栏按钮响应了点击。");
        Add("Primary commands, overflow, and a compact layout.", "主命令、溢出区与紧凑布局。");
        Add("Labels hidden.", "标签已隐藏。");
        Add("Labels shown.", "标签已显示。");
        Add("Use the buttons below to open the overflow, compact the bar, and clear the check.",
            "用下方按钮打开溢出区、紧凑化命令栏并清除勾选。");
    }

    private static void RegisterRibbon()
    {
        Add("Ribbon", "功能区");
        Add("Paste", "粘贴");
        Add("Keep source", "保留源格式");
        Add("Find", "查找");
        Add("File", "文件");
        Add("Option", "选项");
        Add("New", "新建");
        Add("Segoe UI", "Segoe UI");
        Add("Calibri", "Calibri");
        Add("Ribbon button invoked.", "已调用功能区按钮。");
        Add("Ribbon toggle checked.", "功能区切换钮已勾选。");
        Add("Ribbon toggle unchecked.", "功能区切换钮已取消勾选。");
        Add("Ribbon check checked.", "功能区复选框已勾选。");
        Add("Ribbon menu item invoked.", "已调用功能区菜单项。");
        Add("Ribbon split option invoked.", "已调用功能区拆分钮选项。");
        Add("Ribbon application item invoked.", "已调用功能区应用程序菜单项。");
        Add("Each row wears the Fluent surface of the control it derives from. The shell, tab and group hosts carry no style: their colour setters move no pixels.",
            "每一行都套用其派生自的控件的 Fluent 表面。外壳、选项卡与分组宿主没有样式：它们的颜色 setter 推不动任何像素。");
    }

    private static void RegisterSettings()
    {
        Add("Settings", "设置");
        Add("Change the Gallery appearance while keeping control state.", "在保持控件状态的同时更换画廊外观。");
        Add("Appearance", "外观");
        Add("Theme", "主题");
        Add("Choose a theme or follow Windows.", "选择主题或跟随 Windows。");
        Add("Light", "浅色");
        Add("Dark", "深色");
        Add("Use system setting", "使用系统设置");
        Add("Accent color", "强调色");
        Add("Apply one accent across actions and selection.", "用一个强调色贯穿所有动作与选择。");
        Add("Default", "默认");
        Add("Blue", "蓝色");
        Add("Violet", "紫色");
        Add("Green", "绿色");
        Add("Motion", "动效");
        Add("Reduce motion", "减少动效");
        Add("Windows animation preferences are also respected.", "同时也会尊重 Windows 的动画偏好设置。");
        Add("Replay page entrance", "重放页面入场动效");
        Add("Restore appearance", "恢复外观");
        Add("Appearance restored to system theme and default accent.", "外观已恢复为系统主题与默认强调色。");
        Add("Theme: {0}.", "主题：{0}。");
        Add("Accent: {0}.", "强调色：{0}。");
        Add("Reduce motion set to {0}.", "减少动效已设为 {0}。");
        Add("Page entrance replayed.", "页面入场动效已重放。");
        Add("Page shown immediately because motion is reduced.", "因已减少动效，页面立即显示。");
        Add("Settle navigation immediately, skip the page entrance, and set the three animation durations to zero.",
            "让导航立即落定、跳过页面入场，并把三个动画时长设为零。");
    }

    private static void RegisterRuntimeText()
    {
        // Catalog page titles. The navigation item carries the same word in the markup, and one registration
        // serves both because the catalog keys on the English.
        Add("Overview", "概览");

        // Shared control captions that several pages draw on.
        Add("Bars", "进度条");
        Add("Copy", "复制");
        Add("Icons", "图标");
        Add("Open", "打开");
        Add("Owner", "负责人");
        Add("Password", "密码");
        Add("ScrollViewer", "ScrollViewer");
        Add("Seat", "座位");
        Add("Secondary", "次要");
        Add("Tertiary", "第三层");
        Add("ToolTip", "工具提示");
        Add("Archived", "已归档");
        Add("Ticket office", "售票处");
        Add("Unavailable option", "不可用选项");

        // Readouts and report lines built in code.
        Add("Ready. Choose a control to try it.", "就绪。选择一个控件来试用。");
        Add("Output cleared. Choose a control to try it.", "输出已清空。选择一个控件来试用。");
        Add("Live output", "实时输出");
        Add("Clear", "清除");
        Add("Profile", "配置文件");
        Add("Open the list and choose a profile.", "展开列表并选择一个配置文件。");
        Add("Notifications", "通知");
        Add("Volume", "音量");
        Add("Profile: {0}.", "配置文件：{0}。");
        Add("Volume: {0}%.", "音量：{0}%。");
        Add("Applied locally: {0} · {1} · Volume {2}% · Notifications {3}",
            "已本地应用：{0} · {1} · 音量 {2}% · 通知 {3}");
        Add("Display name changed: {0} characters.", "显示名称已更改：{0} 个字符。");
        Add("Password changed: {0} characters.", "密码已更改：{0} 个字符。");
        Add("Fruit filter: {0} characters.", "水果筛选：{0} 个字符。");
        Add("Fruit suggestion: {0}.", "水果建议：{0}。");
        Add("This PC", "本机");
        Add("Documents", "文档");
        Add("Projects", "项目");
        Add("Work item", "工作项");
        Add("Ship", "发布");
        Add("Review", "评审");
        Add("Design", "设计");
        Add("Develop", "开发");
        Add("Shipped", "已发布");
        Add("Review", "评审");
        Add("Blocked", "已阻塞");
        Add("Backlog", "待办");
        Add("Closed today", "今日已关闭");
        Add("Closed.", "已关闭。");
        Add("Four levels.", "四个级别。");
        Add("Push a level", "推入一级");
        Add("Pop one", "弹出一级");
        Add("{0} {1} levels, {2} of them in the row", "{0} {1} 个级别，其中 {2} 个在行内");
        Add("Breadcrumb bar", "导航栏");
        Add("Overflow list last change: {0}.", "溢出列表最后变化：{0}。");
        Add("{0} is not in the catalog.", "{0} 不在目录中。");
        Add("\"{0}\" is not a gallery page id. Options: {1}.", "「{0}」不是画廊页面 id。可选：{1}。");
        Add("Catalog.json did not reach the output folder, so no parity claim on this page is checked.",
            "Catalog.json 没有进入输出目录，因此本页的平价声明均未校验。");
        Add("Navigated to {0}.", "已导航到 {0}。");
        Add("Tree selection: {0}.", "树选择：{0}。");
        Add("Tree view", "树视图");
        Add("Data grid", "数据网格");
        Add("Tree data grid", "树数据网格");
        Add("Wrap", "换行");
        Add("Rows overflow", "行溢出");
        Add("Horizontal", "水平");
        Add("Adaptive pane", "自适应窗格");
        Add("Wrapping notes", "换行说明");
        Add("Page", "页");
        Add("of", "/");
        Add("Pager", "分页器");
        Add("Page {0}", "第 {0} 页");
        Add("infinite", "无限");
        Add("Page {0} of {1}; {2}.", "第 {0} 页，共 {1} 页；{2}。");

        // Captions and paragraphs the earlier sections did not claim, filled in by the coverage gate.
        Add("Astra styles", "Astra 样式");
        Add("Car", "汽车");
        Add("Choices and values", "选项与数值");
        Add("Close window", "关闭窗口");
        Add("Design sync", "设计同步");
        Add("Explore inputs", "探索输入控件");
        Add("One", "第一项");
        Add("Open buttons", "打开按钮页");
        Add("Open navigation", "打开导航页");
        Add("Quarterly review", "季度评审");
        Add("Rolled back", "已回滚");
        Add("Ship train", "发布列车");
        Add("Split and drop-down", "拆分按钮与下拉按钮");
        Add("Test base", "测试基线");
        Add("Text and passwords", "文本与密码");
        Add("Two", "第二项");
        Add("Expanded or compact", "展开或紧凑");
        Add(
            "Use Up, Down, Home, and End to move focus between destinations. Press Enter or Space to select the focused destination.",
            "用上、下、Home、End 在各目标之间移动焦点。按 Enter 或空格选中当前焦点上的目标。");
    }

    private static void Add(string english, string simplifiedChinese) =>
        UiText.Add(english, simplifiedChinese);
}
