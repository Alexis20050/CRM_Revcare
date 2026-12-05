namespace crm.domain.entities;

public class WorkshopService
{
    public int ServiceId { get; set; }
    public string Name { get; set; } = "";
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public string Category { get; set; } = "Mechanical";
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public decimal StandardHours { get; set; } = 1.0m;
    public string Description { get; set; } = "";
    public decimal CurrentPrice { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
