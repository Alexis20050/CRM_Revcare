#nullable enable
using System.Security.Claims;
using System.Text.Json;
using crm.domain.entities;
using CRM.infrastructure.data;
using CRM.infrastructure.services;
using Microsoft.EntityFrameworkCore;

namespace CRM.api;

public static class CancellationEndpoints
{
    public static void MapCancellationEndpoints(this WebApplication app)
    {
        var crm = app.MapGroup("/crm").RequireAuthorization("TenantOperations");

        crm.MapGet("/job-orders/{id:int}/cancellation-eligibility", async (int id, TenantCrmDbContext db) =>
        {
            var job = await db.JobOrders.AsNoTracking().FirstOrDefaultAsync(j => j.JobOrderId == id);
            if (job == null) return Results.NotFound();

            var eligibility = CancellationRefundService.EvaluateEligibility(db, job);
            var activeTerms = await EstimateEndpoints.GetActiveTermsAsync(db);
            var customerName = job.CustomerId.HasValue
                ? await db.Customers.AsNoTracking().Where(c => c.CustomerId == job.CustomerId.Value).Select(c => c.FullName).FirstOrDefaultAsync()
                : null;

            var matchedTerms = WorkshopReadinessService.GetTermsAcceptancesForJob(db, id).FirstOrDefault();

            var tasks = await db.JobTasks.AsNoTracking().Where(t => t.JobOrderId == id).ToListAsync();
            var payments = await db.Payments.AsNoTracking().Where(p => p.JobOrderId == id && !p.IsVoided).OrderByDescending(p => p.PaymentId).ToListAsync();
            var refunds = await db.Refunds.AsNoTracking().Where(r => r.JobOrderId == id).OrderByDescending(r => r.RefundId).ToListAsync();

            return Results.Ok(new
            {
                jobOrderId = job.JobOrderId,
                jobReference = RecordReference.JobOrder(job.JobOrderId),
                customerName = customerName ?? "Walk-in Customer",
                vehicleDetails = job.VehicleDisplay,
                jobStatus = JobOrderWorkflow.Normalize(job.Status),
                totalEstimatedCost = job.TotalEstimatedCost,
                eligibility.CanDirectCancel,
                eligibility.RequiresReview,
                eligibility.IsBlocked,
                eligibility.StatusExplanation,
                eligibility.TotalPaid,
                eligibility.TotalRefunded,
                eligibility.RemainingRefundable,
                completedTaskCount = tasks.Count(t => t.Status is "Done" or "Completed"),
                ongoingTaskCount = tasks.Count(t => t.Status == "Ongoing"),
                totalTaskCount = tasks.Count,
                reasonCategories = CancellationRefundService.CancellationReasonCategories,
                refundMethods = CancellationRefundService.RefundMethods,
                existingRequest = eligibility.ExistingActiveRequest == null ? null : new
                {
                    eligibility.ExistingActiveRequest.RequestId,
                    eligibility.ExistingActiveRequest.Status,
                    eligibility.ExistingActiveRequest.ReasonCategory,
                    eligibility.ExistingActiveRequest.ReasonExplanation,
                    eligibility.ExistingActiveRequest.IncurredCharges,
                    eligibility.ExistingActiveRequest.ProposedRefund,
                    eligibility.ExistingActiveRequest.ApprovedRefund,
                    eligibility.ExistingActiveRequest.ReviewJustification,
                    eligibility.ExistingActiveRequest.RequestedBy,
                    eligibility.ExistingActiveRequest.RequestedAtUtc
                },
                payments = payments.Select(p => new
                {
                    p.PaymentId,
                    receiptReference = RecordReference.Receipt(p.PaymentId),
                    p.AmountPaid,
                    p.PaymentType,
                    p.PaymentMethod,
                    p.CreatedAt
                }),
                refunds = refunds.Select(r => new
                {
                    r.RefundId,
                    refundReference = RecordReference.Refund(r.RefundId),
                    r.Amount,
                    r.RefundMethod,
                    r.RecipientName,
                    r.Reason,
                    r.AuthorizedBy,
                    r.RefundDateUtc
                }),
                policy = new
                {
                    activeTerms.Version,
                    activeTerms.Title,
                    activeTerms.Terms,
                    termsAccepted = matchedTerms != null,
                    acceptedDetails = matchedTerms?.RawChanges
                }
            });
        });

        crm.MapPost("/job-orders/{id:int}/cancel", (int id, JobCancelApiRequest request, TenantCrmDbContext db, ClaimsPrincipal user) =>
        {
            var job = db.JobOrders.AsNoTracking().FirstOrDefault(j => j.JobOrderId == id);
            if (job == null) return Results.NotFound();

            string actor = user.FindFirstValue(ClaimTypes.Name) ?? user.Identity?.Name ?? db.AuditActor;
            var eligibility = CancellationRefundService.EvaluateEligibility(db, job);
            if (eligibility.IsBlocked)
                return Results.Conflict(new { error = eligibility.StatusExplanation });

            if (eligibility.CanDirectCancel)
            {
                CancellationRefundService.DirectCancelUnpaidJob(db, id, request.ReasonCategory ?? "", request.Explanation ?? "", actor);
                return Results.Ok(new { directCancelled = true, jobStatus = "Cancelled" });
            }

            var created = CancellationRefundService.SubmitCancellationRequest(
                db,
                id,
                request.ReasonCategory ?? "",
                request.Explanation ?? "",
                actor,
                request.IncurredCharges,
                request.ProposedRefund);

            return Results.Created($"/crm/cancellations/{created.RequestId}", new
            {
                directCancelled = false,
                request = new
                {
                    created.RequestId,
                    created.JobOrderId,
                    created.Status,
                    created.ReasonCategory,
                    created.ProposedRefund
                }
            });
        });

        crm.MapGet("/cancellations", async (TenantCrmDbContext db) =>
        {
            var requests = await db.JobCancellationRequests.AsNoTracking()
                .Include(r => r.Refunds)
                .OrderByDescending(r => r.RequestId)
                .ToListAsync();
            var jobs = await db.JobOrders.AsNoTracking().ToDictionaryAsync(j => j.JobOrderId);
            var customers = await db.Customers.AsNoTracking().ToDictionaryAsync(c => c.CustomerId);
            var payments = await db.Payments.AsNoTracking().Where(p => !p.IsVoided).ToListAsync();
            var refunds = await db.Refunds.AsNoTracking().ToListAsync();

            var list = requests.Select(r =>
            {
                jobs.TryGetValue(r.JobOrderId, out var job);
                Customer? cust = job?.CustomerId is int cid && customers.TryGetValue(cid, out var c) ? c : null;
                decimal paid = payments.Where(p => p.JobOrderId == r.JobOrderId).Sum(p => p.AmountPaid);
                decimal refunded = refunds.Where(rf => rf.JobOrderId == r.JobOrderId).Sum(rf => rf.Amount);
                return new
                {
                    r.RequestId,
                    requestReference = RecordReference.CancellationRequest(r.RequestId),
                    r.JobOrderId,
                    jobReference = RecordReference.JobOrder(r.JobOrderId),
                    customerName = cust?.FullName ?? "Walk-in Customer",
                    vehicleDetails = job?.VehicleDisplay ?? "",
                    jobStatus = job != null ? JobOrderWorkflow.Normalize(job.Status) : "",
                    r.Status,
                    r.ReasonCategory,
                    r.ReasonExplanation,
                    r.TotalPaidAtRequest,
                    r.IncurredCharges,
                    r.ProposedRefund,
                    r.ApprovedRefund,
                    totalPaid = paid,
                    totalRefunded = refunded,
                    remainingRefundable = Math.Max(0m, paid - refunded),
                    r.RequestedBy,
                    r.RequestedAtUtc,
                    r.ReviewedBy,
                    r.ReviewedAtUtc,
                    r.ReviewJustification
                };
            });

            return Results.Ok(list);
        });

        crm.MapPost("/cancellations/{requestId:int}/decision", (int requestId, CancellationDecisionRequest request, TenantCrmDbContext db, ClaimsPrincipal user) =>
        {
            bool hasManagerAuthority = TenantPermissions.Has(user, "Payments.Correct");
            string actor = user.FindFirstValue(ClaimTypes.Name) ?? user.Identity?.Name ?? db.AuditActor;

            CancellationRefundService.ReviewCancellationRequest(
                db,
                requestId,
                request.Action ?? "",
                request.Justification ?? "",
                actor,
                hasManagerAuthority,
                request.ApprovedRefundAmount);

            var updated = db.JobCancellationRequests.AsNoTracking().First(r => r.RequestId == requestId);
            return Results.Ok(new
            {
                updated.RequestId,
                updated.Status,
                updated.ApprovedRefund,
                updated.ReviewJustification,
                updated.ReviewedBy,
                updated.ReviewedAtUtc
            });
        });

        crm.MapPost("/cancellations/{requestId:int}/withdraw", (int requestId, CancellationDecisionRequest request, TenantCrmDbContext db, ClaimsPrincipal user) =>
        {
            string actor = user.FindFirstValue(ClaimTypes.Name) ?? user.Identity?.Name ?? db.AuditActor;
            CancellationRefundService.ReviewCancellationRequest(
                db,
                requestId,
                "Withdraw",
                request.Justification ?? "Withdrawn by advisor.",
                actor,
                reviewerHasManagerAuthority: false);

            var updated = db.JobCancellationRequests.AsNoTracking().First(r => r.RequestId == requestId);
            return Results.Ok(new { updated.RequestId, updated.Status });
        });

        crm.MapGet("/refunds", async (TenantCrmDbContext db) =>
        {
            var refunds = await db.Refunds.AsNoTracking().OrderByDescending(r => r.RefundId).ToListAsync();
            var jobs = await db.JobOrders.AsNoTracking().ToDictionaryAsync(j => j.JobOrderId);
            var customers = await db.Customers.AsNoTracking().ToDictionaryAsync(c => c.CustomerId);

            return Results.Ok(refunds.Select(r =>
            {
                jobs.TryGetValue(r.JobOrderId, out var job);
                Customer? cust = job?.CustomerId is int cid && customers.TryGetValue(cid, out var c) ? c : null;
                return new
                {
                    r.RefundId,
                    refundReference = RecordReference.Refund(r.RefundId),
                    r.JobOrderId,
                    jobReference = RecordReference.JobOrder(r.JobOrderId),
                    r.CancellationRequestId,
                    r.PaymentId,
                    customerName = cust?.FullName ?? r.RecipientName,
                    r.RecipientName,
                    r.Amount,
                    r.RefundMethod,
                    r.Reason,
                    r.AuthorizedBy,
                    r.RefundDateUtc
                };
            }));
        });

        crm.MapPost("/job-orders/{id:int}/refunds", (int id, RefundApiRequest request, TenantCrmDbContext db, ClaimsPrincipal user) =>
        {
            bool hasManagerAuthority = TenantPermissions.Has(user, "Payments.Correct");
            string actor = user.FindFirstValue(ClaimTypes.Name) ?? user.Identity?.Name ?? db.AuditActor;

            var refund = CancellationRefundService.RecordRefund(
                db,
                id,
                request.CancellationRequestId,
                request.PaymentId,
                request.Amount,
                request.RefundMethod ?? "",
                request.RecipientName ?? "",
                request.Reason ?? "",
                actor,
                hasManagerAuthority,
                request.SubmissionId);

            return Results.Created($"/crm/refunds/{refund.RefundId}", new
            {
                refund.RefundId,
                refundReference = RecordReference.Refund(refund.RefundId),
                refund.JobOrderId,
                refund.Amount,
                refund.RefundMethod,
                refund.RecipientName,
                refund.RefundDateUtc
            });
        });

        crm.MapPost("/job-orders/{id:int}/archive", async (int id, JobArchiveApiRequest request, TenantCrmDbContext db, ClaimsPrincipal user) =>
        {
            if (string.IsNullOrWhiteSpace(request.Reason) || request.Reason.Trim().Length < 4)
                return Results.BadRequest(new { error = "A mandatory archive reason (at least 4 characters) is required." });

            var job = await db.JobOrders.FindAsync(id);
            if (job == null) return Results.NotFound();
            if (job.IsArchived) return Results.Conflict(new { error = $"Job Order #{id} is already archived." });

            string norm = JobOrderWorkflow.Normalize(job.Status);
            if (norm is not ("Completed" or "Released" or "Cancelled"))
                return Results.Conflict(new { error = $"Only Completed, Released, or Cancelled jobs can be archived (current status: {norm})." });

            string actor = user.FindFirstValue(ClaimTypes.Name) ?? user.Identity?.Name ?? db.AuditActor;
            job.IsArchived = true;
            job.ArchivedAtUtc = DateTime.UtcNow;
            job.ArchivedBy = actor;
            job.ArchiveReason = request.Reason.Trim();
            db.AuditEntries.Add(new AuditEntry
            {
                OccurredAtUtc = DateTime.UtcNow,
                Actor = actor,
                EntityType = "JobOrder",
                Action = "Archived",
                Changes = JsonSerializer.Serialize(new { job.JobOrderId, job.Status, Reason = job.ArchiveReason })
            });
            await db.SaveChangesAsync();
            return Results.Ok(new { job.JobOrderId, job.IsArchived });
        });

        crm.MapPost("/job-orders/{id:int}/restore", async (int id, JobArchiveApiRequest request, TenantCrmDbContext db, ClaimsPrincipal user) =>
        {
            if (string.IsNullOrWhiteSpace(request.Reason) || request.Reason.Trim().Length < 4)
                return Results.BadRequest(new { error = "A mandatory restoration reason is required." });

            var job = await db.JobOrders.FindAsync(id);
            if (job == null) return Results.NotFound();
            if (!job.IsArchived) return Results.Conflict(new { error = $"Job Order #{id} is not archived." });

            string actor = user.FindFirstValue(ClaimTypes.Name) ?? user.Identity?.Name ?? db.AuditActor;
            job.IsArchived = false;
            db.AuditEntries.Add(new AuditEntry
            {
                OccurredAtUtc = DateTime.UtcNow,
                Actor = actor,
                EntityType = "JobOrder",
                Action = "Restored",
                Changes = JsonSerializer.Serialize(new { job.JobOrderId, job.Status, Reason = request.Reason.Trim() })
            });
            await db.SaveChangesAsync();
            return Results.Ok(new { job.JobOrderId, job.IsArchived });
        });
    }
}
