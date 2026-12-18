using System.Security.Claims;
using CRM.infrastructure.data;
using Microsoft.EntityFrameworkCore;

namespace CRM.api;

public static class TaskReviewEndpoints
{
    public static void MapTaskReviewEndpoints(this WebApplication app)
    {
        var crm = app.MapGroup("/crm/job-tasks").RequireAuthorization("TenantOperations");
        crm.MapPost("/{id:int}/submit", (int id) =>
            Results.Json(new { error = "The separate QA review workflow has been removed. Mark Ongoing tasks directly as Done." }, statusCode: StatusCodes.Status410Gone));
        crm.MapPost("/{id:int}/review", (int id) =>
            Results.Json(new { error = "The separate QA approval and rework workflow has been removed." }, statusCode: StatusCodes.Status410Gone));
        crm.MapGet("/{id:int}/reviews", async (int id, TenantCrmDbContext db, ClaimsPrincipal user) =>
        {
            var task = await db.JobTasks.AsNoTracking().FirstOrDefaultAsync(t => t.JobTaskId == id);
            if (task == null) return Results.NotFound();
            if (TenantPermissions.Technician(user))
            {
                string userId = user.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
                var dirIdsSameRole = await WorkshopEndpointHelpers.GetSharedDirectoryIdsForCallerAsync(db, user);

                var job = await db.JobOrders.AsNoTracking().FirstOrDefaultAsync(j => j.JobOrderId == task.JobOrderId);
                if (job == null) return Results.NotFound();

                bool isJobLead = !string.IsNullOrWhiteSpace(job.AssignedMechanicUserId)
                    && (string.Equals(job.AssignedMechanicUserId, userId, StringComparison.OrdinalIgnoreCase)
                        || dirIdsSameRole.Contains(job.AssignedMechanicUserId));
                bool isTaskAssigned = await db.TaskAssignments.AsNoTracking().AnyAsync(ta =>
                    ta.JobTaskId == id && (ta.UserId == userId || dirIdsSameRole.Contains(ta.UserId)));
                if (!isJobLead && !isTaskAssigned) return Results.NotFound();
            }
            return Results.Ok(await db.TaskReviews.AsNoTracking().Where(r => r.JobTaskId == id).OrderByDescending(r => r.Id).ToListAsync());
        });
    }
}
