namespace CRM.infrastructure.data;

public sealed class ModuleAuditEntry
{
    public long Id { get; set; }
    public string TenantId { get; set; } = "";
    public string ModuleId { get; set; } = "";
    public string Actor { get; set; } = "";
    public string Action { get; set; } = ""; // "Enabled", "Disabled"
    public string Reason { get; set; } = "";
    public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
}
