using crm.domain.entities;
using CRM.infrastructure.data;
using Microsoft.EntityFrameworkCore;

namespace CRM.infrastructure.services;

public sealed record ServiceCatalogDefinition(string Name, decimal Price, string Category, decimal StandardHours);
public sealed record ServicePlanDefinition(string PlanCode, string Name, string DepartmentScope, decimal PackagePrice, string[] Services);

public static class JobServices
{
    public static readonly ServiceCatalogDefinition[] DetailedCatalog =
    [
        // Mechanical Department
        new("Oil and filter change", 1500.00m, "Mechanical", 1.0m),
        new("Brake inspection", 800.00m, "Mechanical", 0.75m),
        new("Wheel alignment", 1200.00m, "Mechanical", 1.0m),
        new("Air-conditioning diagnosis", 1000.00m, "Mechanical", 1.0m),
        new("Battery replacement & check", 3500.00m, "Mechanical", 0.5m),
        new("Engine tune-up & spark plugs", 2800.00m, "Mechanical", 2.0m),
        new("Suspension & shock absorbers", 3200.00m, "Mechanical", 2.5m),
        new("Transmission fluid service", 2200.00m, "Mechanical", 1.5m),
        new("Tire replacement & balancing", 1600.00m, "Mechanical", 1.0m),
        new("Preventive Multi-Point Safety Inspection", 900.00m, "Mechanical", 1.0m),
        new("Coolant Flush & Radiator Service", 1800.00m, "Mechanical", 1.5m),
        new("Brake Pad & Rotor Service", 2400.00m, "Mechanical", 2.0m),

        // Detailing Department
        new("Express Wash & Carnauba Wax", 650.00m, "Detailing", 1.0m),
        new("Engine Bay Degreasing & Dressing", 950.00m, "Detailing", 1.0m),
        new("Headlight Restoration & Acid Rain Removal", 1400.00m, "Detailing", 1.5m),
        new("Interior Deep Clean & Leather Care", 2200.00m, "Detailing", 2.5m),
        new("Exterior detailing", 2500.00m, "Detailing", 2.5m),
        new("Nano-Ceramic Window Tint", 4800.00m, "Detailing", 3.0m),
        new("Multi-Stage Paint Correction & Buffing", 5500.00m, "Detailing", 4.5m),
        new("Ceramic Coating Protection (1-Year)", 8500.00m, "Detailing", 5.0m)
    ];

    public static readonly ServicePlanDefinition[] ServicePlans =
    [
        new("PMS-BASIC", "Basic PMS Plan", "Mechanical", 2600.00m,
            ["Oil and filter change", "Brake inspection", "Preventive Multi-Point Safety Inspection"]),
        new("PMS-MAJOR", "Major 40k/60k PMS Plan", "Mechanical", 6800.00m,
            ["Oil and filter change", "Engine tune-up & spark plugs", "Transmission fluid service", "Wheel alignment", "Brake inspection"]),
        new("DET-REFRESH", "Quick Gloss & Engine Refresh Plan", "Detailing", 3100.00m,
            ["Exterior detailing", "Engine Bay Degreasing & Dressing"]),
        new("DET-SHOWROOM", "Showroom Full Detailing Plan", "Detailing", 6400.00m,
            ["Interior Deep Clean & Leather Care", "Multi-Stage Paint Correction & Buffing", "Engine Bay Degreasing & Dressing"]),
        new("DET-CERAMIC", "Ceramic Armor Package", "Detailing", 12500.00m,
            ["Multi-Stage Paint Correction & Buffing", "Ceramic Coating Protection (1-Year)", "Headlight Restoration & Acid Rain Removal"]),
        new("COMBO-EXEC", "Executive PMS + Detailing Combo", "Mixed", 7200.00m,
            ["Oil and filter change", "Brake inspection", "Air-conditioning diagnosis", "Interior Deep Clean & Leather Care", "Exterior detailing"]),
        new("COMBO-PRETRIP", "Pre-Trip Safety & Shine Plan", "Mixed", 4900.00m,
            ["Brake inspection", "Tire replacement & balancing", "Battery replacement & check", "Headlight Restoration & Acid Rain Removal", "Express Wash & Carnauba Wax"])
    ];

    public static readonly string[] Offered = DetailedCatalog.Select(c => c.Name).ToArray();

    public static readonly (string Name, decimal Price)[] Catalog =
        DetailedCatalog.Select(c => (c.Name, c.Price)).ToArray();

    public static readonly string[] OfferedWithPrices = Catalog
        .Select(c => $"{c.Name} — ₱{c.Price:N2}")
        .ToArray();

    public static decimal GetServicePrice(string serviceName)
    {
        var clean = CleanServiceName(serviceName);
        var item = Catalog.FirstOrDefault(c => c.Name.Equals(clean, StringComparison.OrdinalIgnoreCase));
        return item != default ? item.Price : 1000.00m;
    }

    public static string FormatServiceWithPrice(string serviceName)
    {
        var clean = CleanServiceName(serviceName);
        decimal price = GetServicePrice(clean);
        return $"{clean} — ₱{price:N2}";
    }

    public static string CleanServiceName(string input)
    {
        if (string.IsNullOrWhiteSpace(input)) return "";
        string s = input.Trim();
        int dashIdx = s.IndexOf(" — ₱", StringComparison.Ordinal);
        if (dashIdx > 0) return s.Substring(0, dashIdx).Trim();
        int altDash = s.IndexOf(" - ₱", StringComparison.Ordinal);
        if (altDash > 0) return s.Substring(0, altDash).Trim();
        int simpleDash = s.IndexOf(" — PHP", StringComparison.OrdinalIgnoreCase);
        if (simpleDash > 0) return s.Substring(0, simpleDash).Trim();
        return s;
    }

    public static decimal CalculateTotal(IEnumerable<string> services)
    {
        if (services == null) return 0m;
        return services.Sum(s => GetServicePrice(s));
    }

    public static void Assign(DbContext db, JobOrder job, IEnumerable<string> requested)
    {
        var selected = requested
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Select(s => CleanServiceName(s))
            .Where(s => s.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var existing = job.JobOrderId == 0 ? new List<JobTask>() : db.Set<JobTask>().AsNoTracking().Where(t => t.JobOrderId == job.JobOrderId).ToList();
        if (existing.Any(t => !selected.Contains(t.ServiceId, StringComparer.OrdinalIgnoreCase)))
            throw new InvalidOperationException("Existing tasks cannot be removed by unchecking a service. Their work history must be preserved.");
        if (selected.Length == 0) throw new InvalidOperationException("Select at least one requested service.");

        foreach (var service in selected.Where(s => !existing.Any(t => t.ServiceId.Equals(s, StringComparison.OrdinalIgnoreCase))))
        {
            if (db is TenantCrmDbContext tenant ? !tenant.Services.Any(s => s.Name == service && s.IsActive) : !Offered.Contains(service)) throw new InvalidOperationException("Select a service from the offered list.");
            if (job.Status is "QA Checking" or "Completed" or "Released")
                throw new InvalidOperationException("New services can only be added while the job is In Queue or In Progress.");
            if (!job.Tasks.Any(t => t.ServiceId.Equals(service, StringComparison.OrdinalIgnoreCase)))
            {
                var def = DetailedCatalog.FirstOrDefault(c => c.Name.Equals(service, StringComparison.OrdinalIgnoreCase));
                string? resolvedCategory = def?.Category;
                if (db is TenantCrmDbContext tDb)
                {
                    var offering = tDb.Services.FirstOrDefault(s => s.Name == service && s.IsActive);
                    if (!tDb.IsLegacyPrototypeTenantA && offering != null && !string.IsNullOrWhiteSpace(offering.Category))
                        resolvedCategory = offering.Category;
                }
                resolvedCategory ??= MechanicEligibilityService.ClassifyServiceName(service) == WorkshopJobCategory.Detailing
                    ? "Detailing"
                    : "Mechanical";

                var task = new JobTask
                {
                    ServiceId = service,
                    ServiceNameSnapshot = service,
                    CategorySnapshot = resolvedCategory,
                    StageOrder = string.Equals(resolvedCategory, "Detailing", StringComparison.OrdinalIgnoreCase) ? 2 : 1,
                    Status = "Pending"
                };
                job.Tasks.Add(task);
                if (db is TenantCrmDbContext tenantDb)
                {
                    var offering = tenantDb.Services.FirstOrDefault(s => s.Name == service && s.IsActive);
                    decimal refPrice = offering?.Price ?? GetServicePrice(service);
                    tenantDb.TaskWork.Add(new TaskWork { Task = task, ServiceNameAtApproval = service, ReferencePriceAtApproval = refPrice });
                    if (!string.IsNullOrWhiteSpace(job.AssignedMechanicUserId)
                        && MechanicEligibilityService.ValidateTaskAssignment(tenantDb, job, task, job.AssignedMechanicUserId).IsValid)
                    {
                        tenantDb.TaskAssignments.Add(new TaskAssignment { Task = task, UserId = job.AssignedMechanicUserId });
                    }
                }
            }
        }
    }
}
