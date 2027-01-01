namespace GuardUI;

public sealed record Feature(string Id, string Icon, string Title, string Summary, string Details,
    string Guidance, string Action, UiAction? Command, bool Enabled = false)
{
    public string State => Command == null ? "界面" : Enabled ? "已接入" : "未接入";
}

public static class FeatureCatalog
{
    public static readonly IReadOnlyList<Feature> Modes = [
        new("QuickScan","LightningBoltOutline","快速扫描","检查常用位置。","快速扫描范围由接入方提供。","接入前不会选择或检查目录。","开始快速扫描",UiAction.QuickScan),
        new("FullScan","Harddisk","完整扫描","检查指定的本机范围。","完整扫描范围由接入方决定。","操作期间可报告真实进度及可取消状态。","开始完整扫描",UiAction.FullScan)];
    public static readonly IReadOnlyList<Feature> Protection = [
        new("FileGuard","FileOutline","文件防护","在文件访问时提供检查。","文件防护策略由宿主提供。","此视图不会监控文件系统事件。","打开设置",UiAction.FileGuard),
        new("BehaviorGuard","Pulse","行为防护","展示运行时防护状态。","行为检测服务由宿主提供。","此视图不会读取进程、内存或系统配置。","打开设置",UiAction.BehaviorGuard),
        new("RansomGuard","LockOutline","勒索防护","展示策略与覆盖范围。","勒索防护由宿主提供。","此视图不会拦截或恢复文件。","查看策略",UiAction.RansomGuard),
        new("UsbGuard","Usb","可移动设备","展示可移动设备策略。","设备事件和策略由宿主提供。","此视图不会监听设备。","查看策略",UiAction.UsbGuard)];
    public static readonly IReadOnlyList<Feature> Tools = [
        new("FileAnalysis","FileSearchOutline","文件分析","查看单个文件的宿主分析结果。","此入口由接入方提供。","交互流程由宿主决定。","打开分析",UiAction.FileAnalysis),
        new("StartupManager","Power","启动项","查看宿主提供的启动状态。","启动项管理由宿主提供。","此视图不会查询或修改启动项。","打开管理器",UiAction.StartupManager),
        new("ProcessViewer","Monitor","进程查看","展示由宿主提供的状态。","进程信息由宿主提供。","此视图不会枚举进程。","查看进程",UiAction.ProcessViewer),
        new("Shredder","DeleteOutline","文件粉碎","显示不可逆操作前的说明。","删除能力由宿主提供。","未接入时不可执行。","打开工具",UiAction.Shredder)];
    public static readonly IReadOnlyList<Feature> Settings = [
        new("Appearance","ThemeLightDark","外观","切换浅色、深色与文字缩放。","此项由界面库本身实现。","可由宿主保存外观设置。","外观设置",null,true),
        new("General","CogOutline","常规","界面及启动选项。","由宿主定义和持久化。","此库不会写入配置文件。","打开设置",UiAction.General),
        new("ScanSettings","Magnify","扫描设置","范围、容量和任务队列。","由宿主提供。","范围和例外由宿主管理。","打开设置",UiAction.ScanSettings),
        new("GuardSettings","ShieldOutline","防护设置","策略与状态来源。","由宿主提供。","不会改变操作系统设置。","打开设置",UiAction.GuardSettings),
        new("Notifications","BellOutline","通知","任务消息与提醒。","由宿主提供。","此库不会创建系统通知。","打开设置",UiAction.Notifications),
        new("Privacy","LockOutline","隐私","数据范围与保留策略。","由宿主提供。","界面库不会存储用户资料。","了解数据",UiAction.Privacy),
        new("Retention","History","记录管理","历史记录由宿主管理。","由宿主提供。","界面仅展示提供的记录。","打开记录",UiAction.Retention)];
    public static Feature Logs { get; } = new("Logs", "History", "操作记录", "由宿主提供的界面事件。", "详情由接入方提供。", "界面不会自行写入日志。", "查看记录", UiAction.Logs);
}
