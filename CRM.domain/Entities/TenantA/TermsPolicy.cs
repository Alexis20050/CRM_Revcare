using System;
using System.Collections.Generic;

namespace crm.domain.entities;

public class TermsPolicy
{
    public int TermsPolicyId { get; set; }
    public string Version { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public string PublishedBy { get; set; } = string.Empty;
    public DateTime PublishedAtUtc { get; set; } = DateTime.UtcNow;
    public List<TermsClause> Clauses { get; set; } = new();
}
