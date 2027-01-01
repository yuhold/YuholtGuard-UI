# 引用和启动

## 独立预览

要求 Windows 10/11、.NET 10 SDK 和交互式桌面。首次还原需要 NuGet 上的 `MaterialDesignThemes`，版本和传递依赖见[类库锁文件](../src/GuardUI/packages.lock.json)。不需要 C++、Rust、原生 DLL 或签名库。仓库根目录运行：

```powershell
dotnet restore src/GuardUI/GuardUI.csproj --locked-mode
```

```powershell
dotnet run --project samples/Gallery -c Release
```

默认打开九页桌面窗口。加 `-- --dark` 看深色外观，`-- --install-view` 和 `-- --remove-view` 打开两种向导。向导默认深色，可追加 `--light`。仅想看 UI 时不传 `--example`。

## 接入已有 WPF 工程

将 `src/GuardUI` 作为一个整体放在工程旁边，或直接在解决方案中引用此仓库。不要把控件库源文件放入宿主项目自动编译的子目录。示例目录布局为 `MyApp/MyApp.csproj` 与 `src/GuardUI/GuardUI.csproj` 同级上层目录相同。在宿主 `.csproj` 的 `<Project>` 内添加或合并：

```xml
<PropertyGroup>
  <TargetFramework>net10.0-windows</TargetFramework>
  <UseWPF>true</UseWPF>
  <Nullable>enable</Nullable>
  <ImplicitUsings>enable</ImplicitUsings>
</PropertyGroup>
<ItemGroup>
  <ProjectReference Include="../src/GuardUI/GuardUI.csproj" />
</ItemGroup>
```

在现有 `App.xaml` 中移除 `StartupUri`，避免自动打开旧窗口；在现有 `App.xaml.cs` 的 `App` 类中加入下面的方法。只保留一个 WPF `Application`，不要同时复制 Gallery 的 `Main`。

```csharp
protected override void OnStartup(System.Windows.StartupEventArgs e)
{
    base.OnStartup(e);
    GuardUI.UiTheme.Initialize(this);
    var services = new GuardUI.UiServices
    {
        Product = new GuardUI.ProductInfo(Name: "示例中心", Subtitle: "Sample UI", Version: "1.0"),
        Appearance = new GuardUI.Appearance(Dark: true),
        Documents = [new GuardUI.AboutDocument("使用说明", "由宿主提供的纯文本。")]
    };
    MainWindow = new GuardUI.MainWindow(services);
    MainWindow.Show();
}
```

`GuardUI.MainWindow` 与项目模板生成的 `MainWindow` 可能同名，建议显式使用命名空间。不依赖 `App.xaml` 的程序入口见 [Gallery/Program.cs](../samples/Gallery/Program.cs)。

## 资源与视觉定制

- 在 UI 线程、构造窗口**之前**调用 `UiTheme.Initialize(Application.Current)`。它合并 [Guard.xaml](../src/GuardUI/Themes/Guard.xaml) 的 MD3 资源和 [Controls.xaml](../src/GuardUI/Themes/Controls.xaml) 的通用样式。反复初始化不会重复添加同一资源字典，但会重新应用传入主题。
- 桌面窗口使用程序级主题，`UiServices.Appearance` 决定打开时的外观。`UiTheme.SetTheme(app, dark, large)` 设置 MD3 及语义资源；当前窗口的实际布局缩放由窗口自身处理。已有 MD3 或同名全局资源的程序，合并前先检查 `Primary`、`Ink`、`Surface`、`Line` 等资源键是否冲突。多窗口宿主应协调全局主题。
- 向导使用独立的窗口级 [WizardTheme.cs](../src/GuardUI/Views/WizardTheme.cs)，不会更改其他窗口主题。动画尊重系统的减少动画和高对比度偏好。
- 文字标识使用 `ProductInfo`；中性分层几何图形在 `MainWindow.xaml`、`AboutPage.xaml`、`WizardWindow.xaml` 的 `Path` 中。可替换为有权使用的图形。原产品图标未包含在项目中。
- 想改变栏目名称或图标时，编辑 [FeatureCatalog.cs](../src/GuardUI/FeatureCatalog.cs) 或主窗口导航文字，保留 `AutomationId` 和 `UiAction` 语义。更改页面后运行 [UI 回归](verification.md)。

接下来：[桌面宿主](desktop.md) · [动作对照表](actions.md) · [安装与卸载](wizard.md) · [内存示例](example.md)
