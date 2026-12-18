using System;

namespace crm.domain.entities;

public class JobOrderTermsAcceptance
{
    public int AcceptanceId { get; set; }
    public int JobOrderId { get; set; }
    public int TermsPolicyId { get; set; }
    public TermsPolicy? TermsPolicy { get; set; }
    public string AcceptedByName { get; set; } = string.Empty;
    public string Channel { get; set; } = "In-Person";
    public string Notes { get; set; } = string.Empty;
    public string RecordedBy { get; set; } = string.Empty;
    public DateTime AcceptedAtUtc { get; set; } = DateTime.UtcNow;
}
