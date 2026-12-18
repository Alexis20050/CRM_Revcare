using System;
using System.ComponentModel.DataAnnotations;

namespace crm.domain.entities;

public class InsuranceClaim
{
    [Timestamp]
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
    public int ClaimId { get; set; }
    public string ClaimReference { get; set; } = string.Empty;
    public int JobOrderId { get; set; }
    public string ProviderName { get; set; } = string.Empty;
    public string Status { get; set; } = "Pending"; // Pending, Approved, Declined
    public decimal RequestedCoverage { get; set; }
    public decimal ApprovedCoverage { get; set; }
    public decimal CustomerResponsibility { get; set; }
    public decimal InsurerResponsibility { get; set; }
    public string Notes { get; set; } = string.Empty;
    public int? BranchId { get; set; } = 1;
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public string? ReviewedBy { get; set; }
    public DateTime? ReviewedAtUtc { get; set; }
}
