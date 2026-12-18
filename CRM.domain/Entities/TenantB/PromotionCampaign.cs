using System;
using System.ComponentModel.DataAnnotations;

namespace crm.domain.entities;

public class PromotionCampaign
{
    [Timestamp]
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
    public int PromotionCampaignId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string DiscountType { get; set; } = "Percent"; // Percent, FixedPeso
    public decimal DiscountValue { get; set; }
    public string Scope { get; set; } = "All"; // All, Mechanical, Detailing
    public string TargetReason { get; set; } = string.Empty;
    public DateTime ValidFromUtc { get; set; } = DateTime.UtcNow;
    public DateTime ValidToUtc { get; set; } = DateTime.UtcNow.AddDays(30);
    public int? MaxUses { get; set; }
    public int TimesUsed { get; set; }
    public bool IsActive { get; set; } = true;
    public int? LinkedBusinessActionId { get; set; }
    public int? BranchId { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
