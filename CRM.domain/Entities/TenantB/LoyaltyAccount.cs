using System;
using System.ComponentModel.DataAnnotations;

namespace crm.domain.entities;

public class LoyaltyAccount
{
    [Timestamp]
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
    public int LoyaltyAccountId { get; set; }
    public int CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public int PointsBalance { get; set; }
    public int LifetimePoints { get; set; }
    public string Tier { get; set; } = "Bronze"; // Bronze, Silver, Gold, VIP
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    public static string ComputeTier(int lifetimePoints) => lifetimePoints switch
    {
        >= 700 => "VIP",
        >= 300 => "Gold",
        >= 100 => "Silver",
        _ => "Bronze"
    };
}
