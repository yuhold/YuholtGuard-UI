# 构建、验证与常见问题

## 构建和测试

在 Windows 交互式桌面，用 .NET 10 SDK 从仓库根运行。只需 NuGet 还原和 WPF，不需要管理员权限或私有服务。

```powershell
dotnet restore src/GuardUI/GuardUI.csproj --locked-mode
```

```powershell
dotnet build samples/Gallery/Gallery.csproj -c Release -warnaserror
```

```powershell
dotnet run --project tests/UiSmoke/UiSmoke.csproj -c Release
```

测试会打开并关闭自己的窗口，输出 `PASS` 检查点，退出码 `0` 表示通过。它不安装产品，不运行检测程序，不使用已安装软件的历史。自动化覆盖九项导航、未绑定按钮、隔离确认预览、主窗口与两种向导、内存回调、快照通知及取消。不是设备防护测试，也不等于全部 DPI、键盘、高对比度和辅助功能组合已验证。

## 集成常见问题

| 现象 | 检查方法 |
|---|---|
| 找不到 `StaticResource`、主题资源或 `PackIcon` | 使用项目引用而非只复制一个 XAML。还原依赖，在构造窗口前 `UiTheme.Initialize(app)`，检查资源合并顺序 |
| 启动出现两个窗口 | 不要同时使用 `StartupUri` 和手动创建主窗口；WPF 进程只应有一个 `Application` |
| 所有业务按钮灰色 | 默认行为。检查 `UiServices.Scan`、`Actions.Supports` 或 `IWizardHost.Validate`。仅填入状态快照不会启用动作 |
| 点击普通动作没有收到回调 | 核对 `UiAction` 与 `Supports`；上一个通用请求未结束时不排队。不要在 UI 线程同步等待异步调用 |
| 任务完成后没有历史 | 界面不保存任务。宿主应先更新 `Snapshot.History` 再发 `SnapshotChanged` |
| 主题未跟随系统 | 提供 `IsSystemDark`，启用跟随。系统变化后由宿主调用 `Refresh()` 或通知快照变化 |
| 界面无响应 | 异步接口不得在首次 `await` 前长时间阻塞。耗时和 I/O 工作在宿主处理；不要在后台线程直接改 WPF 控件 |
| 主窗口颜色影响其他页面 | 桌面 MD3 使用应用级资源，检查宿主同名资源。向导用独立的本地画刷 |
| 希望替换图形和文案 | 看[资源与视觉定制](getting-started.md#资源与视觉定制)。不要用真实用户资料作为示例文本或截图 |

## 依赖和再分发

本项目代码和文档见根目录 [MIT](../LICENSE)。原产品名称、商标、徽标和官方背书不随代码授权，本仓库只使用中性示例。仓库不提供签名安装包或二进制发布。

| NuGet 依赖 | 版本 | 许可 |
|---|---|---|
| MaterialDesignThemes | 5.4.0 | [Material Design in XAML Toolkit](../THIRD-PARTY-MaterialDesignThemes.txt) |
| MaterialDesignColors | 5.4.0（传递） | [同一工具包](../THIRD-PARTY-MaterialDesignThemes.txt) |
| Microsoft.Xaml.Behaviors.Wpf | 1.1.142（传递） | [XAML Behaviors](../THIRD-PARTY-XamlBehaviorsWpf.txt) |

分发二次开发版本时保留相应版权与许可声明，并核对实际分发的 SDK、运行时、字体、图标等组件许可。不得借项目名称声称获得官方背书。只应向界面传递适合显示的内容，不要把敏感信息放入回调消息、文档、示例或公共问题单。
