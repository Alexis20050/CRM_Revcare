namespace crm.domain.entities;

public class TermsClause
{
    public int ClauseId { get; set; }
    public int TermsPolicyId { get; set; }
    public TermsPolicy? TermsPolicy { get; set; }
    public int SortOrder { get; set; }
    public string ClauseText { get; set; } = string.Empty;
}
