using GuardUI;
using System.Windows;

internal static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        var app = new Application();
        UiTheme.Initialize(app);
        ExampleHost? example = args.Contains("--example") ? new() : null;
        var product = new ProductInfo(Name: example == null ? "安全中心" : "界面演示",
            Version: "UI 示例", Provider: "Guard UI");
        var options = new WizardOptions
        {
            Product = product,
            Dark = !args.Contains("--light"),
            UserPath = example == null ? "" : "个人位置示例",
            SharedPath = example == null ? "" : "共享位置示例",
            RemoveSummary = example == null ? "未提供移除清单" : "仅演示，不移除任何内容",
            KeepSummary = example == null ? "未提供保留清单" : "所有内容保持不变"
        };
        Window window = args.FirstOrDefault() switch
        {
            "--install-view" => new WizardWindow(WizardKind.Install, options, example),
            "--remove-view" => new WizardWindow(WizardKind.Remove, options, example),
            _ => new MainWindow(new UiServices
            {
                Product = product,
                Appearance = new Appearance(Dark: args.Contains("--dark")),
                Documents = [new("界面说明", "这里只展示宿主传入的文档，不读取磁盘。")],
                State = example,
                Scan = example,
                Actions = example
            })
        };
        return app.Run(window);
    }
}
