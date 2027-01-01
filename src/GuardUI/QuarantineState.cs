namespace GuardUI;

public enum QuarantineStatus { Ready, Conflict, Failed }
public enum QuarantinePhase { Unavailable, Loading, Ready, Failed }

public sealed record QuarantineItem(string Id, string Name, string OriginalPath, string Reason,
    QuarantineStatus Status = QuarantineStatus.Ready, string StatusMessage = "")
{
    public string StatusText => Status switch
    {
        QuarantineStatus.Ready => "已隔离",
        QuarantineStatus.Conflict => "路径冲突",
        _ => "操作失败"
    };
}

public sealed record QuarantineState(QuarantinePhase Phase, string Hint, IReadOnlyList<QuarantineItem> Items)
{
    public static QuarantineState Unavailable { get; } = new(QuarantinePhase.Unavailable, "接入后可查看隔离记录。", []);
    public static QuarantineState Loading { get; } = new(QuarantinePhase.Loading, "", []);
    public static QuarantineState Ready(IEnumerable<QuarantineItem> items) => new(QuarantinePhase.Ready, "", items.ToArray());
    public static QuarantineState Failed(string detail) => new(QuarantinePhase.Failed, detail, []);
}
