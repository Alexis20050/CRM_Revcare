namespace CRM.infrastructure.data;

public sealed class StaffAccessAudit
{
    public long Id { get; set; }
    public string TenantId { get; set; } = "tenant-a";
    public string UserId { get; set; } = "";
    public string Actor { get; set; } = "";
    public string Change { get; set; } = "";
    public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
}
