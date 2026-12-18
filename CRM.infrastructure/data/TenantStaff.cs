using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using System.Text;

namespace CRM.infrastructure.data;

public sealed class TenantStaff
{
    [MaxLength(450)] public string UserId { get; set; } = "";
    [MaxLength(80)] public string FirstName { get; set; } = "";
    [MaxLength(80)] public string LastName { get; set; } = "";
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
    [MaxLength(50)] public string Role { get; set; } = "";
    public bool IsActive { get; set; } = true;
    public bool HasLoginAccount { get; set; } = true;
    [MaxLength(250)] public string? PinHash { get; set; }
    [Timestamp] public byte[] RowVersion { get; set; } = [];
}

public static class BayPinHelper
{
    public static bool IsValidPinFormat(string? pin) =>
        !string.IsNullOrWhiteSpace(pin) && pin.Length is >= 4 and <= 6 && pin.All(char.IsDigit);

    public static string HashPin(string userId, string pin)
    {
        byte[] bytes = SHA256.HashData(Encoding.UTF8.GetBytes($"revcare-pin:{userId}:{pin.Trim()}"));
        return Convert.ToHexString(bytes);
    }

    public static bool VerifyPin(string userId, string? pin, string? storedHash)
    {
        if (string.IsNullOrWhiteSpace(storedHash)) return true;
        if (string.IsNullOrWhiteSpace(pin)) return false;
        string candidate = HashPin(userId, pin);
        return CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(candidate), Encoding.UTF8.GetBytes(storedHash));
    }
}
public sealed class TaskAssignment
{
    public int JobTaskId { get; set; }
    public crm.domain.entities.JobTask? Task { get; set; }
    [MaxLength(450)] public string UserId { get; set; } = "";
    [Timestamp] public byte[] RowVersion { get; set; } = [];
}
public sealed class AssignmentHistory
{
    public int Id { get; set; }
    public int JobTaskId { get; set; }
    [MaxLength(450)] public string? PreviousUserId { get; set; }
    [MaxLength(450)] public string UserId { get; set; } = "";
    [MaxLength(450)] public string Actor { get; set; } = "";
    [MaxLength(500)] public string Reason { get; set; } = "";
    public DateTime ChangedAt { get; set; } = DateTime.UtcNow;
}
public sealed class ServiceOffering
{
    public int Id { get; set; }
    [MaxLength(150)] public string Name { get; set; } = "";
    [System.ComponentModel.DataAnnotations.Schema.NotMapped] public string Category { get; set; } = "Mechanical";
    [System.ComponentModel.DataAnnotations.Schema.NotMapped] public decimal StandardHours { get; set; } = 1.0m;
    public decimal Price { get; set; }
    public bool IsActive { get; set; } = true;
    [Timestamp] public byte[] RowVersion { get; set; } = [];
}
