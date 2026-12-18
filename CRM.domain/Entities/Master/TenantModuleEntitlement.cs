namespace CRM.infrastructure.data;

public sealed class TenantModuleEntitlement
{
    public int Id { get; set; }
    public string TenantId { get; set; } = "";
    public string ModuleId { get; set; } = "";
    public bool IsEnabled { get; set; }
    public string Reason { get; set; } = "";
    public string UpdatedBy { get; set; } = "";
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    [System.ComponentModel.DataAnnotations.Timestamp]
    public byte[] RowVersion { get; set; } = [];
}
