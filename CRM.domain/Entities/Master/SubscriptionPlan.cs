namespace CRM.infrastructure.data;

public sealed class SubscriptionPlan
{
    public string PlanId { get; set; } = "";
    public string PlanName { get; set; } = "";
    public string Description { get; set; } = "";
    public string IncludedModules { get; set; } = "";
    public bool AllowsBI { get; set; }
    public bool AllowsBranching { get; set; }
    public int MaxBranches { get; set; } = 1;
    public decimal MonthlyPrice { get; set; }
    public decimal AnnualPrice { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
