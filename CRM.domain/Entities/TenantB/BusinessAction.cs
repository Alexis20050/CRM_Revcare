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
    public string Status { get; set; } = "Planned"; // Pending Approval, Planned, In Progress, Completed, Rejected
    public string ActualOutcome { get; set; } = string.Empty;
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAtUtc { get; set; }
    public string? ReviewedBy { get; set; }
    public DateTime? ReviewedAtUtc { get; set; }
    public string? ReviewNotes { get; set; }
}
