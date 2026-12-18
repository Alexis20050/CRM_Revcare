namespace CRM.infrastructure.data;

public sealed class TenantSubscription
{
    public int Id { get; set; }
    public string TenantId { get; set; } = "";
    public string PlanId { get; set; } = "";
    public string Status { get; set; } = "Active"; // "Active", "Suspended", "Expired", "Cancelled"
    public string BillingCycle { get; set; } = "Monthly"; // "Monthly", "Annual"
    public decimal PriceAmount { get; set; }
    public DateTime StartDateUtc { get; set; } = DateTime.UtcNow;
    public DateTime? EndDateUtc { get; set; }
    public bool AutoRenew { get; set; } = true;
    public string UpdatedBy { get; set; } = "";
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    [System.ComponentModel.DataAnnotations.Timestamp]
    public byte[] RowVersion { get; set; } = [];
}
