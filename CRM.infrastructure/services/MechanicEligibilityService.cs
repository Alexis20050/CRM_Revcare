#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using crm.domain.entities;
using CRM.infrastructure.data;
using Microsoft.EntityFrameworkCore;

namespace CRM.infrastructure.services;

public enum WorkshopRoleType
{
    Unknown,
    Ineligible,
    LeadMechanic,
    AutomotiveMechanic,
    DetailingTechnician
}

public enum WorkshopJobCategory
{
    Unspecified,
    Mechanical,
    Detailing,
    Mixed
}

public sealed record MechanicAssignmentValidation(bool IsValid, string? ErrorMessage)
{
    public static MechanicAssignmentValidation Success { get; } = new(true, null);
    public static MechanicAssignmentValidation Failure(string error) => new(false, error);
}

public static class MechanicEligibilityService
{
    public static readonly string[] EligibleWorkshopRoles =
    [
        "Lead Mechanic",
        "Automotive Mechanic",
        "Detailing Technician",
        "LeadMechanic",
        "AutomotiveMechanic",
        "DetailingTechnician"
    ];

    public static readonly string[] ExcludedRoles =
    [
        "Cashier",
        "Service Advisor",
        "ServiceAdvisor",
        "Super Admin",
        "SuperAdmin",
        "Owner",
        "Manager",
        "Owner / Manager",
        "OwnerManager"
    ];

    public static WorkshopRoleType NormalizeRole(string? role)
    {
        if (string.IsNullOrWhiteSpace(role)) return WorkshopRoleType.Unknown;
        string r = role.Trim();
        int colonIdx = r.IndexOf(':');
        if (colonIdx > 0) r = r[..colonIdx].Trim();

        if (r.Equals("Lead Mechanic", StringComparison.OrdinalIgnoreCase) ||
            r.Equals("LeadMechanic", StringComparison.OrdinalIgnoreCase))
        {
            return WorkshopRoleType.LeadMechanic;
        }

        if (r.Equals("Automotive Mechanic", StringComparison.OrdinalIgnoreCase) ||
            r.Equals("AutomotiveMechanic", StringComparison.OrdinalIgnoreCase) ||
            r.Equals("Mechanic", StringComparison.OrdinalIgnoreCase))
        {
            return WorkshopRoleType.AutomotiveMechanic;
        }

        if (r.Equals("Detailing Technician", StringComparison.OrdinalIgnoreCase) ||
            r.Equals("DetailingTechnician", StringComparison.OrdinalIgnoreCase))
        {
            return WorkshopRoleType.DetailingTechnician;
        }

        return WorkshopRoleType.Ineligible;
    }

    public static bool IsEligibleWorkshopRole(string? role)
    {
        var roleType = NormalizeRole(role);
        return roleType is WorkshopRoleType.LeadMechanic
            or WorkshopRoleType.AutomotiveMechanic
            or WorkshopRoleType.DetailingTechnician;
    }

    public static bool IsEligibleWorkshopRole(WorkshopRoleType roleType) =>
        roleType is WorkshopRoleType.LeadMechanic
            or WorkshopRoleType.AutomotiveMechanic
            or WorkshopRoleType.DetailingTechnician;

    public static bool IsActiveEligibleMechanic(WorkshopStaff? staff) =>
        staff != null && staff.IsActive && IsEligibleWorkshopRole(staff.Role);

    private static readonly HashSet<string> RoleLabelNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "Lead Mechanic", "LeadMechanic",
        "Automotive Mechanic", "AutomotiveMechanic", "Mechanic",
        "Detailing Technician", "DetailingTechnician",
        "Service Advisor", "ServiceAdvisor",
        "Owner / Manager", "OwnerManager", "Owner", "Manager",
        "Cashier", "Super Admin", "SuperAdmin"
    };

    public static bool IsRoleLabelName(string? displayName) =>
        !string.IsNullOrWhiteSpace(displayName) && RoleLabelNames.Contains(displayName.Trim());

    public static MechanicAssignmentValidation ValidateTaskExecution(
        DbContext context,
        JobOrder job,
        JobTask task,
        string? actorUserId,
        bool isTechnician)
    {
        if (job.IsArchived)
            return MechanicAssignmentValidation.Failure($"Job Order #{job.JobOrderId} is archived. Tasks cannot be modified.");

        if (job.Status is "Completed" or "Released" or "Cancelled")
            return MechanicAssignmentValidation.Failure($"Job Order #{job.JobOrderId} is {job.Status}. Tasks on closed or cancelled jobs are read-only.");

        if (job.Status is not ("In Progress" or "QA Checking"))
            return MechanicAssignmentValidation.Failure("Move the job to In Progress after recording its required 50% downpayment before starting or completing tasks.");

        if (task.Status is "Cancelled" or "Withdrawn")
            return MechanicAssignmentValidation.Failure($"Task #{task.JobTaskId} is {task.Status} and cannot be executed.");

        if (WorkshopReadinessService.IsJobPendingCancellation(context, job.JobOrderId))
            return MechanicAssignmentValidation.Failure($"Job Order #{job.JobOrderId} has a pending cancellation request. Task execution is suspended.");

        if (isTechnician)
        {
            string? effectiveAssigneeId = context.Set<TaskAssignment>()
                .AsNoTracking()
                .Where(a => a.JobTaskId == task.JobTaskId)
                .Select(a => a.UserId)
                .FirstOrDefault() ?? job.AssignedMechanicUserId;

            if (string.IsNullOrWhiteSpace(actorUserId) || effectiveAssigneeId != actorUserId)
            {
                return MechanicAssignmentValidation.Failure("You are not authorized to update this task. It belongs to another mechanic or the job was reassigned.");
            }

            var assignmentCheck = ValidateTaskAssignment(context, job, task, actorUserId);
            if (!assignmentCheck.IsValid)
                return assignmentCheck;
        }

        return MechanicAssignmentValidation.Success;
    }

    public static WorkshopJobCategory ClassifyServiceName(string? serviceName)
    {
        if (string.IsNullOrWhiteSpace(serviceName)) return WorkshopJobCategory.Unspecified;
        string clean = JobServices.CleanServiceName(serviceName).ToLowerInvariant();

        if (clean.Contains("detail") || clean.Contains("wash") || clean.Contains("wax") ||
            clean.Contains("polish") || clean.Contains("ceramic") || clean.Contains("tint") ||
            clean.Contains("paint protection") || clean.Contains("interior clean") ||
            clean.Contains("buffing") || clean.Contains("headlight") || clean.Contains("degreas") ||
            clean.Contains("acid rain") || clean.Contains("leather") || clean.Contains("ppf") ||
            clean.Contains("wrapping"))
        {
            return WorkshopJobCategory.Detailing;
        }

        if (clean.Contains("oil") || clean.Contains("brake") || clean.Contains("alignment") ||
            clean.Contains("air-con") || clean.Contains("air condition") || clean.Contains("battery") ||
            clean.Contains("engine") || clean.Contains("spark") || clean.Contains("suspension") ||
            clean.Contains("shock") || clean.Contains("transmission") || clean.Contains("tire") ||
            clean.Contains("tyre") || clean.Contains("camber") || clean.Contains("clutch") ||
            clean.Contains("radiator") || clean.Contains("alternator") || clean.Contains("tune-up"))
        {
            return WorkshopJobCategory.Mechanical;
        }

        return WorkshopJobCategory.Mechanical;
    }

    public static WorkshopJobCategory DetermineJobCategory(JobOrder job, IEnumerable<JobTask>? tasks = null)
    {
        var taskList = tasks?.ToList() ?? job.Tasks?.ToList();
        if (taskList != null && taskList.Count > 0)
        {
            bool hasMechanical = false;
            bool hasDetailing = false;

            foreach (var t in taskList)
            {
                string name = !string.IsNullOrWhiteSpace(t.ServiceId)
                    ? t.ServiceId
                    : (!string.IsNullOrWhiteSpace(t.ServiceNameSnapshot)
                        ? t.ServiceNameSnapshot
                        : (t.ServiceCatalog?.Name ?? ""));

                var cat = ClassifyServiceName(name);
                if (cat == WorkshopJobCategory.Mechanical) hasMechanical = true;
                if (cat == WorkshopJobCategory.Detailing) hasDetailing = true;
            }

            if (hasMechanical && hasDetailing) return WorkshopJobCategory.Mixed;
            if (hasDetailing) return WorkshopJobCategory.Detailing;
            if (hasMechanical) return WorkshopJobCategory.Mechanical;
        }

        // Secondary check via Estimate reference / Inquiry notes
        if (!string.IsNullOrWhiteSpace(job.EstimateId))
        {
            var estCat = ClassifyServiceName(job.EstimateId);
            if (estCat != WorkshopJobCategory.Unspecified) return estCat;
        }

        if (!string.IsNullOrWhiteSpace(job.InquiryNotes))
        {
            var inqCat = ClassifyServiceName(job.InquiryNotes);
            if (inqCat != WorkshopJobCategory.Unspecified) return inqCat;
        }

        return WorkshopJobCategory.Unspecified;
    }

    public static bool IsRoleCompatibleWithJob(WorkshopRoleType roleType, WorkshopJobCategory category, out string? reason)
    {
        reason = null;
        switch (roleType)
        {
            case WorkshopRoleType.LeadMechanic:
                // Lead Mechanics hold workshop supervision qualifications across both Mechanical and Detailing domains.
                return true;

            case WorkshopRoleType.AutomotiveMechanic:
                if (category == WorkshopJobCategory.Detailing)
                {
                    reason = "Automotive Mechanics are not qualified for detailing jobs. Detailing jobs require a Detailing Technician or Lead Mechanic.";
                    return false;
                }
                if (category == WorkshopJobCategory.Mixed)
                {
                    reason = "Automotive Mechanics are not qualified for detailing tasks in mixed jobs. Mixed jobs require a qualified Lead Mechanic.";
                    return false;
                }
                return true;

            case WorkshopRoleType.DetailingTechnician:
                if (category == WorkshopJobCategory.Mechanical)
                {
                    reason = "Detailing Technicians are not qualified for mechanical repair jobs. Mechanical jobs require an Automotive Mechanic or Lead Mechanic.";
                    return false;
                }
                if (category == WorkshopJobCategory.Mixed)
                {
                    reason = "Detailing Technicians are not qualified for mechanical repair services in mixed jobs. Mixed jobs require a qualified Lead Mechanic.";
                    return false;
                }
                return true;

            default:
                reason = "The staff member does not have an eligible workshop mechanic role (Lead Mechanic, Automotive Mechanic, or Detailing Technician).";
                return false;
        }
    }

    public static WorkshopJobCategory ResolveTaskCategory(JobTask task, ServiceOffering? catalog = null)
    {
        if (!string.IsNullOrWhiteSpace(task.CategorySnapshot))
        {
            if (task.CategorySnapshot.Equals("Detailing", StringComparison.OrdinalIgnoreCase)) return WorkshopJobCategory.Detailing;
            if (task.CategorySnapshot.Equals("Mechanical", StringComparison.OrdinalIgnoreCase)) return WorkshopJobCategory.Mechanical;
        }

        if (catalog != null && !string.IsNullOrWhiteSpace(catalog.Category))
        {
            if (catalog.Category.Equals("Detailing", StringComparison.OrdinalIgnoreCase)) return WorkshopJobCategory.Detailing;
            if (catalog.Category.Equals("Mechanical", StringComparison.OrdinalIgnoreCase)) return WorkshopJobCategory.Mechanical;
        }

        string serviceName = !string.IsNullOrWhiteSpace(task.ServiceNameSnapshot)
            ? task.ServiceNameSnapshot
            : (!string.IsNullOrWhiteSpace(task.ServiceId) ? task.ServiceId : (task.ServiceCatalog?.Name ?? ""));

        var def = JobServices.DetailedCatalog.FirstOrDefault(c => c.Name.Equals(JobServices.CleanServiceName(serviceName), StringComparison.OrdinalIgnoreCase));
        if (def != null)
        {
            return def.Category.Equals("Detailing", StringComparison.OrdinalIgnoreCase)
                ? WorkshopJobCategory.Detailing
                : WorkshopJobCategory.Mechanical;
        }

        return ClassifyServiceName(serviceName);
    }

    public static MechanicAssignmentValidation ValidateTaskAssignment(
        DbContext context,
        JobOrder job,
        JobTask task,
        string? assigneeUserId)
    {
        if (!TryResolveAndValidateRole(context, assigneeUserId, out string staffDisplayName, out string staffRole, out WorkshopRoleType roleType, out string? error))
            return MechanicAssignmentValidation.Failure(error!);

        string serviceName = !string.IsNullOrWhiteSpace(task.ServiceNameSnapshot)
            ? task.ServiceNameSnapshot
            : (!string.IsNullOrWhiteSpace(task.ServiceId) ? task.ServiceId : (task.ServiceCatalog?.Name ?? ""));
        var taskCategory = ResolveTaskCategory(task);
        if (!IsRoleCompatibleWithJob(roleType, taskCategory, out string? specialtyError))
        {
            return MechanicAssignmentValidation.Failure(
                $"Incompatible task assignment: {specialtyError} (Service: '{serviceName}', Assigned: '{staffDisplayName}', Role: '{staffRole}').");
        }

        return MechanicAssignmentValidation.Success;
    }

    public static MechanicAssignmentValidation ValidateJobTeamReadiness(
        DbContext context,
        JobOrder job)
    {
        var activeTasks = context.Set<JobTask>()
            .AsNoTracking()
            .Where(t => t.JobOrderId == job.JobOrderId && t.Status != "Cancelled" && t.Status != "Withdrawn")
            .ToList();

        if (activeTasks.Count == 0)
            return MechanicAssignmentValidation.Failure("Job must have at least one authorized service task.");

        var taskIds = activeTasks.Select(t => t.JobTaskId).ToList();
        var taskAssignMap = context is TenantCrmDbContext
            ? context.Set<TaskAssignment>().AsNoTracking()
                .Where(a => taskIds.Contains(a.JobTaskId))
                .ToDictionary(a => a.JobTaskId, a => a.UserId)
            : new Dictionary<int, string>();

        bool hasMechanical = false;
        bool hasDetailing = false;
        foreach (var t in activeTasks)
        {
            var cat = ResolveTaskCategory(t);
            if (cat == WorkshopJobCategory.Mechanical) hasMechanical = true;
            if (cat == WorkshopJobCategory.Detailing) hasDetailing = true;

            string? effectiveUserId = taskAssignMap.TryGetValue(t.JobTaskId, out string? taUid) && !string.IsNullOrWhiteSpace(taUid)
                ? taUid
                : job.AssignedMechanicUserId;

            if (string.IsNullOrWhiteSpace(effectiveUserId))
                return MechanicAssignmentValidation.Failure($"Task '{t.ServiceNameSnapshot ?? t.ServiceId}' does not have an assigned specialist.");

            var check = ValidateTaskAssignment(context, job, t, effectiveUserId);
            if (!check.IsValid)
                return check;
        }

        if (hasMechanical && hasDetailing)
        {
            if (string.IsNullOrWhiteSpace(job.AssignedMechanicUserId))
                return MechanicAssignmentValidation.Failure("Mixed Mechanical & Detailing jobs require a Lead Mechanic selected as Job Lead.");

            if (!TryResolveAndValidateRole(context, job.AssignedMechanicUserId, out string leadName, out string leadRole, out WorkshopRoleType leadRoleType, out string? leadError))
                return MechanicAssignmentValidation.Failure(leadError!);

            if (leadRoleType != WorkshopRoleType.LeadMechanic)
                return MechanicAssignmentValidation.Failure($"Mixed jobs require a Lead Mechanic as Job Lead (Current: '{leadName}', Role: '{leadRole}').");
        }

        return MechanicAssignmentValidation.Success;
    }

    public static MechanicAssignmentValidation ValidateAssignment(
        DbContext context,
        JobOrder job,
        string? mechanicUserId,
        IEnumerable<JobTask>? tasks = null)
    {
        if (!TryResolveAndValidateRole(context, mechanicUserId, out string staffDisplayName, out string staffRole, out WorkshopRoleType roleType, out string? error))
            return MechanicAssignmentValidation.Failure(error!);

        // Validate Service Category & Specialty Compatibility
        IEnumerable<JobTask> jobTasks = tasks ?? job.Tasks;
        if ((jobTasks == null || !jobTasks.Any()) && job.JobOrderId > 0)
        {
            jobTasks = context.Set<JobTask>().AsNoTracking().Where(t => t.JobOrderId == job.JobOrderId).ToList();
        }

        var category = DetermineJobCategory(job, jobTasks);
        if (!IsRoleCompatibleWithJob(roleType, category, out string? specialtyError))
        {
            return MechanicAssignmentValidation.Failure(
                $"Incompatible workshop assignment: {specialtyError} (Assigned: '{staffDisplayName}', Role: '{staffRole}').");
        }

        return MechanicAssignmentValidation.Success;
    }

    private static bool TryResolveAndValidateRole(
        DbContext context,
        string? mechanicUserId,
        out string staffDisplayName,
        out string staffRole,
        out WorkshopRoleType roleType,
        out string? errorMessage)
    {
        staffDisplayName = string.Empty;
        staffRole = string.Empty;
        roleType = WorkshopRoleType.Unknown;
        errorMessage = null;

        if (string.IsNullOrWhiteSpace(mechanicUserId))
        {
            errorMessage = "Assign an active eligible mechanic before saving assignment.";
            return false;
        }

        if (context is MasterCrmDbContext legacyDb)
        {
            var staff = legacyDb.Staff.AsNoTracking().FirstOrDefault(s => s.StaffId == mechanicUserId);
            if (staff == null)
            {
                errorMessage = "The assigned mechanic was not found in the staff directory. Assign an active eligible mechanic.";
                return false;
            }
            if (!staff.IsActive)
            {
                errorMessage = $"The assigned mechanic '{staff.DisplayName}' is inactive. Reassign the job to an active, eligible mechanic.";
                return false;
            }
            staffDisplayName = staff.DisplayName;
            staffRole = staff.Role;
        }
        else if (context is TenantCrmDbContext tenantDb)
        {
            if (tenantDb.StaffValidator != null)
            {
                (bool Exists, bool IsActive, string Role)? val;
                try
                {
                    val = tenantDb.StaffValidator(mechanicUserId);
                }
                catch
                {
                    errorMessage = "Unable to verify workshop staff membership and role in the central directory. Ensure the staff validator or platform directory is available.";
                    return false;
                }

                if (val != null && val.Value.Exists)
                {
                    if (!val.Value.IsActive)
                    {
                        errorMessage = "The assigned mechanic is inactive in this tenant. Reassign the job to an active, eligible mechanic.";
                        return false;
                    }
                    staffDisplayName = mechanicUserId;
                    staffRole = val.Value.Role;
                }
                else if (TryResolveDirectoryStaff(tenantDb, mechanicUserId, out var dirName, out var dirRole, out var dirActive))
                {
                    if (!dirActive)
                    {
                        errorMessage = $"The assigned workshop technician '{dirName}' is inactive. Reassign the job to an active, eligible mechanic.";
                        return false;
                    }
                    staffDisplayName = dirName;
                    staffRole = dirRole;
                }
                else if (TryResolveLegacyTenantStaff(tenantDb, mechanicUserId, out var legacyName, out var legacyRole, out var legacyActive))
                {
                    if (!legacyActive)
                    {
                        errorMessage = $"The assigned historical mechanic '{legacyName}' is inactive in the staff directory. Reassign the job to an active, eligible mechanic.";
                        return false;
                    }
                    staffDisplayName = legacyName;
                    staffRole = legacyRole;
                }
                else
                {
                    errorMessage = "The assigned mechanic was not found in the tenant staff directory. Assign an active eligible mechanic.";
                    return false;
                }
            }
            else
            {
                try
                {
                    string tenantId = tenantDb.DatabaseIdentity.AsNoTracking().Select(d => d.TenantId).FirstOrDefault() ?? "tenant-a";
                    string conn = Environment.GetEnvironmentVariable("REVCARE_PLATFORM_MASTER")
                        ?? "Server=(localdb)\\MSSQLLocalDB;Database=RevCare_PlatformMaster;Trusted_Connection=True;TrustServerCertificate=True;Connect Timeout=30";
                    using var master = new PlatformMasterDbContext(new DbContextOptionsBuilder<PlatformMasterDbContext>()
                        .UseSqlServer(conn, sql => sql.EnableRetryOnFailure(3)).Options);
                    var membership = master.Memberships.AsNoTracking().FirstOrDefault(m => m.TenantId == tenantId && m.UserId == mechanicUserId);
                    if (membership != null)
                    {
                        if (!membership.IsActive)
                        {
                            errorMessage = "The assigned mechanic is inactive in this tenant. Reassign the job to an active, eligible mechanic.";
                            return false;
                        }
                        staffDisplayName = membership.DisplayName ?? mechanicUserId;
                        staffRole = membership.Role;
                    }
                    else if (TryResolveDirectoryStaff(tenantDb, mechanicUserId, out var dirName, out var dirRole, out var dirActive))
                    {
                        if (!dirActive)
                        {
                            errorMessage = $"The assigned workshop technician '{dirName}' is inactive. Reassign the job to an active, eligible mechanic.";
                            return false;
                        }
                        staffDisplayName = dirName;
                        staffRole = dirRole;
                    }
                    else if (TryResolveLegacyTenantStaff(tenantDb, mechanicUserId, out var legacyName, out var legacyRole, out var legacyActive))
                    {
                        if (!legacyActive)
                        {
                            errorMessage = $"The assigned historical mechanic '{legacyName}' is inactive in the staff directory. Reassign the job to an active, eligible mechanic.";
                            return false;
                        }
                        staffDisplayName = legacyName;
                        staffRole = legacyRole;
                    }
                    else
                    {
                        errorMessage = "The assigned mechanic does not have active membership in the current tenant. Assign an active eligible mechanic.";
                        return false;
                    }
                }
                catch (InvalidOperationException ex) when (ex.InnerException is null)
                {
                    throw;
                }
                catch
                {
                    errorMessage = "Unable to verify workshop staff membership and role in the central directory. Ensure the staff validator or platform directory is available.";
                    return false;
                }
            }
        }
        else
        {
            errorMessage = "Unsupported database context for staff validation.";
            return false;
        }

        roleType = NormalizeRole(staffRole);
        if (!IsEligibleWorkshopRole(roleType))
        {
            errorMessage = $"The assigned staff member '{staffDisplayName}' has role '{staffRole}', which is not an eligible workshop mechanic role. Only Lead Mechanic, Automotive Mechanic, and Detailing Technician may be assigned.";
            return false;
        }

        return true;
    }

    private static bool TryResolveDirectoryStaff(
        TenantCrmDbContext tenantDb,
        string mechanicUserId,
        out string displayName,
        out string role,
        out bool isActive)
    {
        displayName = string.Empty;
        role = string.Empty;
        isActive = false;

        if (string.IsNullOrWhiteSpace(mechanicUserId))
            return false;

        try
        {
            var dir = tenantDb.Staff.AsNoTracking().FirstOrDefault(s => s.UserId == mechanicUserId);
            if (dir == null || dir.HasLoginAccount || string.IsNullOrWhiteSpace(dir.Role))
                return false;

            displayName = dir.DisplayName;
            role = dir.Role;
            isActive = dir.IsActive;
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static bool TryResolveLegacyTenantStaff(
        TenantCrmDbContext tenantDb,
        string mechanicUserId,
        out string displayName,
        out string role,
        out bool isActive)
    {
        displayName = string.Empty;
        role = string.Empty;
        isActive = false;

        // Only match explicit non-GUID historical StaffId keys in dbo.Staff; never match by name or GUIDs.
        if (string.IsNullOrWhiteSpace(mechanicUserId) || Guid.TryParse(mechanicUserId, out _) || !tenantDb.Database.IsRelational())
            return false;

        try
        {
            var conn = tenantDb.Database.GetDbConnection();
            bool closeAfter = conn.State != System.Data.ConnectionState.Open;
            if (closeAfter) conn.Open();
            try
            {
                using var cmd = conn.CreateCommand();
                cmd.CommandText = "IF COL_LENGTH('dbo.Staff', 'StaffId') IS NOT NULL SELECT TOP (1) DisplayName, Role, IsActive FROM dbo.Staff WHERE StaffId = @staffId";
                var param = cmd.CreateParameter();
                param.ParameterName = "@staffId";
                param.Value = mechanicUserId;
                cmd.Parameters.Add(param);

                using var reader = cmd.ExecuteReader();
                if (reader.Read())
                {
                    displayName = reader.IsDBNull(0) ? mechanicUserId : reader.GetString(0);
                    role = reader.IsDBNull(1) ? string.Empty : reader.GetString(1);
                    isActive = !reader.IsDBNull(2) && reader.GetBoolean(2);
                    return true;
                }
            }
            finally
            {
                if (closeAfter) conn.Close();
            }
        }
        catch
        {
            return false;
        }

        return false;
    }
}
