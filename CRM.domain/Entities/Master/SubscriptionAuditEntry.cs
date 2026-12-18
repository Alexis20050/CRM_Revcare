namespace CRM.infrastructure.data;

public sealed class SubscriptionAuditEntry
{
    public long Id { get; set; }
    public string TenantId { get; set; } = "";
    public string PlanId { get; set; } = "";
    public string Actor { get; set; } = "";
    public string Action { get; set; } = ""; // "Created", "Upgraded", "Downgraded", "Suspended", "Reactivated"
    public string Reason { get; set; } = "";
    public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
}
