namespace CRM.infrastructure.data;

public sealed class TenantBranch
{
    public int BranchId { get; set; }
    public string BranchCode { get; set; } = "MAIN";
    public string BranchName { get; set; } = "Main Branch";
    public string? Address { get; set; }
    public string? ContactNumber { get; set; }
    public string? ManagerUserId { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
