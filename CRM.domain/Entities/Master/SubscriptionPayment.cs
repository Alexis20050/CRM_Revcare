namespace CRM.infrastructure.data;

public sealed class SubscriptionPayment
{
    public long Id { get; set; }
    public string TenantId { get; set; } = "";
    public string PlanId { get; set; } = "";
    public string BillingCycle { get; set; } = "Monthly"; // "Monthly", "Annual"
    public decimal AmountPaid { get; set; }
    public string PaymentMethod { get; set; } = "Bank Transfer"; // "Bank Transfer", "GCash", "Card", "Cash"
    public string ReferenceNo { get; set; } = "";
    public DateTime PaidAtUtc { get; set; } = DateTime.UtcNow;
    public string RecordedBy { get; set; } = "SuperAdmin";
    public string Notes { get; set; } = "";
}
