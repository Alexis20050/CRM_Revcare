using System.Security.Claims;
using crm.domain.entities;
using CRM.infrastructure.data;
using CRM.infrastructure.services;
using Microsoft.EntityFrameworkCore;

namespace CRM.api;

public static class WorkforceEndpoints
{
    public static bool CanTransition(ClaimsPrincipal user, string status) => status switch
    {
        "In Progress" => TenantPermissions.Has(user, "Jobs.Start"),
        "Completed" => TenantPermissions.Has(user, "Jobs.Complete"),
        "Released" => TenantPermissions.Has(user, "Jobs.Release"),
        _ => false
    };
    public static void MapWorkforceEndpoints(this WebApplication app)
    {
        var crm = app.MapGroup("/crm").RequireAuthorization("TenantOperations");
        crm.MapGet("/workshop/jobs/{id:int}/work-order", async (int id, TenantCrmDbContext db, PlatformMasterDbContext master, ClaimsPrincipal user, IConfiguration config) =>
        {
            var job = await db.JobOrders.AsNoTracking().FirstOrDefaultAsync(j => j.JobOrderId == id);
            if (job == null) return Results.NotFound();
            int? userBranchId = TenantPermissions.GetUserBranchId(user);
            if (!db.IsLegacyPrototypeTenantA && userBranchId.HasValue && job.BranchId.HasValue && job.BranchId.Value != userBranchId.Value)
            {
                return Results.NotFound();
            }

            string tenantId = user.FindFirst("tenant_id")?.Value
                ?? (await db.DatabaseIdentity.Select(d => d.TenantId).FirstOrDefaultAsync())
                ?? "tenant-a";

            var tenantReg = await master.Tenants.AsNoTracking().FirstOrDefaultAsync(t => t.TenantId == tenantId);
            var tenantSection = config.GetSection($"Tenants:{tenantId}");

            string bName = tenantSection["Name"] ?? tenantReg?.DisplayName ?? "RevCare Auto Hub";
            string? bTagline = tenantSection["Tagline"];
            string? bAddress = tenantSection["Address"];
            string? bContact = tenantSection["Contact"];

            var businessDetails = new
            {
                name = bName,
                tagline = bTagline,
                address = bAddress,
                contact = bContact
            };

            string userId = user.FindFirstValue(ClaimTypes.NameIdentifier)!;
            bool isTech = TenantPermissions.Technician(user);

            if (isTech)
            {
                var dirIdsSameRole = await WorkshopEndpointHelpers.GetSharedDirectoryIdsForCallerAsync(db, user);

                bool isAssignedToJob = job.AssignedMechanicUserId == userId
                    || (!string.IsNullOrWhiteSpace(job.AssignedMechanicUserId) && dirIdsSameRole.Contains(job.AssignedMechanicUserId))
                    || await db.TaskAssignments.AsNoTracking().AnyAsync(ta =>
                        (ta.UserId == userId || dirIdsSameRole.Contains(ta.UserId))
                        && db.JobTasks.Any(t => t.JobTaskId == ta.JobTaskId && t.JobOrderId == id));
                if (!isAssignedToJob) return Results.Forbid();
            }

            var customerName = (await db.Customers.AsNoTracking()
                .Where(c => c.CustomerId == job.CustomerId)
                .FirstOrDefaultAsync())?.FullName ?? "Customer";

            var staffLookup = await WorkshopEndpointHelpers.BuildStaffDisplayLookupAsync(db, master, tenantId);

            var rawWorkOrderTasks = await (from task in db.JobTasks.AsNoTracking()
                join ta in db.TaskAssignments.AsNoTracking() on task.JobTaskId equals ta.JobTaskId into taRows
                from ta in taRows.DefaultIfEmpty()
                where task.JobOrderId == id
                select new
                {
                    task.JobTaskId,
                    task.ServiceId,
                    task.Remarks,
                    task.Status,
                    AssignedUserId = ta != null ? ta.UserId : job.AssignedMechanicUserId
                }).OrderBy(t => t.JobTaskId).ToListAsync();

            var tasks = rawWorkOrderTasks.Select(t =>
            {
                var disp = WorkshopEndpointHelpers.ResolveMechanicDisplay(t.AssignedUserId, job.AssignedMechanic, staffLookup);
                return new
                {
                    t.JobTaskId,
                    t.ServiceId,
                    t.Remarks,
                    t.Status,
                    t.AssignedUserId,
                    AssignedTo = disp.DisplayName
                };
            }).ToList();

            return Results.Ok(new
            {
                jobOrderId = job.JobOrderId,
                estimateReference = job.EstimateNumber,
                customerName,
                vehicleDetails = job.VehicleDisplay,
                intakeNotes = job.InquiryNotes ?? "",
                jobStatus = job.Status,
                businessDetails,
                tasks = tasks.Select(t => new
                {
                    taskId = t.JobTaskId,
                    serviceName = t.ServiceId,
                    assignedTechnician = t.AssignedTo,
                    status = t.Status,
                    notes = t.Remarks
                })
            });
        });
        crm.MapGet("/workshop/assignment-history", async (TenantCrmDbContext db) => Results.Ok(await db.AssignmentHistory.AsNoTracking().OrderByDescending(h => h.Id).Take(500).ToListAsync()));
        crm.MapGet("/workshop", async (string? assigneeUserId, TenantCrmDbContext db, PlatformMasterDbContext master, ClaimsPrincipal user) =>
        {
            string id = user.FindFirstValue(ClaimTypes.NameIdentifier)!;
            string callerBaseRole = TenantPermissions.ExtractBaseRole(user.FindFirstValue("tenant_role"));
            int? userBranchId = TenantPermissions.GetUserBranchId(user);
            bool assignedOnly = TenantPermissions.Technician(user);
            string tenantId = user.FindFirst("tenant_id")?.Value
                ?? (await db.DatabaseIdentity.AsNoTracking().Select(d => d.TenantId).FirstOrDefaultAsync())
                ?? "tenant-a";
            var staffLookup = await WorkshopEndpointHelpers.BuildStaffDisplayLookupAsync(db, master, tenantId);
            var activeMemberships = await master.Memberships.AsNoTracking()
                .Where(m => m.TenantId == tenantId && m.IsActive)
                .Select(m => new { m.UserId, m.Role })
                .ToListAsync();
            var allStaffRows = await db.Staff.AsNoTracking().ToListAsync();
            var activeRoleMap = activeMemberships
                .GroupBy(m => m.UserId, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.First().Role, StringComparer.OrdinalIgnoreCase);
            foreach (var ds in allStaffRows.Where(s => !s.HasLoginAccount && s.IsActive && !string.IsNullOrWhiteSpace(s.Role)))
            {
                activeRoleMap.TryAdd(ds.UserId, ds.Role);
            }
            var activeStaffIds = allStaffRows
                .Where(s => s.HasLoginAccount || s.IsActive)
                .Select(s => s.UserId)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            var staffMetaMap = allStaffRows.ToDictionary(s => s.UserId, StringComparer.OrdinalIgnoreCase);
            string? callerBranchCode = TenantPermissions.ExtractBranchCode(user.FindFirstValue("tenant_role"));
            var sharedDirectoryIds = allStaffRows
                .Where(s => !s.HasLoginAccount && s.IsActive && WorkshopEndpointHelpers.IsMatchingSharedDirectoryRole(s.Role, callerBaseRole, callerBranchCode))
                .Select(s => s.UserId)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            var pendingCancelJobIds = !db.IsLegacyPrototypeTenantA
                ? (await db.JobCancellationRequests.AsNoTracking()
                    .Where(r => r.Status == "Pending Review" || r.Status == "Requires Information" || r.Status == "Approved" || r.Status == "Pending Refund")
                    .Select(r => r.JobOrderId)
                    .Distinct()
                    .ToListAsync()).ToHashSet()
                : new HashSet<int>();

            bool ComputeTaskReady(string? taskStatus, string? jobStatus, int jobOrderId, string? assignedUserId, string? serviceName, out string qualification)
            {
                var cat = MechanicEligibilityService.ClassifyServiceName(serviceName);
                qualification = cat switch
                {
                    WorkshopJobCategory.Mechanical => "Mechanical",
                    WorkshopJobCategory.Detailing => "Detailing",
                    _ => "General"
                };
                if (!string.Equals(taskStatus, "Pending", StringComparison.OrdinalIgnoreCase)) return false;
                if (!string.Equals(jobStatus, "In Progress", StringComparison.OrdinalIgnoreCase)) return false;
                if (pendingCancelJobIds.Contains(jobOrderId)) return false;
                if (string.IsNullOrWhiteSpace(assignedUserId)) return false;
                if (!activeStaffIds.Contains(assignedUserId) || !activeRoleMap.TryGetValue(assignedUserId, out string? role))
                    return false;
                var roleType = MechanicEligibilityService.NormalizeRole(role);
                return MechanicEligibilityService.IsEligibleWorkshopRole(roleType)
                    && MechanicEligibilityService.IsRoleCompatibleWithJob(roleType, cat, out _);
            }

            if (assignedOnly)
            {
                var techQuery = from task in db.JobTasks.AsNoTracking()
                    join job in db.JobOrders on task.JobOrderId equals job.JobOrderId
                    join ta in db.TaskAssignments.AsNoTracking() on task.JobTaskId equals ta.JobTaskId into taRows
                    from ta in taRows.DefaultIfEmpty()
                    join work in db.TaskWork on task.JobTaskId equals work.JobTaskId into workRows
                    from work in workRows.DefaultIfEmpty()
                    where (ta != null ? ta.UserId : job.AssignedMechanicUserId) == id
                       || sharedDirectoryIds.Contains((ta != null ? ta.UserId : job.AssignedMechanicUserId) ?? "")
                    select new { task, job, ta, work };

                if (!string.IsNullOrWhiteSpace(assigneeUserId))
                {
                    techQuery = techQuery.Where(x => (x.ta != null ? x.ta.UserId : x.job.AssignedMechanicUserId) == assigneeUserId);
                }

                if (!db.IsLegacyPrototypeTenantA)
                {
                    techQuery = techQuery.Where(x => !x.job.IsArchived);
                }

                if (!db.IsLegacyPrototypeTenantA && userBranchId.HasValue)
                {
                    techQuery = techQuery.Where(x => x.job.BranchId == userBranchId.Value);
                }

                var techRows = await techQuery
                    .OrderByDescending(x => x.job.JobOrderId).ThenBy(x => x.task.JobTaskId)
                    .Select(x => new
                    {
                        x.task.JobTaskId,
                        x.task.JobOrderId,
                        VehicleDetails = x.job.VehicleDisplay,
                        JobStatus = x.job.Status,
                        Customer = db.Customers.Where(c => c.CustomerId == x.job.CustomerId).Select(c => (c.FirstName + " " + c.LastName).Trim()).FirstOrDefault(),
                        x.task.ServiceId,
                        x.task.ServiceNameSnapshot,
                        x.task.Remarks,
                        x.task.Status,
                        x.task.RowVersion,
                        AssignedUserId = x.ta != null ? x.ta.UserId : x.job.AssignedMechanicUserId,
                        FallbackAssignedName = x.ta != null ? null : x.job.AssignedMechanic,
                        StartedAtUtc = x.work == null ? null : x.work.StartedAtUtc,
                        FinishedAtUtc = x.work == null ? null : x.work.FinishedAtUtc,
                        IntakeNotes = x.job.InquiryNotes,
                        JobTaskCount = db.JobTasks.Count(t => t.JobOrderId == x.job.JobOrderId && t.Status != "Cancelled" && t.Status != "Withdrawn"),
                        JobDoneCount = db.JobTasks.Count(t => t.JobOrderId == x.job.JobOrderId && (t.Status == "Done" || t.Status == "Completed")),
                        JobRowVersion = x.job.RowVersion
                    }).ToListAsync();

                return Results.Ok(techRows.Select(x =>
                {
                    var mech = WorkshopEndpointHelpers.ResolveMechanicDisplay(x.AssignedUserId, x.FallbackAssignedName, staffLookup);
                    bool isReady = ComputeTaskReady(x.Status, x.JobStatus, x.JobOrderId, x.AssignedUserId, x.ServiceNameSnapshot ?? x.ServiceId, out string reqQual);
                    bool pendingCancel = pendingCancelJobIds.Contains(x.JobOrderId);
                    staffMetaMap.TryGetValue(x.AssignedUserId ?? "", out var assigneeMeta);
                    bool requiresPin = assigneeMeta != null && !string.IsNullOrWhiteSpace(assigneeMeta.PinHash);
                    return new
                    {
                        x.JobTaskId,
                        x.JobOrderId,
                        x.VehicleDetails,
                        x.JobStatus,
                        x.Customer,
                        x.ServiceId,
                        x.ServiceNameSnapshot,
                        x.Remarks,
                        x.Status,
                        x.RowVersion,
                        x.AssignedUserId,
                        AssignedTo = mech.DisplayName,
                        HasLoginAccount = assigneeMeta?.HasLoginAccount ?? true,
                        RequiresPin = requiresPin,
                        IsRoleLabelMechanicName = mech.IsRoleLabel,
                        IsMechanicUnresolved = mech.IsUnresolved,
                        RequiredQualification = reqQual,
                        IsPendingCancellation = pendingCancel,
                        IsReadyToStart = isReady,
                        IsPersonallyExecutable = isReady,
                        x.StartedAtUtc,
                        x.FinishedAtUtc,
                        x.IntakeNotes,
                        x.JobTaskCount,
                        x.JobDoneCount,
                        x.JobRowVersion
                    };
                }));
            }

            var generalQuery = from task in db.JobTasks.AsNoTracking()
                join job in db.JobOrders on task.JobOrderId equals job.JobOrderId
                join ta in db.TaskAssignments.AsNoTracking() on task.JobTaskId equals ta.JobTaskId into taRows
                from ta in taRows.DefaultIfEmpty()
                join work in db.TaskWork on task.JobTaskId equals work.JobTaskId into workRows
                from work in workRows.DefaultIfEmpty()
                select new { task, job, ta, work };

            if (!db.IsLegacyPrototypeTenantA)
            {
                generalQuery = generalQuery.Where(x => !x.job.IsArchived);
            }

            if (!db.IsLegacyPrototypeTenantA && userBranchId.HasValue)
            {
                generalQuery = generalQuery.Where(x => x.job.BranchId == userBranchId.Value);
            }

            var rawTasks = await generalQuery
                .OrderByDescending(x => x.job.JobOrderId).ThenBy(x => x.task.JobTaskId)
                .Select(x => new
                {
                    x.task.JobTaskId,
                    x.task.JobOrderId,
                    VehicleDetails = x.job.VehicleDisplay,
                    JobStatus = x.job.Status,
                    Customer = db.Customers.Where(c => c.CustomerId == x.job.CustomerId).Select(c => (c.FirstName + " " + c.LastName).Trim()).FirstOrDefault(),
                    x.task.ServiceId,
                    x.task.ServiceNameSnapshot,
                    x.task.Remarks,
                    x.task.Status,
                    x.task.RowVersion,
                    AssignedUserId = x.ta != null ? x.ta.UserId : x.job.AssignedMechanicUserId,
                    AssignedMechanic = x.ta != null ? null : x.job.AssignedMechanic,
                    ResponsibleMechanicUserId = x.job.AssignedMechanicUserId,
                    ResponsibleMechanicFallback = x.job.AssignedMechanic,
                    StartedAtUtc = x.work == null ? null : x.work.StartedAtUtc,
                    FinishedAtUtc = x.work == null ? null : x.work.FinishedAtUtc,
                    IntakeNotes = x.job.InquiryNotes,
                    JobTaskCount = db.JobTasks.Count(t => t.JobOrderId == x.job.JobOrderId && t.Status != "Cancelled" && t.Status != "Withdrawn"),
                    JobDoneCount = db.JobTasks.Count(t => t.JobOrderId == x.job.JobOrderId && (t.Status == "Done" || t.Status == "Completed")),
                    JobRowVersion = x.job.RowVersion
                }).ToListAsync();

            var emptyJobsQuery = db.JobOrders.AsNoTracking()
                .Where(job => !db.JobTasks.Any(t => t.JobOrderId == job.JobOrderId));
            if (!db.IsLegacyPrototypeTenantA)
            {
                emptyJobsQuery = emptyJobsQuery.Where(job => !job.IsArchived);
            }
            if (!db.IsLegacyPrototypeTenantA && userBranchId.HasValue)
            {
                emptyJobsQuery = emptyJobsQuery.Where(job => job.BranchId == userBranchId.Value);
            }

            var emptyJobs = await emptyJobsQuery
                .OrderByDescending(job => job.JobOrderId)
                .Select(job => new
                {
                    JobTaskId = 0,
                    JobOrderId = job.JobOrderId,
                    VehicleDetails = job.VehicleDisplay,
                    JobStatus = job.Status,
                    Customer = db.Customers.Where(c => c.CustomerId == job.CustomerId).Select(c => (c.FirstName + " " + c.LastName).Trim()).FirstOrDefault(),
                    ServiceId = "(No services requested)",
                    ServiceNameSnapshot = (string?)"(No services requested)",
                    Remarks = "",
                    Status = "Pending",
                    RowVersion = job.RowVersion,
                    AssignedUserId = job.AssignedMechanicUserId,
                    job.AssignedMechanic,
                    ResponsibleMechanicUserId = job.AssignedMechanicUserId,
                    ResponsibleMechanicFallback = job.AssignedMechanic,
                    StartedAtUtc = (DateTime?)null,
                    FinishedAtUtc = (DateTime?)null,
                    IntakeNotes = job.InquiryNotes,
                    JobTaskCount = 0,
                    JobDoneCount = 0,
                    JobRowVersion = job.RowVersion
                }).ToListAsync();

            var combined = rawTasks.Concat(emptyJobs)
                .OrderByDescending(r => r.JobOrderId)
                .ThenBy(r => r.JobTaskId)
                .Select(x =>
                {
                    var mech = WorkshopEndpointHelpers.ResolveMechanicDisplay(x.AssignedUserId, x.AssignedMechanic, staffLookup);
                    var resp = WorkshopEndpointHelpers.ResolveMechanicDisplay(x.ResponsibleMechanicUserId, x.ResponsibleMechanicFallback, staffLookup);
                    bool pendingCancel = pendingCancelJobIds.Contains(x.JobOrderId);
                    bool isReady = ComputeTaskReady(x.Status, x.JobStatus, x.JobOrderId, x.AssignedUserId, x.ServiceNameSnapshot ?? x.ServiceId, out string reqQual) && x.JobTaskId > 0;
                    bool jobReadyComplete = string.Equals(x.JobStatus, "In Progress", StringComparison.OrdinalIgnoreCase)
                        && !pendingCancel
                        && x.JobTaskCount > 0
                        && x.JobDoneCount >= x.JobTaskCount;
                    string? assignedRole = !string.IsNullOrWhiteSpace(x.AssignedUserId) && activeRoleMap.TryGetValue(x.AssignedUserId, out string? r) ? r : null;
                    bool isOperationalAssignee = assignedRole != null;
                    bool isPersonallyExec = x.JobTaskId > 0
                        && string.Equals(x.Status, "Pending", StringComparison.OrdinalIgnoreCase)
                        && string.Equals(x.JobStatus, "In Progress", StringComparison.OrdinalIgnoreCase)
                        && !pendingCancel
                        && string.Equals(x.AssignedUserId, id, StringComparison.OrdinalIgnoreCase)
                        && isReady;
                    return new
                    {
                        x.JobTaskId,
                        x.JobOrderId,
                        x.VehicleDetails,
                        x.JobStatus,
                        x.Customer,
                        x.ServiceId,
                        x.ServiceNameSnapshot,
                        x.Remarks,
                        x.Status,
                        x.RowVersion,
                        x.AssignedUserId,
                        AssignedTo = mech.DisplayName,
                        AssignedStaffRole = assignedRole,
                        IsOperationalAssignee = isOperationalAssignee,
                        IsRoleLabelMechanicName = mech.IsRoleLabel,
                        IsMechanicUnresolved = mech.IsUnresolved,
                        x.ResponsibleMechanicUserId,
                        ResponsibleMechanic = resp.DisplayName,
                        RequiredQualification = reqQual,
                        IsPendingCancellation = pendingCancel,
                        IsReadyToStart = isReady,
                        IsPersonallyExecutable = isPersonallyExec,
                        IsJobReadyForCompletion = jobReadyComplete,
                        x.StartedAtUtc,
                        x.FinishedAtUtc,
                        x.IntakeNotes,
                        x.JobTaskCount,
                        x.JobDoneCount,
                        x.JobRowVersion
                    };
                }).ToList();

            return Results.Ok(combined);
        });
        crm.MapPost("/job-orders/{id:int}/status", async (int id, JobStatusChange request, TenantCrmDbContext db, ClaimsPrincipal user) =>
        {
            if (string.Equals(request.Status, "Cancelled", StringComparison.OrdinalIgnoreCase))
            {
                return Results.Conflict(new { error = "Job cancellation requires the governed cancellation request workflow." });
            }
            if (!CanTransition(user, request.Status)) return Results.Forbid();
            var job = await db.JobOrders.FindAsync(id);
            if (job == null) return Results.NotFound();
            int? userBranchId = TenantPermissions.GetUserBranchId(user);
            if (!db.IsLegacyPrototypeTenantA && userBranchId.HasValue && job.BranchId.HasValue && job.BranchId.Value != userBranchId.Value)
            {
                return Results.NotFound();
            }
            if (request.RowVersion is not { Length: > 0 }) return Results.BadRequest(new { error = "Reload this job before changing its status." });

            if (job.IsArchived) return Results.Conflict(new { error = "Archived job orders cannot transition stages. Restore the job order first." });
            if (job.Status == "Cancelled") return Results.Conflict(new { error = "Cancelled job orders cannot transition to active stages." });

            ReadinessResult readiness = request.Status switch
            {
                "In Progress" => WorkshopReadinessService.EvaluateStartWork(db, job, requireTermsAcceptance: true),
                "Completed" => WorkshopReadinessService.EvaluateCompleteJob(db, job),
                "Released" => WorkshopReadinessService.EvaluateReleaseVehicle(db, job),
                _ => ReadinessResult.Denied($"Unsupported job lifecycle status '{request.Status}'.")
            };
            if (!readiness.IsPermitted)
            {
                return Results.Conflict(new { error = readiness.Message, missing = readiness.MissingRequirements });
            }

            db.Entry(job).Property(x => x.RowVersion).OriginalValue = request.RowVersion;
            if (request.Status == "In Progress" && job.StartedAt.Year < 1900)
            {
                job.StartedAt = DateTime.UtcNow;
            }
            job.Status = request.Status;

            if (request.Status is "Completed" or "Released")
            {
                db.AuditEntries.Add(new AuditEntry
                {
                    OccurredAtUtc = DateTime.UtcNow,
                    Actor = db.AuditActor,
                    EntityType = "JobOrder",
                    Action = request.Status == "Released" ? "VehicleReleased" : "JobCompleted",
                    Changes = System.Text.Json.JsonSerializer.Serialize(new { job.JobOrderId, Status = request.Status })
                });
            }

            await db.SaveChangesAsync();
            // Workshop responses deliberately exclude financial and customer contact data.
            return Results.Ok(new { job.JobOrderId, job.Status, job.StartedAt, job.CompletedAt, job.RowVersion });
        });
        crm.MapGet("/assignees", async (int? branchId, string? category, PlatformMasterDbContext master, TenantCrmDbContext db, ClaimsPrincipal user) =>
        {
            string tenantId = user.FindFirst("tenant_id")?.Value
                ?? (await db.DatabaseIdentity.Select(d => d.TenantId).FirstOrDefaultAsync())
                ?? "tenant-a";
            var allActiveMembers = await master.Memberships.AsNoTracking()
                .Where(m => m.TenantId == tenantId && m.IsActive)
                .ToListAsync();
            var members = allActiveMembers
                .Where(m => MechanicEligibilityService.IsEligibleWorkshopRole(m.Role))
                .ToList();
            string? targetBranchCode = null;
            if (branchId.HasValue && !db.IsLegacyPrototypeTenantA)
            {
                targetBranchCode = await db.Branches.AsNoTracking()
                    .Where(b => b.BranchId == branchId.Value)
                    .Select(b => b.BranchCode)
                    .FirstOrDefaultAsync();
                if (!string.IsNullOrWhiteSpace(targetBranchCode))
                {
                    members = members.Where(m =>
                    {
                        string? code = TenantPermissions.ExtractBranchCode(m.Role);
                        return string.IsNullOrWhiteSpace(code) || string.Equals(code, targetBranchCode, StringComparison.OrdinalIgnoreCase);
                    }).ToList();
                }
            }
            var profiles = await db.Staff.AsNoTracking().ToListAsync();

            var activeTaskLoadsQuery = from ta in db.TaskAssignments.AsNoTracking()
                join t in db.JobTasks.AsNoTracking() on ta.JobTaskId equals t.JobTaskId
                join j in db.JobOrders.AsNoTracking() on t.JobOrderId equals j.JobOrderId
                where j.Status != "Completed" && j.Status != "Released" && j.Status != "Cancelled"
                    && t.Status != "Done" && t.Status != "Completed" && t.Status != "Cancelled" && t.Status != "Withdrawn"
                select new { ta.UserId, t.Status, Job = j };
            if (!db.IsLegacyPrototypeTenantA)
                activeTaskLoadsQuery = activeTaskLoadsQuery.Where(x => !x.Job.IsArchived);

            var activeTaskLoads = await activeTaskLoadsQuery
                .GroupBy(x => new { x.UserId, x.Status })
                .Select(g => new { g.Key.UserId, g.Key.Status, Count = g.Count() })
                .ToListAsync();

            var activeLeadQuery = db.JobOrders.AsNoTracking()
                .Where(j => !string.IsNullOrEmpty(j.AssignedMechanicUserId)
                    && j.Status != "Completed" && j.Status != "Released" && j.Status != "Cancelled");
            if (!db.IsLegacyPrototypeTenantA)
                activeLeadQuery = activeLeadQuery.Where(j => !j.IsArchived);

            var activeLeadCounts = await activeLeadQuery
                .GroupBy(j => j.AssignedMechanicUserId!)
                .Select(g => new { UserId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.UserId, x => x.Count);

            WorkshopJobCategory? filterCategory = category?.Trim().ToLowerInvariant() switch
            {
                "mechanical" => WorkshopJobCategory.Mechanical,
                "detailing" => WorkshopJobCategory.Detailing,
                _ => null
            };

            var memberIds = members.Select(m => m.UserId).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var combinedAssignees = members.Select(m =>
            {
                var p = profiles.FirstOrDefault(x => x.UserId == m.UserId);
                string displayName = p?.DisplayName ?? m.DisplayName ?? "Staff profile required";
                string baseRole = TenantPermissions.ExtractBaseRole(m.Role);
                return (m.UserId, Role: baseRole, DisplayName: displayName, HasLoginAccount: true, RequiresPin: !string.IsNullOrWhiteSpace(p?.PinHash));
            }).Concat(profiles
                .Where(p => !memberIds.Contains(p.UserId) && !p.HasLoginAccount && p.IsActive && MechanicEligibilityService.IsEligibleWorkshopRole(p.Role))
                .Where(p =>
                {
                    if (string.IsNullOrWhiteSpace(targetBranchCode)) return true;
                    string? pBranch = TenantPermissions.ExtractBranchCode(p.Role);
                    return string.IsNullOrWhiteSpace(pBranch) || string.Equals(pBranch, targetBranchCode, StringComparison.OrdinalIgnoreCase);
                })
                .Select(p => (p.UserId, Role: TenantPermissions.ExtractBaseRole(p.Role), p.DisplayName, HasLoginAccount: false, RequiresPin: !string.IsNullOrWhiteSpace(p.PinHash))));

            var list = combinedAssignees
                .Where(m => !filterCategory.HasValue || MechanicEligibilityService.IsRoleCompatibleWithJob(
                    MechanicEligibilityService.NormalizeRole(m.Role), filterCategory.Value, out _))
                .Select(m =>
                {
                    int ongoingCount = activeTaskLoads.Where(x => x.UserId == m.UserId && x.Status == "Ongoing").Sum(x => x.Count);
                    int pendingCount = activeTaskLoads.Where(x => x.UserId == m.UserId && x.Status == "Pending").Sum(x => x.Count);
                    int leadCount = activeLeadCounts.GetValueOrDefault(m.UserId, 0);
                    return new
                    {
                        m.UserId,
                        m.Role,
                        m.DisplayName,
                        m.HasLoginAccount,
                        m.RequiresPin,
                        IsRoleLabelDisplayName = MechanicEligibilityService.IsRoleLabelName(m.DisplayName),
                        OngoingTaskCount = ongoingCount,
                        PendingTaskCount = pendingCount,
                        ActiveTaskCount = ongoingCount + pendingCount,
                        ActiveJobLeadCount = leadCount
                    };
                })
                .OrderBy(x => x.ActiveTaskCount)
                .ThenBy(x => x.ActiveJobLeadCount)
                .ThenBy(x => x.DisplayName)
                .ToList();

            return Results.Ok(list);
        });
        crm.MapPut("/job-tasks/{id:int}/assignment", async (int id, AssignTask request, TenantCrmDbContext db, PlatformMasterDbContext master, ClaimsPrincipal user) =>
        {
            if (string.IsNullOrWhiteSpace(request.Reason) || request.Reason.Length > 500)
                return Results.BadRequest(new { error = "Enter an assignment reason (up to 500 characters)." });
            if (request.RowVersion is not { Length: > 0 })
                return Results.BadRequest(new { error = "Reload this task before assigning it." });

            string tenantId = user.FindFirst("tenant_id")?.Value
                ?? (await db.DatabaseIdentity.Select(d => d.TenantId).FirstOrDefaultAsync())
                ?? "tenant-a";

            return await master.Database.CreateExecutionStrategy().ExecuteAsync<IResult>(async Task<IResult> () =>
            {
                await using var membershipLock = await master.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
                var member = await master.Memberships.AsNoTracking().SingleOrDefaultAsync(m => m.TenantId == tenantId && m.UserId == request.UserId && m.IsActive);
                var staffProfile = await db.Staff.AsNoTracking().FirstOrDefaultAsync(s => s.UserId == request.UserId);
                bool isActiveDirectory = staffProfile != null && !staffProfile.HasLoginAccount && staffProfile.IsActive && MechanicEligibilityService.IsEligibleWorkshopRole(staffProfile.Role);
                if (!isActiveDirectory && (member == null || !MechanicEligibilityService.IsEligibleWorkshopRole(member.Role)))
                    return Results.Conflict(new { error = "Choose an active eligible workshop staff member in this tenant." });
                if (staffProfile == null)
                    return Results.BadRequest(new { error = "Create the operational staff profile first." });

                var task = await db.JobTasks.FindAsync(id);
                if (task == null) return Results.NotFound();
                var job = await db.JobOrders.AsNoTracking().FirstOrDefaultAsync(j => j.JobOrderId == task.JobOrderId);
                if (job == null) return Results.NotFound();

                int? userBranchId = TenantPermissions.GetUserBranchId(user);
                if (!db.IsLegacyPrototypeTenantA && userBranchId.HasValue && job.BranchId.HasValue && job.BranchId.Value != userBranchId.Value)
                    return Results.Forbid();

                if (job.IsArchived || job.Status is "Completed" or "Released" or "Cancelled")
                    return Results.Conflict(new { error = $"Job Order #{job.JobOrderId} is {job.Status}. Task assignments cannot be modified." });

                if (WorkshopReadinessService.IsJobPendingCancellation(db, job.JobOrderId))
                    return Results.Conflict(new { error = $"Job Order #{job.JobOrderId} has a pending cancellation request." });

                if (task.Status != "Pending")
                    return Results.Conflict(new { error = $"Only Pending tasks can be assigned or reassigned. Task #{task.JobTaskId} is {task.Status}." });

                var eligibility = MechanicEligibilityService.ValidateTaskAssignment(db, job, task, request.UserId);
                if (!eligibility.IsValid)
                    return Results.Conflict(new { error = eligibility.ErrorMessage });

                string assigneeName = !string.IsNullOrWhiteSpace(staffProfile?.DisplayName)
                    ? staffProfile.DisplayName
                    : (!string.IsNullOrWhiteSpace(member?.DisplayName) ? member.DisplayName : request.UserId);

                db.Entry(task).Property(t => t.RowVersion).OriginalValue = request.RowVersion;
                var assignment = await db.TaskAssignments.FindAsync(task.JobTaskId);
                string? previousUserId = assignment?.UserId;
                db.AssignmentHistory.Add(new AssignmentHistory
                {
                    JobTaskId = task.JobTaskId,
                    PreviousUserId = previousUserId,
                    UserId = request.UserId,
                    Actor = db.AuditActor,
                    Reason = request.Reason.Trim(),
                    ChangedAt = DateTime.UtcNow
                });
                if (assignment == null)
                    db.TaskAssignments.Add(new TaskAssignment { JobTaskId = task.JobTaskId, UserId = request.UserId });
                else
                    assignment.UserId = request.UserId;

                db.Entry(task).Property(t => t.Remarks).IsModified = true;
                db.AuditEntries.Add(new AuditEntry
                {
                    OccurredAtUtc = DateTime.UtcNow,
                    Actor = db.AuditActor,
                    EntityType = "JobTask",
                    Action = "AssignTask",
                    Changes = System.Text.Json.JsonSerializer.Serialize(new
                    {
                        task.JobOrderId,
                        task.JobTaskId,
                        PreviousUserId = previousUserId,
                        NewUserId = request.UserId,
                        AssigneeName = assigneeName,
                        Reason = request.Reason.Trim()
                    })
                });

                await db.SaveChangesAsync();
                await membershipLock.CommitAsync();
                var work = await db.TaskWork.AsNoTracking().FirstOrDefaultAsync(w => w.JobTaskId == task.JobTaskId);
                return Results.Ok(new
                {
                    task.JobTaskId,
                    task.JobOrderId,
                    AssignedUserId = request.UserId,
                    AssignedTo = assigneeName,
                    task.Status,
                    task.Remarks,
                    StartedAtUtc = work?.StartedAtUtc,
                    FinishedAtUtc = work?.FinishedAtUtc,
                    task.RowVersion
                });
            });
        });
        crm.MapPut("/job-orders/{id:int}/assignment", async (int id, AssignJob request, TenantCrmDbContext db, PlatformMasterDbContext master, ClaimsPrincipal user) =>
        {
            if (string.IsNullOrWhiteSpace(request.Reason) || request.Reason.Length > 500) return Results.BadRequest(new { error = "Enter an assignment reason (up to 500 characters)." });
            string tenantId = user.FindFirst("tenant_id")?.Value
                ?? (await db.DatabaseIdentity.Select(d => d.TenantId).FirstOrDefaultAsync())
                ?? "tenant-a";

            return await master.Database.CreateExecutionStrategy().ExecuteAsync<IResult>(async Task<IResult> () =>
            {
                await using var membershipLock = await master.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
                var member = await master.Memberships.AsNoTracking().SingleOrDefaultAsync(m => m.TenantId == tenantId && m.UserId == request.UserId && m.IsActive);
                var staffProfile = await db.Staff.AsNoTracking().FirstOrDefaultAsync(s => s.UserId == request.UserId);
                bool isActiveDirectory = staffProfile != null && !staffProfile.HasLoginAccount && staffProfile.IsActive && MechanicEligibilityService.IsEligibleWorkshopRole(staffProfile.Role);
                if (!isActiveDirectory && (member == null || !MechanicEligibilityService.IsEligibleWorkshopRole(member.Role)))
                    return Results.BadRequest(new { error = "Choose an active eligible workshop staff member (Lead Mechanic, Automotive Mechanic, or Detailing Technician)." });
                if (staffProfile == null) return Results.BadRequest(new { error = "Create the staff profile first." });
                var job = await db.JobOrders.FindAsync(id);
                if (job == null) return Results.NotFound();
                int? userBranchId = TenantPermissions.GetUserBranchId(user);
                if (!db.IsLegacyPrototypeTenantA && userBranchId.HasValue && job.BranchId.HasValue && job.BranchId.Value != userBranchId.Value)
                {
                    return Results.Forbid();
                }

                var readiness = WorkshopReadinessService.EvaluateAssignMechanic(db, job, request.UserId);
                if (!readiness.IsPermitted)
                {
                    return Results.Conflict(new { error = readiness.Message, missing = readiness.MissingRequirements });
                }

                if (request.RowVersion is not { Length: > 0 }) return Results.BadRequest(new { error = "Reload this job before assigning it." });

                string mechanicName = !string.IsNullOrWhiteSpace(staffProfile?.DisplayName)
                    ? staffProfile.DisplayName
                    : (!string.IsNullOrWhiteSpace(member?.DisplayName) ? member.DisplayName : request.UserId);
                string? previousMechanicId = job.AssignedMechanicUserId;
                string? previousMechanicName = job.AssignedMechanic;
                bool isReassign = !string.IsNullOrWhiteSpace(previousMechanicId) && previousMechanicId != request.UserId;

                db.Entry(job).Property(j => j.RowVersion).OriginalValue = request.RowVersion;
                job.AssignedMechanicUserId = request.UserId;
                job.AssignedMechanic = mechanicName;

                var tasks = await db.JobTasks.Where(t => t.JobOrderId == id).ToListAsync();
                foreach (var task in tasks)
                {
                    var assignment = await db.TaskAssignments.FindAsync(task.JobTaskId);
                    if (!request.OverwriteSplitAssignments)
                    {
                        if (assignment != null || task.Status != "Pending"
                            || !MechanicEligibilityService.ValidateTaskAssignment(db, job, task, request.UserId).IsValid)
                            continue;
                    }

                    db.AssignmentHistory.Add(new AssignmentHistory { JobTaskId = task.JobTaskId, PreviousUserId = assignment?.UserId,
                        UserId = request.UserId, Actor = db.AuditActor, Reason = request.Reason.Trim(), ChangedAt = DateTime.UtcNow });
                    if (assignment == null) db.TaskAssignments.Add(new TaskAssignment { JobTaskId = task.JobTaskId, UserId = request.UserId });
                    else assignment.UserId = request.UserId;

                    db.Entry(task).Property(t => t.Remarks).IsModified = true;
                }

                db.AuditEntries.Add(new AuditEntry
                {
                    OccurredAtUtc = DateTime.UtcNow,
                    Actor = db.AuditActor,
                    EntityType = "JobOrder",
                    Action = isReassign ? "ReassignMechanic" : "AssignMechanic",
                    Changes = System.Text.Json.JsonSerializer.Serialize(new
                    {
                        job.JobOrderId,
                        PreviousMechanicId = previousMechanicId,
                        PreviousMechanicName = previousMechanicName,
                        NewMechanicId = request.UserId,
                        NewMechanicName = mechanicName,
                        Reason = request.Reason.Trim()
                    })
                });

                await db.SaveChangesAsync();
                await membershipLock.CommitAsync();
                return Results.Ok(new { job.JobOrderId, job.AssignedMechanicUserId, AssignedMechanic = job.AssignedMechanic, job.RowVersion });
            });
        });
        crm.MapPut("/job-orders/{id:int}/task-assignments", async (int id, SplitAssignJob request, TenantCrmDbContext db, PlatformMasterDbContext master, ClaimsPrincipal user) =>
        {
            if (string.IsNullOrWhiteSpace(request.Reason) || request.Reason.Length > 500)
                return Results.BadRequest(new { error = "Enter an assignment reason (up to 500 characters)." });
            if (request.RowVersion is not { Length: > 0 })
                return Results.BadRequest(new { error = "Reload this job before saving team assignments." });
            if (request.Tasks == null || request.Tasks.Count == 0)
                return Results.BadRequest(new { error = "Select at least one task assignment." });

            string tenantId = user.FindFirst("tenant_id")?.Value
                ?? (await db.DatabaseIdentity.Select(d => d.TenantId).FirstOrDefaultAsync())
                ?? "tenant-a";

            return await master.Database.CreateExecutionStrategy().ExecuteAsync<IResult>(async Task<IResult> () =>
            {
                await using var membershipLock = await master.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
                var job = await db.JobOrders.Include(j => j.Tasks).FirstOrDefaultAsync(j => j.JobOrderId == id);
                if (job == null) return Results.NotFound();

                int? userBranchId = TenantPermissions.GetUserBranchId(user);
                if (!db.IsLegacyPrototypeTenantA && userBranchId.HasValue && job.BranchId.HasValue && job.BranchId.Value != userBranchId.Value)
                    return Results.Forbid();

                if (job.IsArchived || job.Status is "Completed" or "Released" or "Cancelled")
                    return Results.Conflict(new { error = $"Job Order #{job.JobOrderId} is {job.Status}. Team assignments cannot be modified." });

                if (WorkshopReadinessService.IsJobPendingCancellation(db, job.JobOrderId))
                    return Results.Conflict(new { error = $"Job Order #{job.JobOrderId} has a pending cancellation request." });

                var activeRoleMap = await master.Memberships.AsNoTracking()
                    .Where(m => m.TenantId == tenantId && m.IsActive)
                    .ToDictionaryAsync(m => m.UserId, m => m.Role);
                foreach (var ds in await db.Staff.AsNoTracking().Where(s => !s.HasLoginAccount && s.IsActive && s.Role != "").ToListAsync())
                {
                    activeRoleMap.TryAdd(ds.UserId, ds.Role);
                }
                var staffLookup = await WorkshopEndpointHelpers.BuildStaffDisplayLookupAsync(db, master, tenantId);

                var jobTasksMap = job.Tasks.ToDictionary(t => t.JobTaskId);
                var assignedSpecialistNames = new List<string>();

                foreach (var item in request.Tasks)
                {
                    if (!jobTasksMap.TryGetValue(item.JobTaskId, out var task))
                        return Results.BadRequest(new { error = $"Task #{item.JobTaskId} does not belong to Job Order #{id}." });
                    if (task.Status is "Done" or "Completed" or "Cancelled" or "Withdrawn")
                        continue;

                    if (!activeRoleMap.TryGetValue(item.UserId, out var memberRole) || !MechanicEligibilityService.IsEligibleWorkshopRole(memberRole))
                        return Results.Conflict(new { error = "Every task must be assigned to an active eligible workshop staff member." });

                    var check = MechanicEligibilityService.ValidateTaskAssignment(db, job, task, item.UserId);
                    if (!check.IsValid)
                        return Results.Conflict(new { error = check.ErrorMessage });

                    var existingAssign = await db.TaskAssignments.FindAsync(task.JobTaskId);
                    if (existingAssign?.UserId != item.UserId)
                    {
                        db.AssignmentHistory.Add(new AssignmentHistory
                        {
                            JobTaskId = task.JobTaskId,
                            PreviousUserId = existingAssign?.UserId,
                            UserId = item.UserId,
                            Actor = db.AuditActor,
                            Reason = request.Reason.Trim(),
                            ChangedAt = DateTime.UtcNow
                        });
                        if (existingAssign == null)
                            db.TaskAssignments.Add(new TaskAssignment { JobTaskId = task.JobTaskId, UserId = item.UserId });
                        else
                            existingAssign.UserId = item.UserId;
                    }

                    if (staffLookup.TryGetValue(item.UserId, out var specName) && !assignedSpecialistNames.Contains(specName))
                        assignedSpecialistNames.Add(specName);
                }

                string? leadUserId = !string.IsNullOrWhiteSpace(request.JobLeadUserId)
                    ? request.JobLeadUserId
                    : job.AssignedMechanicUserId;

                var jobCat = MechanicEligibilityService.DetermineJobCategory(job, job.Tasks);
                if (jobCat == WorkshopJobCategory.Mixed)
                {
                    if (string.IsNullOrWhiteSpace(leadUserId) || !activeRoleMap.TryGetValue(leadUserId, out var leadRole)
                        || MechanicEligibilityService.NormalizeRole(leadRole) != WorkshopRoleType.LeadMechanic)
                    {
                        return Results.Conflict(new { error = "Mixed Mechanical & Detailing jobs require an active Lead Mechanic selected as Job Lead." });
                    }
                }
                else if (string.IsNullOrWhiteSpace(leadUserId))
                {
                    leadUserId = request.Tasks.FirstOrDefault()?.UserId;
                }

                if (!string.IsNullOrWhiteSpace(leadUserId))
                {
                    string leadDisplay = staffLookup.TryGetValue(leadUserId, out var ld) ? ld : leadUserId;
                    job.AssignedMechanicUserId = leadUserId;
                    job.AssignedMechanic = assignedSpecialistNames.Count > 1
                        ? $"{leadDisplay} (Lead) • {string.Join(", ", assignedSpecialistNames.Where(n => n != leadDisplay))}"
                        : leadDisplay;
                }

                db.Entry(job).Property(j => j.RowVersion).OriginalValue = request.RowVersion;
                db.AuditEntries.Add(new AuditEntry
                {
                    OccurredAtUtc = DateTime.UtcNow,
                    Actor = db.AuditActor,
                    EntityType = "JobOrder",
                    Action = "SplitAssignTeam",
                    Changes = System.Text.Json.JsonSerializer.Serialize(new
                    {
                        job.JobOrderId,
                        JobLeadUserId = job.AssignedMechanicUserId,
                        TeamSummary = job.AssignedMechanic,
                        Tasks = request.Tasks,
                        Reason = request.Reason.Trim()
                    })
                });

                await db.SaveChangesAsync();
                await membershipLock.CommitAsync();
                return Results.Ok(new { job.JobOrderId, job.AssignedMechanicUserId, AssignedMechanic = job.AssignedMechanic, job.RowVersion });
            });
        });
        crm.MapGet("/service-plans", () => Results.Ok(JobServices.ServicePlans));
        crm.MapGet("/audit", async (TenantCrmDbContext db) => Results.Ok(await db.AuditEntries.AsNoTracking().OrderByDescending(a => a.AuditEntryId).Take(500).ToListAsync()));
        crm.MapGet("/services", async (TenantCrmDbContext db) => Results.Ok(await db.Services.AsNoTracking().OrderBy(s => s.Name).ToListAsync()));
        crm.MapPost("/services", async (ServiceWrite request, TenantCrmDbContext db) =>
        {
            if (!ValidService(request)) return Results.BadRequest(new { error = "Enter a service name and a nonnegative price with at most two decimal places." });
            var service = new ServiceOffering { Name = request.Name.Trim(), Price = request.Price, IsActive = request.IsActive };
            db.Services.Add(service); await db.SaveChangesAsync(); return Results.Ok(service);
        });
        crm.MapPut("/services/{id:int}", async (int id, ServiceWrite request, TenantCrmDbContext db) =>
        {
            if (!ValidService(request) || request.RowVersion is not { Length: > 0 }) return Results.BadRequest(new { error = "Check the service name, price and record version." });
            var service = await db.Services.FindAsync(id);
            if (service == null) return Results.NotFound();
            db.Entry(service).Property(s => s.RowVersion).OriginalValue = request.RowVersion;
            service.Name = request.Name.Trim(); service.Price = request.Price; service.IsActive = request.IsActive;
            await db.SaveChangesAsync(); return Results.Ok(service);
        });
    }
    private static bool ValidService(ServiceWrite r) => !string.IsNullOrWhiteSpace(r.Name) && r.Name.Trim().Length <= 150 && r.Price >= 0 && decimal.Round(r.Price, 2) == r.Price;
}
