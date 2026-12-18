namespace crm.domain.entities;

public class Customer
{
    [System.ComponentModel.DataAnnotations.Timestamp]
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
    public int CustomerId { get; set; }
    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";
    public string FullName
    {
        get => string.IsNullOrWhiteSpace(LastName) ? FirstName.Trim()
             : string.IsNullOrWhiteSpace(FirstName) ? LastName.Trim()
             : $"{FirstName.Trim()} {LastName.Trim()}";
        set
        {
            var (fn, ln) = SplitFullName(value);
            FirstName = fn;
            LastName = ln;
        }
    }
    public string ContactNumber { get; set; } = "";
    public string Email { get; set; } = "";
    public int? BranchId { get; set; } = 1;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public static (string FirstName, string LastName) SplitFullName(string? fullName)
    {
        string trimmed = (fullName ?? "").Trim();
        if (string.IsNullOrEmpty(trimmed)) return ("", "");
        int lastSpace = trimmed.LastIndexOf(' ');
        if (lastSpace <= 0) return (trimmed, "");
        return (trimmed[..lastSpace].Trim(), trimmed[(lastSpace + 1)..].Trim());
    }

    public static void NormalizeNames(Customer customer)
    {
        string fn = (customer.FirstName ?? "").Trim();
        string ln = (customer.LastName ?? "").Trim();
        string full = (customer.FullName ?? "").Trim();

        if (!string.IsNullOrEmpty(fn) || !string.IsNullOrEmpty(ln))
        {
            customer.FirstName = fn;
            customer.LastName = ln;
            customer.FullName = string.IsNullOrEmpty(ln) ? fn : string.IsNullOrEmpty(fn) ? ln : $"{fn} {ln}";
        }
        else if (!string.IsNullOrEmpty(full))
        {
            var (splitFirst, splitLast) = SplitFullName(full);
            customer.FirstName = splitFirst;
            customer.LastName = splitLast;
            customer.FullName = full;
        }
        else
        {
            customer.FirstName = "";
            customer.LastName = "";
            customer.FullName = "";
        }
    }
}
