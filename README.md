# YuholtGuard UI

一个可直接运行、也可作为类库嵌入的中文 WPF 界面模板。包含九页桌面窗口、安装和卸载向导、深浅主题及一组 C# 宿主接口。基于 .NET 10 和 Material Design 3。

**这里只有 UI，不是安全软件或安装程序。** 默认示例不扫描文件，不查询设备或进程，不联网，不写注册表，不安装、卸载、隔离或删除任何内容。灰色按钮表示对应服务尚未接入。界面不会自行生成成功结果。

![桌面窗口和安装、卸载视图](docs/overview.png)

## 快速运行

Windows 10/11，安装 .NET 10 SDK，首次构建需能还原 NuGet 包。在仓库根目录执行：

```powershell
dotnet run --project samples/Gallery -c Release
```

```powershell
dotnet run --project samples/Gallery -c Release -- --dark
```

```powershell
dotnet run --project samples/Gallery -c Release -- --install-view
```

```powershell
dotnet run --project samples/Gallery -c Release -- --remove-view
```

## 从哪里接入

| 你需要 | 入口 |
|---|---|
| 在现有 WPF 工程里显示窗口 | [引用、启动与资源初始化](docs/getting-started.md) |
| 接入任务、进度、取消、历史、主题 | [桌面接口、数据模型和调用时序](docs/desktop.md) |
| 挂接页面操作、隔离确认和更新状态 | [全部操作 ID 与确认边界](docs/actions.md) |
| 定制安装与卸载界面 | [向导接口与回调](docs/wizard.md) |
| 跑一个没有真实功能的接入示例 | [内存宿主演示](docs/example.md) |
| 复测、排查问题、二次分发 | [验证、常见问题和许可](docs/verification.md) |

接口定义见 [Contracts.cs](src/GuardUI/Contracts.cs)，隔离列表模型见 [QuarantineState.cs](src/GuardUI/QuarantineState.cs)。没有后台依赖时，只需 `UiTheme.Initialize(app)` 和 `new GuardUI.MainWindow()`。不需要本地引擎、规则目录、管理员权限或额外构建工具。

## 目录

- [src/GuardUI](src/GuardUI)：可引用的 WPF 类库、XAML、样式、接口及视图状态。
- [samples/Gallery](samples/Gallery)：默认空宿主，可选纯内存示例。
- [tests/UiSmoke](tests/UiSmoke)：在独立 WPF 进程中驱动真实控件的测试。

## 许可与品牌

本仓库原创代码、文档及中性示例图形按 [MIT](LICENSE) 许可。原产品的名称、标识、商标及官方背书不在授权范围内；本项目不包含原产品图标。对外发布请使用你自己的品牌，并保留适用的版权、MIT 和[第三方声明](docs/verification.md#依赖和再分发)。
