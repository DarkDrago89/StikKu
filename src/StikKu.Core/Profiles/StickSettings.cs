namespace StikKu.Core.Profiles;

/// <summary>Pengaturan satu analog: deadzone dalam/luar, kurva respons, dan pembalik sumbu.</summary>
public sealed record StickSettings(
    float InnerDeadzone = 0.10f,
    float OuterDeadzone = 0.98f,
    float Curve = 1.0f,
    bool InvertX = false,
    bool InvertY = false)
{
    public static StickSettings Default { get; } = new();
}

/// <summary>Pengaturan analog kiri dan kanan.</summary>
public sealed record StickPair(StickSettings Left, StickSettings Right)
{
    public static StickPair Default { get; } = new(StickSettings.Default, StickSettings.Default);
}
