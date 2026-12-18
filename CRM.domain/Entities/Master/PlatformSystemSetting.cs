namespace CRM.infrastructure.data;

public sealed class PlatformSystemSetting
{
    public string SettingKey { get; set; } = "";
    public string SettingValue { get; set; } = "";
    public string Description { get; set; } = "";
    public string UpdatedBy { get; set; } = "";
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}
