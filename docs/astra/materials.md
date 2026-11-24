# 材质门面：`FluentMaterial`

材质工作流（`ROADMAP.md` C1/C2/C4）的公开入口。它不重新实现材质，只把 Fluent 的预设名和
Jalium 已经提供的 `AcrylicEffect` / `Window.SystemBackdrop` 接起来，避免每个宿主各写一份
tint、blur 和透明窗口设置。

## 公开面

| 成员 | 作用 |
|---|---|
| `FluentAcrylicKind.Standard` | 应用内亚克力：30 像素模糊、60% tint |
| `FluentAcrylicKind.Thin` | 瞬态面：20 像素模糊、35% tint |
| `FluentMaterial.CreateAcrylic(kind, tintOpacity?, blurRadius?)` | 返回 Jalium `AcrylicEffect`，可继续改其他参数；`blurRadius` 单位是像素 |
| `FluentMaterial.ApplyAcrylic(this Border, …)` | 把效果挂到 `Border.BackdropEffect`，不碰调用方的 `Background` |
| `FluentWindowMaterial.Mica / MicaAlt / Acrylic` | 窗口级系统材质：Windows 走 DWM，macOS 走原生桥接 |
| `FluentMaterial.ApplyWindowMaterial(this Window, …)` | Show 之前自动开启逐像素透明并清空窗口底色；Show 之后只切换材质 |

XML 文档就是 IntelliSense 里的用法提示；代码补全会同时列出重载、预设名和参数含义。
单位与平台范围以 NuGet 26.11.0 的包源码提交 `c14d1a8f42ce1355ab37c60333c3729a6b9c72ab` 为准：
`IBackdropEffect.cs` 定义像素单位，`BackdropEffect.cs` 设置 radius/sigma，`Window.cs` 的
`ApplySystemBackdrop` 分别在 macOS 与 Windows 分支调用原生桥接。

## 用法

```csharp
// 应用内表面：卡片、便签、Toast
AgendaCard.ApplyAcrylic();                                   // Standard
FlyoutSurface.ApplyAcrylic(FluentAcrylicKind.Thin);           // Thin
NoteCard.ApplyAcrylic(tintOpacity: 0.5f, blurRadius: 28f);    // 调 Standard 的两个旋钮

// 手动取效果，保留 Jalium 的全部参数
NoteCard.BackdropEffect = FluentMaterial.CreateAcrylic(FluentAcrylicKind.Standard);

// 窗口级材质：必须在 Show 之前调用
public SettingsWindow()
{
    InitializeComponent();
    this.ApplyWindowMaterial(FluentWindowMaterial.Mica);
}
```

## 规则与边界

- **Acrylic 挂 `Border`，不挂任意面板。** Jalium 的 `Border` 在 `OnRender` 里绘制
  `BackdropEffect`（`Jalium.UI.Controls/Border.cs:1017`）；把效果设到普通 `Grid` 上不会出现材质。
- **`Border.Background` 必须保持半透明。** 效果先画、背景后画；不透明的背景会把模糊结果盖住。
  `AcrylicInAppFillColorDefaultBrush` 在本运行时是实色兜底，不是真材质（
  `ThemeResources/AutoSuggestBox.jalxaml:14` 记录了这个运行时没有 `AcrylicBrush`）。
- **主题切换后重新应用。** tint 在创建时从当前 Light/Dark 的
  `AcrylicInAppFillColorDefaultBrush` 取色；`AcrylicEffect` 存的是 `Color`，不是活刷子。
- **模糊半径单位是像素，不是 DIP。** 26.11.0 的 `IBackdropEffect.BlurRadius` 契约如此；
  `AcrylicEffect` 又按 `BlurSigma = blurRadius / 3` 设置 sigma，门面不额外做 DPI 换算。
- **Mica 是窗口级材质。** Windows 的 DWM 采样系统壁纸；第三方全天候显示器若用自己的图片、视频或 HTML
  盖住桌面，其内容是否进入 DWM 采样在本仓没有验证，不能把这种宿主上的透出效果当作保证。
  macOS 由 Jalium 的原生系统材质桥接处理，其视觉语义未在本仓验证。卡片应使用上面的 Acrylic。
  系统 Acrylic（`FluentWindowMaterial.Acrylic`）模糊的是窗口背后的内容，和元素级 Acrylic 不是同一层。
- **窗口必须在 Show 前调用。** Show 后再改只会切换系统材质；Windows 上窗口若本来不透明，
  DWM 材质不会显现。
- **Known Gap：`FluentNavigationView` 当前仍有一层不透明根底。** 模板写死
  `SolidBackgroundFillColorBaseBrush`（`Styles/Navigation.jalxaml:174`）；应用要用 Mica 透出，需要
  在窗口资源里把该键局部改成半透明刷子，这是库侧尚未收口的已知缺口，不是 `FluentMaterial` 能代替的。

## 证据

| 类别 | 结果 |
|---|---|
| 构建 | `dotnet build src/FluentJalium/FluentJalium.csproj -c Debug`：0 警告 0 错误 |
| 测试 | `dotnet test tests/FluentJalium.Tests --filter AstraMaterialTests`：3 通过 0 失败（主题 tint、效果应用、窗口枚举映射） |
| 集成 | 本仓没有外部宿主的集成证据；`ApplyWindowMaterial` 的测试只验证属性映射与透明前置，不证明 DWM 或 macOS 原生材质已合成 |
| 视觉 | 未做逐像素材质对照，也不声称卡片或设置窗已达到上游材质外观；实际合成仍是 `ROADMAP.md` C5 的 Known Gap |
