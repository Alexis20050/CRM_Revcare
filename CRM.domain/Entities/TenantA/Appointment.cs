using System;

namespace crm.domain.entities;

public class Appointment
{
    public int AppointmentId { get; set; }
    public int CustomerId { get; set; }
    public int VehicleId { get; set; }
    public int? InquiryId { get; set; }
    public string CustomerNameSnapshot { get; set; } = string.Empty;
    public string VehicleDetailsSnapshot { get; set; } = string.Empty;
    public string ServiceSummary { get; set; } = string.Empty;
    public DateTime ScheduledStartUtc { get; set; }
    public DateTime ScheduledEndUtc { get; set; }
    public string AssignedAdvisor { get; set; } = string.Empty;
    public string Status { get; set; } = "Scheduled"; // Scheduled, Confirmed, Checked-In, Completed, Cancelled, No-Show
    public int? ConvertedJobOrderId { get; set; }
    public string Notes { get; set; } = string.Empty;
    public int? BranchId { get; set; } = 1;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
