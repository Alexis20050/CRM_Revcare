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
        "Planned", "In Progress", "Completed"
    };

    public static void MapBusinessActionEndpoints(this WebApplication app)
    {
        var crm = app.MapGroup("/crm/bi/actions").RequireAuthorization("TenantOperations");

        crm.MapGet("", async (string? status, string? sourceFinding, TenantCrmDbContext db) =>
        {
            if (db.IsLegacyPrototypeTenantA)
                return Results.Ok(Array.Empty<BusinessAction>());

            var query = db.BusinessActions.AsNoTracking();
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
            string initialStatus = string.IsNullOrWhiteSpace(request.Status) || !ValidStatuses.Contains(request.Status.Trim())
                ? "Planned"
                : request.Status.Trim();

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
                Action = "CreateBiAction",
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
    }
}
