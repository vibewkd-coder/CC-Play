using System.Text.Json.Serialization;

namespace CCPlay.PC;

public sealed class InputMessage
{
    [JsonPropertyName("type")] public string Type { get; set; } = "";
    [JsonPropertyName("device")] public string? Device { get; set; }
    [JsonPropertyName("version")] public int Version { get; set; }
    [JsonPropertyName("seq")] public long Seq { get; set; }
    [JsonPropertyName("t")] public long T { get; set; }
    [JsonPropertyName("profile")] public string? Profile { get; set; }
    [JsonPropertyName("buttons")] public Dictionary<string, int>? Buttons { get; set; }
    [JsonPropertyName("axes")] public Dictionary<string, double>? Axes { get; set; }
    [JsonPropertyName("triggers")] public Dictionary<string, double>? Triggers { get; set; }
}

public sealed class ControllerState
{
    public Dictionary<string, bool> Buttons { get; } = new(StringComparer.OrdinalIgnoreCase);
    public double LX, LY, RX, RY, LT, RT;
    public string? Profile;

    public static double Clamp(double v, double min, double max) => Math.Max(min, Math.Min(max, v));
    public static double Deadzone(double v, double dz = 0.08)
    {
        if (Math.Abs(v) < dz) return 0;
        var sign = Math.Sign(v);
        var scaled = (Math.Abs(v) - dz) / (1 - dz);
        return sign * scaled;
    }
}
