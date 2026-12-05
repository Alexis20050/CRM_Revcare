using System;
using System.ComponentModel.DataAnnotations;

namespace crm.domain.entities;

public class BusinessAction
{
    [Timestamp]
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
    public int ActionId { get; set; }
    public int? BranchId { get; set; }
    public string SourceFinding { get; set; } = string.Empty;
    public string SystemAction { get; set; } = string.Empty;
    public string TargetGroup { get; set; } = string.Empty;
    public int? CustomerId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string ResponsibleStaff { get; set; } = string.Empty;
    public string Status { get; set; } = "Planned"; // Planned, In Progress, Completed
    public string ActualOutcome { get; set; } = string.Empty;
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAtUtc { get; set; }
}

public class RetentionOutreach
{
    [Timestamp]
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
    public int OutreachId { get; set; }
    public int CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public string Segment { get; set; } = "Due for Follow-Up";
    public string Channel { get; set; } = "Call";
    public string Problem { get; set; } = string.Empty;
    public string OfferOrNote { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public string Solution { get; set; } = string.Empty;
    public string Outcome { get; set; } = "Pending"; // Pending, Booked, Declined, No Response
    public string? LinkedPromotionCode { get; set; }
    public int? LinkedJobOrderId { get; set; }
    public int? LinkedBusinessActionId { get; set; }
    public string ResponsibleStaff { get; set; } = string.Empty;
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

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
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

