using CRM.infrastructure.data;
using Microsoft.EntityFrameworkCore;

namespace CRM.api;

internal sealed record ResolvedMechanicDisplay(string DisplayName, bool IsRoleLabel, bool IsUnresolved);

internal static class WorkshopEndpointHelpers
{
    private static readonly HashSet<string> RoleLabels = new(StringComparer.OrdinalIgnoreCase)
    {
        "LeadMechanic", "Lead Mechanic",
        "AutomotiveMechanic", "Automotive Mechanic",
        "DetailingTechnician", "Detailing Technician",
        "ServiceAdvisor", "Service Advisor",
        "OwnerManager", "Owner / Manager"
    };

    public static async Task<Dictionary<string, string>> BuildStaffDisplayLookupAsync(
        TenantCrmDbContext db,
        PlatformMasterDbContext master,
        string tenantId)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        var masterStaff = await master.Memberships.AsNoTracking()
            .Where(m => m.TenantId == tenantId && !string.IsNullOrWhiteSpace(m.DisplayName))
            .Select(m => new { m.UserId, m.DisplayName })
            .ToListAsync();
        foreach (var s in masterStaff)
            map[s.UserId] = s.DisplayName;

        var tenantStaff = await db.Staff.AsNoTracking()
            .Where(s => !string.IsNullOrWhiteSpace(s.DisplayName))
            .Select(s => new { s.UserId, s.DisplayName })
            .ToListAsync();
        foreach (var s in tenantStaff)
            map[s.UserId] = s.DisplayName;

        return map;
    }

    public static ResolvedMechanicDisplay ResolveMechanicDisplay(
        string? userId,
        string? fallbackName,
        IReadOnlyDictionary<string, string> staffLookup)
    {
        if (!string.IsNullOrWhiteSpace(userId) && staffLookup.TryGetValue(userId, out var name) && !string.IsNullOrWhiteSpace(name))
            return new ResolvedMechanicDisplay(name, RoleLabels.Contains(name), false);

        if (!string.IsNullOrWhiteSpace(fallbackName))
        {
            bool knownStaffName = staffLookup.Values.Any(v => string.Equals(v, fallbackName, StringComparison.OrdinalIgnoreCase));
            return new ResolvedMechanicDisplay(fallbackName, RoleLabels.Contains(fallbackName), !knownStaffName);
        }

        if (!string.IsNullOrWhiteSpace(userId))
            return new ResolvedMechanicDisplay("Unresolved Staff", false, true);

        return new ResolvedMechanicDisplay("Unassigned", false, false);
    }
}
