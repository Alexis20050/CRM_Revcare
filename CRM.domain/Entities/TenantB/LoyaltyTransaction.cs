using System;

namespace crm.domain.entities;

public class LoyaltyTransaction
{
    public int LoyaltyTransactionId { get; set; }
    public int LoyaltyAccountId { get; set; }
    public LoyaltyAccount? LoyaltyAccount { get; set; }
    public int? JobOrderId { get; set; }
    public string TransactionType { get; set; } = "Earn"; // Earn, Redeem, Bonus, Adjust
    public int PointsDelta { get; set; }
    public string Reason { get; set; } = string.Empty;
    public int? BranchId { get; set; } = 1;
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
