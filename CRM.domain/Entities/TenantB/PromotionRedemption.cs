using System;

namespace crm.domain.entities;

public class PromotionRedemption
{
    public int RedemptionId { get; set; }
    public int PromotionCampaignId { get; set; }
    public PromotionCampaign? PromotionCampaign { get; set; }
    public int JobOrderId { get; set; }
    public int CustomerId { get; set; }
    public decimal DiscountAmount { get; set; }
    public int? BranchId { get; set; } = 1;
    public string AppliedBy { get; set; } = string.Empty;
    public DateTime AppliedAtUtc { get; set; } = DateTime.UtcNow;
}
