namespace CRM.infrastructure.data;

public sealed class TenantMembership
{
    [System.ComponentModel.DataAnnotations.Timestamp]
    public byte[] RowVersion { get; set; } = [];
    public string TenantId { get; set; } = "tenant-a";
    public string UserId { get; set; } = "";
    public string Role { get; set; } = "OwnerManager";
    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";
    public string DisplayName
    {
        get => string.IsNullOrWhiteSpace(LastName) ? FirstName.Trim()
             : string.IsNullOrWhiteSpace(FirstName) ? LastName.Trim()
             : $"{FirstName.Trim()} {LastName.Trim()}";
        set
        {
            string s = (value ?? "").Trim();
            int sp = s.IndexOf(' ');
            if (sp > 0)
            {
                FirstName = s[..sp].Trim();
                LastName = s[(sp + 1)..].Trim();
            }
            else
            {
                FirstName = s;
                LastName = "";
            }
        }
    }
    public string ProfileProvisioningStatus { get; set; } = "Synced"; // "Synced", "Pending", "Failed"
    public string? ProvisioningFailureReason { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}
