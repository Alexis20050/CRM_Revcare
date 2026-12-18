using System.Security.Claims;
using crm.domain.entities;
using CRM.infrastructure.data;
using CRM.infrastructure.services;
using Microsoft.EntityFrameworkCore;
namespace CRM.api;

public static class WorkshopEndpoints
{
    public static void MapWorkshopEndpoints(this WebApplication app)
    {
        var crm = app.MapGroup("/crm").RequireAuthorization("TenantOperations");
        crm.MapGet("/job-orders", async (TenantCrmDbContext db, ClaimsPrincipal user) =>
        {
            int? userBranchId = TenantPermissions.GetUserBranchId(user);
            var query = db.JobOrders.AsNoTracking();
            if (!db.IsLegacyPrototypeTenantA && userBranchId.HasValue)
            {
                query = query.Where(j => j.BranchId == userBranchId.Value);
            }
            return Results.Ok(await query.OrderByDescending(j => j.JobOrderId).ToListAsync());
        });
        crm.MapGet("/job-orders/{id:int}", async (int id, TenantCrmDbContext db, ClaimsPrincipal user) =>
        {
            var job = await db.JobOrders.AsNoTracking()
                .Include(j => j.Payments)
                .Include(j => j.Tasks)
                .SingleOrDefaultAsync(j => j.JobOrderId == id);
            if (job == null) return Results.NotFound();
            int? userBranchId = TenantPermissions.GetUserBranchId(user);
            if (!db.IsLegacyPrototypeTenantA && userBranchId.HasValue && job.BranchId.HasValue && job.BranchId.Value != userBranchId.Value)
            {
                return Results.NotFound();
            }
            string startedAtDisplay = job.StartedAt.Year < 1900 ? "Not started" : job.StartedAt.ToString("yyyy-MM-dd HH:mm");
            return Results.Ok(new
            {
                job.JobOrderId,
                job.CustomerId,
                job.BranchId,
                job.VehicleId,
                job.VehicleDetails,
                job.VehicleDisplay,
                job.EstimateNumber,
                job.EstimateId,
                job.TotalEstimatedCost,
                job.Status,
                job.AssignedMechanicUserId,
                job.AssignedMechanic,
                job.AssignedMechanicDisplay,
                job.InquiryNotes,
                job.StartedAt,
                startedAtDisplay,
                job.CompletedAt,
                job.CreatedAt,
                job.TotalPaid,
                job.OutstandingBalance,
                job.IsArchived,
                job.RowVersion,
                Payments = job.Payments,
                Tasks = job.Tasks
            });
        });
        crm.MapGet("/job-orders/{id:int}/readiness", async (int id, TenantCrmDbContext db, ClaimsPrincipal user) =>
        {
            var job = await db.JobOrders.AsNoTracking().SingleOrDefaultAsync(j => j.JobOrderId == id);
            if (job == null) return Results.NotFound();
            int? userBranchId = TenantPermissions.GetUserBranchId(user);
            if (!db.IsLegacyPrototypeTenantA && userBranchId.HasValue && job.BranchId.HasValue && job.BranchId.Value != userBranchId.Value)
            {
                return Results.NotFound();
            }
            if (TenantPermissions.Technician(user))
            {
                string uid = user.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
                var dirIdsSameRole = await WorkshopEndpointHelpers.GetSharedDirectoryIdsForCallerAsync(db, user);

                bool assigned = string.Equals(job.AssignedMechanicUserId, uid, StringComparison.OrdinalIgnoreCase)
                    || (!string.IsNullOrWhiteSpace(job.AssignedMechanicUserId) && dirIdsSameRole.Contains(job.AssignedMechanicUserId))
                    || await db.TaskAssignments.AsNoTracking().AnyAsync(ta =>
                        (ta.UserId == uid || dirIdsSameRole.Contains(ta.UserId))
                        && db.JobTasks.Any(t => t.JobTaskId == ta.JobTaskId && t.JobOrderId == id));
                if (!assigned) return Results.Forbid();
            }
            var startWorkResult = WorkshopReadinessService.EvaluateStartWork(db, job, requireTermsAcceptance: true);
            ReadinessResult r = job.Status switch
            {
                "In Queue" => startWorkResult,
                "In Progress" => WorkshopReadinessService.EvaluateCompleteJob(db, job),
                "Completed" => WorkshopReadinessService.EvaluateReleaseVehicle(db, job),
                _ => ReadinessResult.Denied($"Stage '{job.Status}' cannot advance further.")
            };
            bool canSeeFinancials = TenantPermissions.Has(user, "Jobs.Manage") || TenantPermissions.Has(user, "Payments.Read");
            decimal? estCost = canSeeFinancials ? job.TotalEstimatedCost : null;
            decimal reqDep = canSeeFinancials ? decimal.Round((job.TotalEstimatedCost ?? 0m) * 0.5m, 2, MidpointRounding.AwayFromZero) : 0m;
            decimal paid = canSeeFinancials ? await db.Payments.AsNoTracking().Where(p => p.JobOrderId == id && !p.IsVoided).SumAsync(p => (decimal?)p.AmountPaid) ?? 0m : 0m;
            string settlement = !canSeeFinancials ? "Restricted" : (paid >= (job.TotalEstimatedCost ?? 0m) && (job.TotalEstimatedCost ?? 0m) > 0 ? "Paid in Full" : paid >= reqDep && reqDep > 0 ? "Deposit Paid" : "Unpaid");
            return Results.Ok(new
            {
                canAdvanceStage = r.IsPermitted,
                message = r.Message,
                missingRequirements = r.MissingRequirements,
                totalEstimatedCost = estCost,
                requiredDeposit = reqDep,
                settlementStatus = settlement,
                startWorkReadiness = new
                {
                    isPermitted = startWorkResult.IsPermitted,
                    message = startWorkResult.Message,
                    missingRequirements = startWorkResult.MissingRequirements
                }
            });
        });
        crm.MapGet("/job-orders/{id:int}/details", async (int id, TenantCrmDbContext db, PlatformMasterDbContext master, ClaimsPrincipal user) =>
        {
            if (TenantPermissions.Technician(user)) return Results.Forbid();
            var job = await db.JobOrders.AsNoTracking()
                .Include(j => j.Payments)
                .Include(j => j.Tasks)
                .SingleOrDefaultAsync(j => j.JobOrderId == id);
            if (job == null) return Results.NotFound();
            int? userBranchId = TenantPermissions.GetUserBranchId(user);
            if (!db.IsLegacyPrototypeTenantA && userBranchId.HasValue && job.BranchId.HasValue && job.BranchId.Value != userBranchId.Value)
            {
                return Results.NotFound();
            }

            bool canSeeFinancials = TenantPermissions.Has(user, "Jobs.Manage") || TenantPermissions.Has(user, "Payments.Read");
            bool canSeeAudit = TenantPermissions.Has(user, "Audit.Read");
            var customer = job.CustomerId.HasValue ? await db.Customers.AsNoTracking().FirstOrDefaultAsync(c => c.CustomerId == job.CustomerId.Value) : null;
            var vehicle = job.VehicleId.HasValue ? await db.Vehicles.AsNoTracking().FirstOrDefaultAsync(v => v.VehicleId == job.VehicleId.Value) : null;
            var branch = job.BranchId.HasValue ? await db.Branches.AsNoTracking().FirstOrDefaultAsync(b => b.BranchId == job.BranchId.Value) : null;
            var activeTerms = await EstimateEndpoints.GetActiveTermsAsync(db);
            var acceptances = WorkshopReadinessService.GetTermsAcceptancesForJob(db, id);
            var (termsAccepted, _) = WorkshopReadinessService.GetTermsAcceptanceInfo(db, job);

            var startWork = WorkshopReadinessService.EvaluateStartWork(db, job, requireTermsAcceptance: true);
            ReadinessResult nextReadiness = job.Status switch
            {
                "In Queue" => startWork,
                "In Progress" => WorkshopReadinessService.EvaluateCompleteJob(db, job),
                "Completed" => WorkshopReadinessService.EvaluateReleaseVehicle(db, job),
                _ => ReadinessResult.Denied($"Stage '{job.Status}' cannot advance further.")
            };
            string? nextStage = job.Status switch
            {
                "In Queue" => "In Progress",
                "In Progress" => "Completed",
                "Completed" => "Released",
                _ => null
            };

            var settlement = WorkshopReadinessService.EvaluateFinancialSettlement(db, job);
            var cancellations = await db.JobCancellationRequests.AsNoTracking()
                .Where(c => c.JobOrderId == id)
                .OrderByDescending(c => c.RequestId)
                .ToListAsync();
            var refunds = await db.Refunds.AsNoTracking()
                .Where(r => r.JobOrderId == id)
                .OrderByDescending(r => r.RefundId)
                .ToListAsync();
            var insuranceClaims = canSeeFinancials
                ? await InsuranceEndpoints.GetEnrichedClaimsAsync(db, user, jobOrderId: id)
                : [];

            string tenantId = user.FindFirst("tenant_id")?.Value
                ?? (await db.DatabaseIdentity.AsNoTracking().Select(d => d.TenantId).FirstOrDefaultAsync())
                ?? "tenant-a";
            var staffLookup = await WorkshopEndpointHelpers.BuildStaffDisplayLookupAsync(db, master, tenantId);
            var mech = WorkshopEndpointHelpers.ResolveMechanicDisplay(job.AssignedMechanicUserId, job.AssignedMechanic, staffLookup);
            var taskIds = job.Tasks.Select(t => t.JobTaskId).ToList();
            var taskAssignments = await db.TaskAssignments.AsNoTracking()
                .Where(ta => taskIds.Contains(ta.JobTaskId))
                .ToDictionaryAsync(ta => ta.JobTaskId, ta => ta.UserId);
            var taskWorkMap = await db.TaskWork.AsNoTracking()
                .Where(tw => taskIds.Contains(tw.JobTaskId))
                .ToDictionaryAsync(tw => tw.JobTaskId);
            bool hasPendingCancellation = WorkshopReadinessService.IsJobPendingCancellation(db, id);
            bool hasTimestampAnomaly =
                (job.Status == "In Queue" && job.StartedAt != default) ||
                (job.Status == "In Progress" && job.StartedAt == default);

            string jobRef = RecordReference.JobOrder(job.JobOrderId);
            var history = canSeeAudit
                ? await db.AuditEntries.AsNoTracking()
                    .Where(a => a.EntityType == "JobOrder" && (a.Changes.Contains(jobRef) || a.Changes.Contains($"\"jobOrderId\":{id}")))
                    .OrderByDescending(a => a.OccurredAtUtc)
                    .Take(50)
                    .Select(a => new
                    {
                        occurredAtUtc = a.OccurredAtUtc,
                        eventType = a.Action,
                        actor = a.Actor,
                        details = a.Changes
                    })
                    .ToListAsync()
                : [];

            return Results.Ok(new
            {
                overview = new
                {
                    job.JobOrderId,
                    job.BranchId,
                    jobReference = jobRef,
                    job.Status,
                    job.IsArchived,
                    customerName = customer?.FullName ?? "Walk-in / Unlinked",
                    customerReference = job.CustomerId.HasValue ? RecordReference.Customer(job.CustomerId.Value) : "Unlinked",
                    customerContact = canSeeFinancials ? (customer?.ContactNumber ?? "Not recorded") : "Restricted",
                    vehicleDisplay = job.VehicleDisplay,
                    plateNumber = vehicle?.PlateNumber ?? "",
                    branchName = branch?.BranchName ?? "Main Branch",
                    job.EstimateNumber,
                    estimateReference = job.EstimateNumber,
                    job.InquiryNotes,
                    assignedMechanic = mech.DisplayName,
                    job.AssignedMechanicUserId,
                    hasRoleLabelMechanicName = mech.IsRoleLabel,
                    isMechanicUnresolved = mech.IsUnresolved,
                    job.CreatedAt,
                    job.StartedAt,
                    job.CompletedAt,
                    cancelledAtUtc = job.CancelledAtUtc,
                    cancelledBy = job.CancelledBy,
                    cancellationReason = job.CancellationReason,
                    job.RowVersion
                },
                readiness = new
                {
                    nextWorkflowStage = nextStage,
                    canAdvanceStage = nextReadiness.IsPermitted,
                    nextStageReadiness = new
                    {
                        isPermitted = nextReadiness.IsPermitted,
                        message = nextReadiness.Message,
                        satisfiedRequirements = nextReadiness.SatisfiedRequirements,
                        missingRequirements = nextReadiness.MissingRequirements
                    },
                    startWorkReadiness = new
                    {
                        isPermitted = startWork.IsPermitted,
                        message = startWork.Message,
                        missingRequirements = startWork.MissingRequirements
                    },
                    hasTimestampAnomaly,
                    timestampAnomalyMessage = hasTimestampAnomaly ? "Workshop start timestamp does not match the current stage." : null,
                    hasPendingCancellation
                },
                taskProgress = WorkshopReadinessService.CalculateTaskProgress(job.Tasks),
                tasks = job.Tasks.OrderBy(t => t.JobTaskId).Select(t =>
                {
                    string? effectiveUid = taskAssignments.TryGetValue(t.JobTaskId, out var taUid) ? taUid : job.AssignedMechanicUserId;
                    var taskMech = WorkshopEndpointHelpers.ResolveMechanicDisplay(effectiveUid, job.AssignedMechanic, staffLookup);
                    taskWorkMap.TryGetValue(t.JobTaskId, out var tw);
                    string taskCategory = MechanicEligibilityService.ResolveTaskCategory(t) == WorkshopJobCategory.Detailing ? "Detailing" : "Mechanical";
                    return new
                    {
                        t.JobTaskId,
                        taskReference = $"TSK-{t.JobTaskId:D5}",
                        t.ServiceId,
                        serviceName = t.ServiceNameSnapshot ?? t.ServiceId,
                        category = taskCategory,
                        assignedMechanic = taskMech.DisplayName,
                        assignedUserId = effectiveUid,
                        t.Status,
                        startedAtUtc = tw?.StartedAtUtc,
                        finishedAtUtc = tw?.FinishedAtUtc,
                        t.Remarks,
                        agreedPrice = canSeeFinancials ? t.AgreedPrice : (decimal?)null
                    };
                }),
                financials = canSeeFinancials ? new
                {
                    totalEstimatedCost = job.TotalEstimatedCost,
                    promoDiscount = !db.IsLegacyPrototypeTenantA
                        ? (await db.PromotionRedemptions.AsNoTracking()
                            .Where(r => r.JobOrderId == job.JobOrderId)
                            .SumAsync(r => (decimal?)r.DiscountAmount) ?? 0m)
                        : 0m,
                    grossPaid = settlement.TotalPaid,
                    totalRefunded = settlement.TotalRefunded,
                    netPaid = settlement.NetPaid,
                    collectibleBalance = settlement.CollectibleBalance,
                    billingStatusDisplay = settlement.SettlementStatus,
                    hasDepositDeficiency = settlement.HasDepositDeficiency,
                    unknownPurposePaymentCount = settlement.UnknownPurposePaymentCount,
                    payments = job.Payments.OrderByDescending(p => p.PaymentId).Select(p => new
                    {
                        p.PaymentId,
                        p.ReceiptReference,
                        p.CreatedAt,
                        p.PaymentType,
                        p.PaymentMethod,
                        p.AmountPaid,
                        p.IsVoided,
                        p.VoidReason
                    }),
                    cancellations = cancellations.Select(c => new
                    {
                        c.RequestId,
                        requestReference = $"CAN-{c.RequestId:D5}",
                        c.RequestedAtUtc,
                        c.ProposedRefund,
                        c.ApprovedRefund,
                        c.Status,
                        c.RequestedBy,
                        c.ReviewedBy,
                        c.ReasonCategory,
                        c.ReasonExplanation
                    }),
                    refunds = refunds.Select(r => new
                    {
                        r.RefundId,
                        refundReference = $"RFND-{r.RefundId:D5}",
                        refundedAtUtc = r.RefundDateUtc,
                        r.Amount,
                        r.RefundMethod,
                        r.AuthorizedBy,
                        r.Reason
                    }),
                    insuranceClaims
                } : null,
                termsPolicy = new
                {
                    accepted = termsAccepted,
                    activeVersion = activeTerms.Version,
                    title = activeTerms.Title,
                    summary = string.Join(Environment.NewLine, activeTerms.Terms),
                    acceptances = acceptances.Select(a => new
                    {
                        termsVersion = a.Version,
                        a.AcceptedAtUtc,
                        a.AcceptanceMethod,
                        recordedBy = a.Actor,
                        a.Notes
                    })
                },
                history
            });
        });
        crm.MapPost("/job-orders", async (JobOrderWrite request, TenantCrmDbContext db, ClaimsPrincipal user) =>
        {
            int? userBranchId = TenantPermissions.GetUserBranchId(user);
            var customer = await db.Customers.AsNoTracking().FirstOrDefaultAsync(c => c.CustomerId == request.CustomerId && c.IsActive);
            if (customer == null) return Results.BadRequest(new { error = "CustomerId does not reference an active customer." });

            string vehicleDetails = request.VehicleDetails?.Trim() ?? "";
            if (request.VehicleId.HasValue)
            {
                var vehicle = await db.Vehicles.AsNoTracking().FirstOrDefaultAsync(v => v.VehicleId == request.VehicleId.Value);
                if (vehicle == null || vehicle.CustomerId != request.CustomerId)
                    return Results.BadRequest(new { error = "VehicleId does not belong to the selected customer." });
                if (string.IsNullOrWhiteSpace(vehicleDetails))
                    vehicleDetails = vehicle.DisplayName;
            }

            var job = new JobOrder { CustomerId = request.CustomerId, VehicleId = request.VehicleId, VehicleDetails = vehicleDetails,
                InquiryNotes = request.InquiryNotes, TotalEstimatedCost = request.TotalEstimatedCost,
                StartedAt = default, Status = "In Queue",
                BranchId = userBranchId ?? request.BranchId ?? 1 };
            if (string.IsNullOrWhiteSpace(job.VehicleDetails)) return Results.BadRequest(new { error = "Vehicle details are required." });
            JobServices.Assign(db, job, request.Services ?? []);
            db.Add(job);
            await db.SaveChangesAsync();
            return Results.Created($"/crm/job-orders/{job.JobOrderId}", job);
        });
        crm.MapPut("/job-orders/{id:int}", async (int id, JobOrderWrite request, TenantCrmDbContext db, ClaimsPrincipal user) =>
        {
            var job = await db.JobOrders.FindAsync(id);
            if (job == null) return Results.NotFound();
            int? userBranchId = TenantPermissions.GetUserBranchId(user);
            if (!db.IsLegacyPrototypeTenantA && userBranchId.HasValue && job.BranchId.HasValue && job.BranchId.Value != userBranchId.Value)
            {
                return Results.Forbid();
            }
            if (job.Status is "Released" or "Cancelled")
                return Results.Conflict(new { error = $"Closed or cancelled Job Order ({job.Status}) cannot be edited." });
            if (request.RowVersion is not { Length: > 0 }) return Results.BadRequest(new { error = "RowVersion is required. Reload this job." });
            if (string.IsNullOrWhiteSpace(request.VehicleDetails)) return Results.BadRequest(new { error = "Vehicle details are required." });
            db.Entry(job).Property(j => j.RowVersion).OriginalValue = request.RowVersion;
            job.CustomerId = request.CustomerId;
            job.VehicleDetails = request.VehicleDetails?.Trim() ?? "";
            job.TotalEstimatedCost = request.TotalEstimatedCost;
            job.InquiryNotes = request.InquiryNotes;
            job.StartedAt = request.StartedAt;
            if (job.Status != request.Status && !WorkforceEndpoints.CanTransition(user, request.Status)) return Results.Forbid();
            if (job.Status != request.Status && request.Status == "In Progress")
            {
                var readiness = WorkshopReadinessService.EvaluateStartWork(db, job, requireTermsAcceptance: true);
                if (!readiness.IsPermitted)
                    return Results.Conflict(new { error = readiness.Message, missing = readiness.MissingRequirements });
            }
            job.Status = request.Status;
            JobServices.Assign(db, job, request.Services ?? []);
            await db.SaveChangesAsync();
            return Results.Ok(job);
        });
        crm.MapDelete("/job-orders/{id:int}", async (int id, TenantCrmDbContext db, ClaimsPrincipal user) =>
        {
            var job = await db.JobOrders.FindAsync(id);
            if (job == null) return Results.NotFound();
            int? userBranchId = TenantPermissions.GetUserBranchId(user);
            if (!db.IsLegacyPrototypeTenantA && userBranchId.HasValue && job.BranchId.HasValue && job.BranchId.Value != userBranchId.Value)
            {
                return Results.Forbid();
            }
            return Results.Conflict(new { message = "Job Orders cannot be permanently deleted. Use the approved archive workflow." });
        });
        crm.MapGet("/job-tasks", async (int? jobOrderId, TenantCrmDbContext db) =>
            Results.Ok(await db.JobTasks.AsNoTracking().Where(t => jobOrderId == null || t.JobOrderId == jobOrderId)
                .OrderByDescending(t => t.JobTaskId).ToListAsync()));
        crm.MapPut("/job-tasks/{id:int}", async (int id, TaskWrite request, TenantCrmDbContext db, ClaimsPrincipal user) =>
        {
            var task = await db.JobTasks.FindAsync(id);
            if (task == null) return Results.NotFound();
            var job = await db.JobOrders.AsNoTracking().FirstOrDefaultAsync(j => j.JobOrderId == task.JobOrderId);
            if (job == null) return Results.NotFound();
            int? userBranchId = TenantPermissions.GetUserBranchId(user);
            if (!db.IsLegacyPrototypeTenantA && userBranchId.HasValue && job.BranchId.HasValue && job.BranchId.Value != userBranchId.Value)
            {
                return Results.Forbid();
            }
            string? attributedTech = null;
            if (TenantPermissions.Technician(user))
            {
                string userId = user.FindFirstValue(ClaimTypes.NameIdentifier)!;
                string callerRole = TenantPermissions.ExtractBaseRole(user.FindFirstValue("tenant_role"));
                string? taskAssigneeId = await db.TaskAssignments.AsNoTracking()
                    .Where(ta => ta.JobTaskId == task.JobTaskId)
                    .Select(ta => ta.UserId)
                    .FirstOrDefaultAsync();
                string? effectiveAssigneeId = !string.IsNullOrWhiteSpace(taskAssigneeId) ? taskAssigneeId : job.AssignedMechanicUserId;

                var assignedStaff = string.IsNullOrWhiteSpace(effectiveAssigneeId)
                    ? null
                    : await db.Staff.AsNoTracking().FirstOrDefaultAsync(s => s.UserId == effectiveAssigneeId);

                string? callerBranch = TenantPermissions.ExtractBranchCode(user.FindFirstValue("tenant_role"));
                if (effectiveAssigneeId != userId)
                {
                    bool allowedSharedBay = assignedStaff != null && !assignedStaff.HasLoginAccount && assignedStaff.IsActive
                        && WorkshopEndpointHelpers.IsMatchingSharedDirectoryRole(assignedStaff.Role, callerRole, callerBranch);
                    if (!allowedSharedBay)
                    {
                        return Results.NotFound(new { error = "You are not authorized to update this task. It belongs to another mechanic or the job was reassigned.", code = "STALE_ASSIGNMENT" });
                    }
                }

                if (assignedStaff != null && !string.IsNullOrWhiteSpace(assignedStaff.PinHash))
                {
                    if (!BayPinHelper.VerifyPin(assignedStaff.UserId, request.Pin, assignedStaff.PinHash))
                    {
                        return Results.Json(new
                        {
                            error = $"Enter the valid 4-6 digit bay PIN for {assignedStaff.DisplayName}.",
                            code = "PIN_REQUIRED",
                            technicianName = assignedStaff.DisplayName
                        }, statusCode: StatusCodes.Status403Forbidden);
                    }
                    string loginName = user.FindFirstValue(ClaimTypes.Name) ?? userId;
                    attributedTech = $"{assignedStaff.DisplayName} (via {loginName})";
                }
                else if (effectiveAssigneeId != userId && assignedStaff != null)
                {
                    string loginName = user.FindFirstValue(ClaimTypes.Name) ?? userId;
                    attributedTech = $"{assignedStaff.DisplayName} (via {loginName})";
                }
            }
            if (request.RowVersion is not { Length: > 0 }) return Results.BadRequest(new { error = "RowVersion is required. Reload this task." });
            db.Entry(task).Property(t => t.RowVersion).OriginalValue = request.RowVersion;
            task.Status = request.Status; task.Remarks = request.Remarks;
            if (!string.IsNullOrWhiteSpace(attributedTech))
            {
                var taskWork = await db.TaskWork.FirstOrDefaultAsync(w => w.JobTaskId == task.JobTaskId);
                if (taskWork != null)
                {
                    taskWork.SubmittedBy = attributedTech;
                }
                db.AuditEntries.Add(new AuditEntry
                {
                    OccurredAtUtc = DateTime.UtcNow,
                    Actor = attributedTech,
                    EntityType = "JobTask",
                    Action = "BayTaskUpdate",
                    Changes = System.Text.Json.JsonSerializer.Serialize(new { task.JobOrderId, task.JobTaskId, Status = request.Status, AttributedTo = attributedTech })
                });
            }
            await db.SaveChangesAsync();
            return Results.Ok(task);
        });
        crm.MapGet("/payments", async (int? jobOrderId, TenantCrmDbContext db, ClaimsPrincipal user) =>
        {
            int? userBranchId = TenantPermissions.GetUserBranchId(user);
            var query = db.Payments.AsNoTracking();
            if (jobOrderId != null) query = query.Where(p => p.JobOrderId == jobOrderId);
            if (!db.IsLegacyPrototypeTenantA && userBranchId.HasValue)
            {
                query = query.Where(p => p.BranchId == userBranchId.Value);
            }
            return Results.Ok(await query.OrderByDescending(p => p.PaymentId).ToListAsync());
        });
        crm.MapPost("/payments", async (PaymentWrite request, TenantCrmDbContext db, ClaimsPrincipal user) =>
        {
            if (request.SubmissionId == Guid.Empty) return Results.BadRequest(new { error = "A unique SubmissionId is required." });
            var existing = await db.Payments.AsNoTracking().SingleOrDefaultAsync(p => p.SubmissionId == request.SubmissionId);
            if (existing != null)
                return existing.JobOrderId == request.JobOrderId && existing.AmountPaid == request.AmountPaid
                    && existing.PaymentMethod == request.PaymentMethod && existing.PaymentType == request.PaymentType
                    && existing.AllowCustomerCredit == request.AllowCustomerCredit
                    ? Results.Ok(existing) : Results.Conflict(new { error = "SubmissionId was already used for a different payment." });
            var parentJob = await db.JobOrders.AsNoTracking().FirstOrDefaultAsync(j => j.JobOrderId == request.JobOrderId);
            if (parentJob == null) return Results.BadRequest(new { error = "Select an existing job order." });
            int? userBranchId = TenantPermissions.GetUserBranchId(user);
            if (!db.IsLegacyPrototypeTenantA && userBranchId.HasValue && parentJob.BranchId.HasValue && parentJob.BranchId.Value != userBranchId.Value)
            {
                return Results.Forbid();
            }
            var payment = new Payment { JobOrderId = request.JobOrderId, AmountPaid = request.AmountPaid,
                PaymentMethod = request.PaymentMethod, PaymentType = request.PaymentType,
                AllowCustomerCredit = request.AllowCustomerCredit, SubmissionId = request.SubmissionId,
                BranchId = userBranchId ?? parentJob.BranchId ?? 1 };
            db.Add(payment); await db.SaveChangesAsync();
            if (!db.IsLegacyPrototypeTenantA && parentJob.CustomerId.HasValue && request.AmountPaid >= 100m)
            {
                int earned = (int)(request.AmountPaid / 100m);
                var acct = await db.LoyaltyAccounts.FirstOrDefaultAsync(l => l.CustomerId == parentJob.CustomerId.Value);
                if (acct == null)
                {
                    acct = new LoyaltyAccount { CustomerId = parentJob.CustomerId.Value, PointsBalance = 0, LifetimePoints = 0, Tier = "Bronze", UpdatedAtUtc = DateTime.UtcNow };
                    db.LoyaltyAccounts.Add(acct);
                    await db.SaveChangesAsync();
                }
                acct.PointsBalance += earned;
                acct.LifetimePoints += earned;
                acct.Tier = LoyaltyAccount.ComputeTier(acct.LifetimePoints);
                acct.UpdatedAtUtc = DateTime.UtcNow;
                db.LoyaltyTransactions.Add(new LoyaltyTransaction
                {
                    LoyaltyAccountId = acct.LoyaltyAccountId,
                    JobOrderId = parentJob.JobOrderId,
                    TransactionType = "Earn",
                    PointsDelta = earned,
                    Reason = $"Earned {earned} pts from payment ₱{request.AmountPaid:N2}",
                    BranchId = payment.BranchId ?? parentJob.BranchId ?? 1,
                    CreatedBy = db.AuditActor,
                    CreatedAtUtc = DateTime.UtcNow
                });
                await db.SaveChangesAsync();
            }
            return Results.Created($"/crm/payments/{payment.PaymentId}", payment);
        });
        crm.MapPut("/payments/{id:int}", async (int id, PaymentCorrection request, TenantCrmDbContext db) =>
        {
            var payment = await db.Payments.FindAsync(id);
            if (payment == null) return Results.NotFound();
            return Results.Conflict(new { error = "Saved receipts are read-only. Void the incorrect receipt with a reason, then record a replacement payment." });
        });
        crm.MapPost("/payments/{id:int}/void", async (int id, VoidPayment request, TenantCrmDbContext db, ClaimsPrincipal user) =>
        {
            var payment = await db.Payments.FindAsync(id);
            if (payment == null) return Results.NotFound();
            if (request.RowVersion is not { Length: > 0 }) return Results.BadRequest(new { error = "RowVersion is required. Reload this payment." });
            db.Entry(payment).Property(p => p.RowVersion).OriginalValue = request.RowVersion;

            string cat = request.IncidentCategory?.Trim() ?? "";
            string paidBy = request.PaidByName?.Trim() ?? "";
            string evRef = request.EvidenceReference?.Trim() ?? "";
            string baseReason = request.Reason?.Trim() ?? "";
            var parts = new List<string>();
            if (!string.IsNullOrEmpty(cat)) parts.Add($"[{cat}]");
            if (!string.IsNullOrEmpty(paidBy)) parts.Add($"Paid by: {paidBy}");
            if (!string.IsNullOrEmpty(evRef)) parts.Add($"Ref: {evRef}");
            string prefix = string.Join(" ", parts);
            payment.VoidReason = string.IsNullOrEmpty(prefix) ? baseReason : $"{prefix} — {baseReason}";
            payment.IsVoided = true;
            payment.VoidedAtUtc = DateTime.UtcNow;

            string actor = user.FindFirstValue(ClaimTypes.Name) ?? user.FindFirstValue(ClaimTypes.NameIdentifier) ?? db.AuditActor;
            db.AuditEntries.Add(new AuditEntry
            {
                Actor = actor,
                EntityType = "Payment",
                Action = "Voided",
                Changes = System.Text.Json.JsonSerializer.Serialize(new
                {
                    payment.PaymentId,
                    payment.ReceiptReference,
                    payment.JobOrderId,
                    payment.AmountPaid,
                    incidentCategory = cat,
                    paidByName = paidBy,
                    evidenceReference = evRef,
                    reason = baseReason
                }),
                OccurredAtUtc = DateTime.UtcNow
            });

            await db.SaveChangesAsync(); return Results.Ok(payment);
        });
        crm.MapGet("/payments/{id:int}/receipt", async (int id, TenantCrmDbContext db, PlatformMasterDbContext master, ClaimsPrincipal user, IConfiguration config) =>
        {
            var payment = await db.Payments.AsNoTracking().FirstOrDefaultAsync(p => p.PaymentId == id);
            if (payment == null) return Results.NotFound();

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

            var job = await db.JobOrders.AsNoTracking().Include(j => j.Payments).FirstOrDefaultAsync(j => j.JobOrderId == payment.JobOrderId);
            var customerName = job != null
                ? (await db.Customers.AsNoTracking().Where(c => c.CustomerId == job.CustomerId).FirstOrDefaultAsync())?.FullName ?? "Customer"
                : "Customer";

            string subStr = payment.SubmissionId.ToString();
            var audit = await db.AuditEntries.AsNoTracking()
                .Where(a => a.EntityType == "Payment" && a.Action == "Added" && a.Changes.Contains(subStr))
                .OrderByDescending(a => a.AuditEntryId)
                .FirstOrDefaultAsync();

            string recordedBy = "Not recorded";
            if (audit != null && !string.IsNullOrWhiteSpace(audit.Actor) && audit.Actor != "Unattributed application")
            {
                var staff = await db.Staff.AsNoTracking().FirstOrDefaultAsync(s => s.UserId == audit.Actor);
                recordedBy = staff?.DisplayName ?? audit.Actor;
            }

            var validPayments = job?.Payments.Where(p => !p.IsVoided).ToList() ?? new List<Payment>();
            decimal totalPaid = validPayments.Sum(p => p.AmountPaid);
            decimal? totalEstimatedCost = job?.TotalEstimatedCost;
            decimal promoDiscount = job != null && !db.IsLegacyPrototypeTenantA
                ? (await db.PromotionRedemptions.AsNoTracking()
                    .Where(r => r.JobOrderId == job.JobOrderId)
                    .SumAsync(r => (decimal?)r.DiscountAmount) ?? 0m)
                : 0m;
            decimal? effectiveTotal = totalEstimatedCost.HasValue ? Math.Max(0m, totalEstimatedCost.Value - promoDiscount) : null;
            decimal? outstandingBalance = effectiveTotal.HasValue ? Math.Max(0m, effectiveTotal.Value - totalPaid) : null;
            decimal? customerCredit = effectiveTotal.HasValue ? Math.Max(0m, totalPaid - effectiveTotal.Value) : null;

            return Results.Ok(new
            {
                paymentId = payment.PaymentId,
                receiptReference = payment.ReceiptReference,
                paymentDate = payment.CreatedAt,
                customerName,
                jobOrderId = payment.JobOrderId,
                vehicleDetails = job?.VehicleDisplay ?? "Vehicle Details",
                paymentType = payment.PaymentType,
                paymentMethod = payment.PaymentMethod,
                amountReceived = payment.AmountPaid,
                totalEstimatedCost,
                promoDiscount,
                totalPaid,
                outstandingBalance,
                customerCredit,
                recordedBy,
                isVoided = payment.IsVoided,
                voidReason = payment.VoidReason ?? "",
                voidedAtUtc = payment.VoidedAtUtc,
                calculatedAtUtc = DateTime.UtcNow,
                businessDetails
            });
        });
        crm.MapGet("/payments/{id:int}/details", async (int id, TenantCrmDbContext db, ClaimsPrincipal user) =>
        {
            var payment = await db.Payments.AsNoTracking().FirstOrDefaultAsync(p => p.PaymentId == id);
            if (payment == null) return Results.NotFound();

            var job = await db.JobOrders.AsNoTracking()
                .Include(j => j.Payments)
                .FirstOrDefaultAsync(j => j.JobOrderId == payment.JobOrderId);
            var customer = job?.CustomerId.HasValue == true
                ? await db.Customers.AsNoTracking().FirstOrDefaultAsync(c => c.CustomerId == job.CustomerId.Value)
                : null;
            var branch = await db.Branches.AsNoTracking().FirstOrDefaultAsync(b => b.BranchId == payment.BranchId);

            string subStr = payment.SubmissionId.ToString();
            var audit = await db.AuditEntries.AsNoTracking()
                .Where(a => a.EntityType == "Payment" && a.Action == "Added" && a.Changes.Contains(subStr))
                .OrderByDescending(a => a.AuditEntryId)
                .FirstOrDefaultAsync();
            string recordedBy = "Not recorded";
            if (audit != null && !string.IsNullOrWhiteSpace(audit.Actor) && audit.Actor != "Unattributed application")
            {
                var staff = await db.Staff.AsNoTracking().FirstOrDefaultAsync(s => s.UserId == audit.Actor);
                recordedBy = staff?.DisplayName ?? audit.Actor;
            }

            object? relatedTransaction = null;
            var refunds = new List<object>();
            var jobPayments = new List<object>();
            if (job != null)
            {
                var sett = WorkshopReadinessService.EvaluateFinancialSettlement(db, job);
                decimal promoDisc = !db.IsLegacyPrototypeTenantA
                    ? (await db.PromotionRedemptions.AsNoTracking()
                        .Where(r => r.JobOrderId == job.JobOrderId)
                        .SumAsync(r => (decimal?)r.DiscountAmount) ?? 0m)
                    : 0m;
                relatedTransaction = new
                {
                    job.JobOrderId,
                    jobReference = RecordReference.JobOrder(job.JobOrderId),
                    customerName = customer?.FullName ?? "Customer",
                    customerReference = job.CustomerId.HasValue ? RecordReference.Customer(job.CustomerId.Value) : "Unlinked",
                    job.Status,
                    job.EstimateNumber,
                    vehicleDisplay = job.VehicleDisplay,
                    job.TotalEstimatedCost,
                    promoDiscount = promoDisc,
                    requiredDeposit = sett.RequiredDeposit,
                    grossValidPaid = sett.TotalPaid,
                    totalRefunded = sett.TotalRefunded,
                    netPaid = sett.NetPaid,
                    remainingDeposit = sett.RemainingDeposit,
                    collectibleBalance = sett.CollectibleBalance,
                    hasDepositDeficiency = sett.HasDepositDeficiency,
                    unknownPurposePaymentCount = sett.UnknownPurposePaymentCount,
                    settlementStatus = sett.SettlementStatus
                };

                jobPayments = job.Payments.OrderByDescending(p => p.PaymentId).Select(p => (object)new
                {
                    p.PaymentId,
                    p.ReceiptReference,
                    p.AmountPaid,
                    p.PaymentMethod,
                    p.IsVoided,
                    p.CreatedAt
                }).ToList();

                refunds = (await db.Refunds.AsNoTracking()
                    .Where(r => r.JobOrderId == job.JobOrderId)
                    .OrderByDescending(r => r.RefundId)
                    .ToListAsync())
                    .Select(r => (object)new
                    {
                        r.RefundId,
                        refundReference = $"RFND-{r.RefundId:D5}",
                        refundedAtUtc = r.RefundDateUtc,
                        r.Amount,
                        r.RefundMethod,
                        r.AuthorizedBy,
                        r.Reason
                    })
                    .ToList();
            }

            return Results.Ok(new
            {
                paymentSummary = new
                {
                    payment.PaymentId,
                    payment.ReceiptReference,
                    status = payment.IsVoided ? "Voided" : "Valid",
                    payment.AmountPaid,
                    payment.PaymentType,
                    payment.PaymentPurpose,
                    payment.PayerType,
                    payment.PaymentMethod,
                    payment.AllowCustomerCredit,
                    payment.CreatedAt,
                    branchName = branch?.BranchName ?? "Main Branch",
                    payment.RowVersion
                },
                relatedTransaction,
                historyAndCorrections = new
                {
                    recordedBy,
                    payment.IsVoided,
                    payment.VoidReason,
                    payment.VoidedAtUtc,
                    jobPayments,
                    refunds
                }
            });
        });
    }
}
