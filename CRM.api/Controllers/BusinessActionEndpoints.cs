#nullable enable
using System.Security.Claims;
using crm.domain.entities;
using CRM.infrastructure.data;
using Microsoft.EntityFrameworkCore;

namespace CRM.api;

public static class BusinessActionEndpoints
{
    private static readonly HashSet<string> ValidStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "Pending Approval", "Planned", "In Progress", "Completed", "Rejected"
    };

    public static void MapBusinessActionEndpoints(this WebApplication app)
    {
        var crm = app.MapGroup("/crm/bi/actions").RequireAuthorization("TenantOperations");

        crm.MapGet("", async (string? status, string? sourceFinding, int? branchId, TenantCrmDbContext db, ClaimsPrincipal user) =>
        {
            if (db.IsLegacyPrototypeTenantA)
                return Results.Ok(Array.Empty<BusinessAction>());

            int? effectiveBranchId = TenantPermissions.GetUserBranchId(user) ?? (branchId is > 0 ? branchId : null);
            var query = db.BusinessActions.AsNoTracking();
            if (effectiveBranchId.HasValue)
                query = query.Where(a => a.BranchId == effectiveBranchId.Value);
            if (!string.IsNullOrWhiteSpace(status))
                query = query.Where(a => a.Status == status.Trim());
            if (!string.IsNullOrWhiteSpace(sourceFinding))
                query = query.Where(a => a.SourceFinding == sourceFinding.Trim());

            return Results.Ok(await query.OrderByDescending(a => a.ActionId).ToListAsync());
        });

        crm.MapPost("", async (CreateBusinessActionRequest request, TenantCrmDbContext db, ClaimsPrincipal user) =>
        {
            if (db.IsLegacyPrototypeTenantA)
                return Results.BadRequest(new { error = "BI Actions are not available on Plan A (Tenant A)." });

            if (string.IsNullOrWhiteSpace(request.SourceFinding))
                return Results.BadRequest(new { error = "Source BI finding is required." });
            if (string.IsNullOrWhiteSpace(request.SystemAction))
                return Results.BadRequest(new { error = "System action is required." });
            if (string.IsNullOrWhiteSpace(request.Reason))
                return Results.BadRequest(new { error = "A documented reason is required for every BI action." });

            string actor = user.FindFirstValue(ClaimTypes.Name) ?? user.FindFirstValue(ClaimTypes.NameIdentifier) ?? db.AuditActor;
            bool isOwner = TenantPermissions.Has(user, "Staff.Manage");
            string initialStatus = !isOwner
                ? "Pending Approval"
                : (string.IsNullOrWhiteSpace(request.Status) || !ValidStatuses.Contains(request.Status.Trim())
                    ? "Planned"
                    : request.Status.Trim());

            var action = new BusinessAction
            {
                BranchId = TenantPermissions.GetUserBranchId(user) ?? 1,
                SourceFinding = request.SourceFinding.Trim(),
                SystemAction = request.SystemAction.Trim(),
                TargetGroup = request.TargetGroup?.Trim() ?? "General Workshop / Customers",
                CustomerId = request.CustomerId > 0 ? request.CustomerId : null,
                Reason = request.Reason.Trim(),
                ResponsibleStaff = string.IsNullOrWhiteSpace(request.ResponsibleStaff) ? actor : request.ResponsibleStaff.Trim(),
                Status = initialStatus,
                ActualOutcome = request.ActualOutcome?.Trim() ?? "",
                CreatedBy = actor,
                CreatedAtUtc = DateTime.UtcNow,
                CompletedAtUtc = initialStatus == "Completed" ? DateTime.UtcNow : null
            };

            db.BusinessActions.Add(action);
            await db.SaveChangesAsync();

            db.AuditEntries.Add(new AuditEntry
            {
                OccurredAtUtc = DateTime.UtcNow,
                Actor = actor,
                EntityType = "BusinessAction",
                Action = isOwner ? "CreateBiAction" : "RequestBiAction",
                Changes = System.Text.Json.JsonSerializer.Serialize(new
                {
                    action.ActionId,
                    action.SourceFinding,
                    action.SystemAction,
                    action.TargetGroup,
                    action.Reason,
                    action.ResponsibleStaff
                })
            });
            await db.SaveChangesAsync();

            return Results.Created($"/crm/bi/actions/{action.ActionId}", action);
        });

        crm.MapPut("/{id:int}/status", async (int id, UpdateBusinessActionStatusRequest request, TenantCrmDbContext db, ClaimsPrincipal user) =>
        {
            if (db.IsLegacyPrototypeTenantA)
                return Results.BadRequest(new { error = "BI Actions are not available on Plan A (Tenant A)." });

            var action = await db.BusinessActions.FindAsync(id);
            if (action == null) return Results.NotFound();

            if (string.IsNullOrWhiteSpace(request.Status) || !ValidStatuses.Contains(request.Status.Trim()))
                return Results.BadRequest(new { error = "Status must be Planned, In Progress, or Completed." });

            if (request.RowVersion is { Length: > 0 })
                db.Entry(action).Property(a => a.RowVersion).OriginalValue = request.RowVersion;

            string nextStatus = request.Status.Trim();
            bool isOwner = TenantPermissions.Has(user, "Staff.Manage");
            if (!isOwner && (string.Equals(action.Status, "Pending Approval", StringComparison.OrdinalIgnoreCase)
                          || string.Equals(action.Status, "Rejected", StringComparison.OrdinalIgnoreCase)))
                return Results.BadRequest(new { error = "This BI action requires Owner/Manager approval before execution." });

            action.Status = nextStatus;
            if (request.ActualOutcome != null)
                action.ActualOutcome = request.ActualOutcome.Trim();
            action.CompletedAtUtc = string.Equals(nextStatus, "Completed", StringComparison.OrdinalIgnoreCase)
                ? (action.CompletedAtUtc ?? DateTime.UtcNow)
                : null;

            string actor = user.FindFirstValue(ClaimTypes.Name) ?? user.FindFirstValue(ClaimTypes.NameIdentifier) ?? db.AuditActor;
            db.AuditEntries.Add(new AuditEntry
            {
                OccurredAtUtc = DateTime.UtcNow,
                Actor = actor,
                EntityType = "BusinessAction",
                Action = "UpdateBiActionStatus",
                Changes = System.Text.Json.JsonSerializer.Serialize(new { action.ActionId, action.Status, action.ActualOutcome })
            });

            await db.SaveChangesAsync();
            return Results.Ok(action);
        });

        crm.MapPost("/{id:int}/review", async (int id, ReviewBusinessActionRequest request, TenantCrmDbContext db, ClaimsPrincipal user) =>
        {
            if (db.IsLegacyPrototypeTenantA)
                return Results.BadRequest(new { error = "BI Actions are not available on Plan A (Tenant A)." });
            if (!TenantPermissions.Has(user, "Staff.Manage"))
                return Results.Forbid();

            var action = await db.BusinessActions.FindAsync(id);
            if (action == null) return Results.NotFound();
            if (!string.Equals(action.Status, "Pending Approval", StringComparison.OrdinalIgnoreCase))
                return Results.Conflict(new { error = $"BI action is already '{action.Status}'." });

            if (request.RowVersion is { Length: > 0 })
                db.Entry(action).Property(a => a.RowVersion).OriginalValue = request.RowVersion;

            string actor = user.FindFirstValue(ClaimTypes.Name) ?? user.FindFirstValue(ClaimTypes.NameIdentifier) ?? db.AuditActor;
            action.Status = request.Approve ? "Planned" : "Rejected";
            action.ReviewedBy = actor;
            action.ReviewedAtUtc = DateTime.UtcNow;
            action.ReviewNotes = request.Notes?.Trim() ?? "";

            db.AuditEntries.Add(new AuditEntry
            {
                OccurredAtUtc = DateTime.UtcNow,
                Actor = actor,
                EntityType = "BusinessAction",
                Action = request.Approve ? "ApproveBiAction" : "RejectBiAction",
                Changes = System.Text.Json.JsonSerializer.Serialize(new
                {
                    action.ActionId,
                    action.Status,
                    action.ReviewNotes
                })
            });

            await db.SaveChangesAsync();
            return Results.Ok(action);
        });

        crm.MapGet("/evidence", async (int? branchId, TenantCrmDbContext db, ClaimsPrincipal user) =>
        {
            if (db.IsLegacyPrototypeTenantA)
                return Results.Ok(new { retentionTrend = Array.Empty<object>(), csatTrend = Array.Empty<object>(), topServices = Array.Empty<object>() });

            int? scopedBranch = TenantPermissions.GetUserBranchId(user) ?? (branchId is > 0 ? branchId : null);
            var now = DateTime.UtcNow;
            var startUtc = now.AddDays(-180);

            var jobQuery = db.JobOrders.AsNoTracking()
                .Where(j => !j.IsArchived && j.CustomerId.HasValue && (j.Status == "Completed" || j.Status == "Released"));
            if (scopedBranch.HasValue)
                jobQuery = jobQuery.Where(j => j.BranchId == scopedBranch.Value);

            var jobs = await jobQuery.Select(j => new { j.JobOrderId, CustomerId = j.CustomerId!.Value, j.CreatedAt }).ToListAsync();
            var completedByCustomer = jobs.GroupBy(j => j.CustomerId)
                .ToDictionary(g => g.Key, g => g.Select(x => x.CreatedAt).OrderBy(d => d).ToList());

            var buckets = new List<(string Label, DateTime Start, DateTime End)>();
            var cursor = new DateTime(startUtc.Year, startUtc.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            var endMonth = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            while (cursor <= endMonth)
            {
                var next = cursor.AddMonths(1);
                buckets.Add((cursor.ToString("MMM yyyy"), cursor, next > now ? now : next.AddSeconds(-1)));
                cursor = next;
            }

            var retentionTrend = buckets.Select(b =>
            {
                DateTime cutoff = b.End.AddDays(-90);
                int eligible = 0, returned = 0;
                foreach (var visits in completedByCustomer.Values)
                {
                    var prior = visits.Where(d => d <= b.End).ToList();
                    if (prior.Count == 0) continue;
                    bool repeated = false;
                    for (int i = 1; i < prior.Count; i++)
                    {
                        if ((prior[i] - prior[i - 1]).TotalDays <= 90.0) { repeated = true; break; }
                    }
                    if (prior[0] <= cutoff || prior.Count >= 2)
                    {
                        eligible++;
                        if (repeated) returned++;
                    }
                }
                double pct = eligible > 0 ? Math.Round((double)returned / eligible * 100.0, 1) : 0.0;
                return new { label = b.Label, returnRatePct = pct, eligible, returned };
            }).ToList();

            var feedbackQuery = db.Feedbacks.AsNoTracking().Where(f => f.IsActive && f.CreatedAt >= startUtc && f.CreatedAt <= now);
            if (scopedBranch.HasValue)
            {
                var branchJobIds = jobs.Select(j => j.JobOrderId).ToHashSet();
                feedbackQuery = feedbackQuery.Where(f => branchJobIds.Contains(f.JobOrderId));
            }
            var feedbacks = await feedbackQuery.Select(f => new { f.RatingScore, f.CreatedAt }).ToListAsync();
            var csatTrend = buckets.Select(b =>
            {
                var inMonth = feedbacks.Where(f => f.CreatedAt >= b.Start && f.CreatedAt <= b.End).ToList();
                double pct = inMonth.Count > 0 ? Math.Round((double)inMonth.Count(f => f.RatingScore >= 4) / inMonth.Count * 100.0, 1) : 0.0;
                return new { label = b.Label, csatPct = pct, count = inMonth.Count };
            }).ToList();

            var taskQuery = db.JobTasks.AsNoTracking().Where(t => !t.IsArchived && t.CreatedAt >= startUtc);
            if (scopedBranch.HasValue)
            {
                var allBranchJobIds = await db.JobOrders.AsNoTracking().Where(j => !j.IsArchived && j.BranchId == scopedBranch.Value).Select(j => j.JobOrderId).ToListAsync();
                taskQuery = taskQuery.Where(t => allBranchJobIds.Contains(t.JobOrderId));
            }
            var tasks = await taskQuery.Select(t => new { t.ServiceNameSnapshot, t.ServiceId }).ToListAsync();
            var topServices = tasks
                .GroupBy(t => string.IsNullOrWhiteSpace(t.ServiceNameSnapshot) ? t.ServiceId : t.ServiceNameSnapshot!)
                .Select(g => new { serviceName = g.Key, count = g.Count() })
                .OrderByDescending(x => x.count)
                .Take(5)
                .ToList();

            return Results.Ok(new { retentionTrend, csatTrend, topServices });
        });
    }
}
