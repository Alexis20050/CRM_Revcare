using System;
using System.ComponentModel.DataAnnotations;

namespace crm.domain.entities;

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
    public int? PromotionCampaignId { get; set; }
    public int? LinkedJobOrderId { get; set; }
    public int? LinkedBusinessActionId { get; set; }
    public int? BranchId { get; set; } = 1;
    public string ResponsibleStaff { get; set; } = string.Empty;
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
