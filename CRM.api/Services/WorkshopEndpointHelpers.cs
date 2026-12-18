using System.Security.Claims;
using CRM.infrastructure.data;
using Microsoft.EntityFrameworkCore;

namespace CRM.api;

internal sealed record ResolvedMechanicDisplay(string DisplayName, bool IsRoleLabel, bool IsUnresolved);

internal static class WorkshopEndpointHelpers
{
    public static bool IsMatchingSharedDirectoryRole(string? directoryRole, string callerBaseRole, string? callerBranchCode)
    {
        if (string.IsNullOrWhiteSpace(directoryRole)) return false;
        if (!string.Equals(TenantPermissions.ExtractBaseRole(directoryRole), callerBaseRole, StringComparison.OrdinalIgnoreCase))
            return false;
        if (string.IsNullOrWhiteSpace(callerBranchCode))
            return true;
        string? dirBranch = TenantPermissions.ExtractBranchCode(directoryRole);
        return string.IsNullOrWhiteSpace(dirBranch) || string.Equals(dirBranch, callerBranchCode, StringComparison.OrdinalIgnoreCase);
    }

    public static async Task<HashSet<string>> GetSharedDirectoryIdsForCallerAsync(TenantCrmDbContext db, ClaimsPrincipal user)
    {
        string? rawRole = user.FindFirstValue("tenant_role");
        string callerBaseRole = TenantPermissions.ExtractBaseRole(rawRole);
        string? callerBranch = TenantPermissions.ExtractBranchCode(rawRole);
        var rows = await db.Staff.AsNoTracking()
            .Where(s => !s.HasLoginAccount && s.IsActive)
            .Select(s => new { s.UserId, s.Role })
            .ToListAsync();
        return rows
            .Where(s => IsMatchingSharedDirectoryRole(s.Role, callerBaseRole, callerBranch))
            .Select(s => s.UserId)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }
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
            .Where(m => m.TenantId == tenantId)
            .Select(m => new { m.UserId, m.FirstName, m.LastName })
            .ToListAsync();
        foreach (var s in masterStaff)
        {
            string dn = $"{s.FirstName} {s.LastName}".Trim();
            if (!string.IsNullOrWhiteSpace(dn))
                map[s.UserId] = dn;
        }

        var tenantStaff = await db.Staff.AsNoTracking()
            .Select(s => new { s.UserId, s.FirstName, s.LastName })
            .ToListAsync();
        foreach (var s in tenantStaff)
        {
            string dn = $"{s.FirstName} {s.LastName}".Trim();
            if (!string.IsNullOrWhiteSpace(dn))
                map[s.UserId] = dn;
        }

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
