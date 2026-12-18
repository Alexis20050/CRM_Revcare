namespace CRM.infrastructure.data;

public sealed class TenantRegistration
{
    public string TenantId { get; set; } = "tenant-a";
    public string DisplayName { get; set; } = "RevCare Auto Hub";
    public string CompanyCode { get; set; } = "REVC-A";
    public string ConnectionKey { get; set; } = "TenantA";
    public string ServerName { get; set; } = @"(localdb)\MSSQLLocalDB";
    public string DatabaseName { get; set; } = "RevCare_TenantA";
    public string CurrentPlanId { get; set; } = "PlanA";
    public string Status { get; set; } = "Ready"; // "Ready", "Provisioning", "Suspended"
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}
