#nullable enable
using System.Security.Claims;
using crm.domain.entities;
using CRM.infrastructure.data;
using Microsoft.EntityFrameworkCore;

namespace CRM.api;

public static class CustomerRetentionEndpoints
{
    public static void MapCustomerRetentionEndpoints(this WebApplication app)
    {
        var crm = app.MapGroup("/crm/retentions").RequireAuthorization("TenantOperations");

        crm.MapGet("/summary", async (TenantCrmDbContext db) =>
        {
            var now = DateTime.UtcNow;
            var customers = await db.Customers.AsNoTracking().Where(c => c.IsActive).ToListAsync();
            var vehicles = await db.Vehicles.AsNoTracking().ToListAsync();
            var jobs = await db.JobOrders.AsNoTracking().Where(j => !j.IsArchived).ToListAsync();
            var payments = await db.Payments.AsNoTracking().Where(p => !p.IsVoided).ToListAsync();
            var refunds = await db.Refunds.AsNoTracking().ToListAsync();
            var feedbacks = await db.Feedbacks.AsNoTracking().Where(f => f.IsActive).ToListAsync();
            var complaints = await db.Complaints.AsNoTracking().Where(c => c.IsActive).ToListAsync();
            var inquiries = await db.Inquiries.AsNoTracking().Where(i => i.IsActive).ToListAsync();
            var outreaches = db.IsLegacyPrototypeTenantA
                ? new List<RetentionOutreach>()
                : await db.RetentionOutreaches.AsNoTracking().OrderByDescending(o => o.OutreachId).ToListAsync();
            var promotions = db.IsLegacyPrototypeTenantA
                ? new List<PromotionCampaign>()
                : await db.PromotionCampaigns.AsNoTracking().OrderByDescending(p => p.PromotionCampaignId).ToListAsync();

            var jobToCustomer = jobs.Where(j => j.CustomerId.HasValue).ToDictionary(j => j.JobOrderId, j => j.CustomerId!.Value);

            var customerRows = customers.Select(c =>
            {
                var custJobs = jobs.Where(j => j.CustomerId == c.CustomerId).OrderByDescending(j => j.CreatedAt).ToList();
                var completedJobs = custJobs.Where(j => j.Status is "Completed" or "Released").ToList();
                var custJobIds = custJobs.Select(j => j.JobOrderId).ToHashSet();

                decimal netSpend = Math.Max(0m,
                    payments.Where(p => custJobIds.Contains(p.JobOrderId)).Sum(p => p.AmountPaid)
                    - refunds.Where(r => custJobIds.Contains(r.JobOrderId)).Sum(r => r.Amount));

                var custRatings = feedbacks.Where(f => custJobIds.Contains(f.JobOrderId)).Select(f => f.RatingScore).ToList();
                double? avgRating = custRatings.Count > 0 ? Math.Round(custRatings.Average(), 1) : null;
                int openComplaints = complaints.Count(cmp => (cmp.CustomerId == c.CustomerId || (cmp.JobOrderId.HasValue && custJobIds.Contains(cmp.JobOrderId.Value)))
                    && !string.Equals(cmp.ResolutionStatus, "Resolved", StringComparison.OrdinalIgnoreCase));

                DateTime? lastVisit = custJobs.FirstOrDefault()?.CreatedAt;
                int daysSince = lastVisit.HasValue ? (int)Math.Floor((now - lastVisit.Value).TotalDays) : 999;
                bool hasOpenJob = custJobs.Any(j => j.Status is "In Queue" or "In Progress");
                bool hasUnconvertedInquiry = inquiries.Any(i => i.CustomerId == c.CustomerId && !i.ConvertedJobOrderId.HasValue && !string.Equals(i.Status, "Converted", StringComparison.OrdinalIgnoreCase));

                string segment = (avgRating.HasValue && avgRating.Value <= 3.0) || openComplaints > 0
                    ? "Low CSAT Recovery"
                    : !hasOpenJob && daysSince >= 90 && completedJobs.Count > 0
                        ? "90-Day Return Eligible"
                        : !hasOpenJob && daysSince >= 30 && completedJobs.Count > 0
                            ? "Due for Follow-Up"
                            : hasUnconvertedInquiry
                                ? "Unconverted Inquiry"
                                : completedJobs.Count >= 2
                                    ? "VIP Repeat"
                                    : "Active";

                var custVeh = vehicles.FirstOrDefault(v => v.CustomerId == c.CustomerId);
                string vehicleDisplay = custVeh != null ? $"{custVeh.PlateNumber} - {custVeh.Make} {custVeh.Model}" : (custJobs.FirstOrDefault()?.VehicleDisplay ?? "No vehicle on file");

                return new
                {
                    c.CustomerId,
                    c.FullName,
                    c.ContactNumber,
                    vehicleDisplay,
                    totalJobs = custJobs.Count,
                    completedVisits = completedJobs.Count,
                    lifetimeSpend = netSpend,
                    lastVisitUtc = lastVisit,
                    daysSinceLastVisit = lastVisit.HasValue ? daysSince : (int?)null,
                    avgRating,
                    openComplaints,
                    segment,
                    outreachCount = outreaches.Count(o => o.CustomerId == c.CustomerId)
                };
            })
            .OrderByDescending(x => x.segment == "Low CSAT Recovery")
            .ThenByDescending(x => x.segment == "90-Day Return Eligible")
            .ThenByDescending(x => x.daysSinceLastVisit ?? 0)
            .ToList();

            var unconvertedInquiries = inquiries
                .Where(i => !i.ConvertedJobOrderId.HasValue && !string.Equals(i.Status, "Converted", StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(i => i.CreatedAt)
                .ToList();

            var outreachView = outreaches.Select(o =>
            {
                var c = customers.FirstOrDefault(x => x.CustomerId == o.CustomerId);
                return new
                {
                    o.OutreachId,
                    o.CustomerId,
                    customerName = c?.FullName ?? $"Customer #{o.CustomerId}",
                    o.Segment,
                    o.Channel,
                    problem = string.IsNullOrWhiteSpace(o.Problem) ? o.Segment : o.Problem,
                    o.OfferOrNote,
                    o.Reason,
                    solution = string.IsNullOrWhiteSpace(o.Solution) ? o.OfferOrNote : o.Solution,
                    o.Outcome,
                    o.LinkedPromotionCode,
                    o.LinkedBusinessActionId,
                    o.ResponsibleStaff,
                    o.CreatedBy,
                    o.CreatedAtUtc
                };
            }).ToList();

            return Results.Ok(new
            {
                generatedAtUtc = now,
                counts = new
                {
                    dueOr90Day = customerRows.Count(r => r.segment is "90-Day Return Eligible" or "Due for Follow-Up"),
                    lowCsatRecovery = customerRows.Count(r => r.segment == "Low CSAT Recovery"),
                    vipRepeat = customerRows.Count(r => r.segment == "VIP Repeat"),
                    unconvertedInquiries = unconvertedInquiries.Count,
                    activePromotions = promotions.Count(p => p.IsActive && p.ValidToUtc >= now)
                },
                customers = customerRows,
                unconvertedInquiries,
                outreaches = outreachView,
                promotions
            });
        });

        crm.MapPost("/outreach", async (CreateRetentionOutreachRequest request, TenantCrmDbContext db, ClaimsPrincipal user) =>
        {
            if (db.IsLegacyPrototypeTenantA)
                return Results.BadRequest(new { error = "Retention outreach is not available on Plan A (Tenant A)." });

            if (request.CustomerId <= 0)
                return Results.BadRequest(new { error = "Select a valid customer." });
            if (string.IsNullOrWhiteSpace(request.Reason))
                return Results.BadRequest(new { error = "A documented reason is required for retention outreach." });

            var customer = await db.Customers.FindAsync(request.CustomerId);
            if (customer == null) return Results.NotFound(new { error = $"Customer #{request.CustomerId} not found." });

            string actor = user.FindFirstValue(ClaimTypes.Name) ?? user.FindFirstValue(ClaimTypes.NameIdentifier) ?? db.AuditActor;
            string seg = string.IsNullOrWhiteSpace(request.Segment) ? "Due for Follow-Up" : request.Segment.Trim();
            string problem = string.IsNullOrWhiteSpace(request.Problem) ? seg : request.Problem.Trim();
            string solution = string.IsNullOrWhiteSpace(request.Solution) ? (request.OfferOrNote?.Trim() ?? "") : request.Solution.Trim();
            string offerOrNote = string.IsNullOrWhiteSpace(request.OfferOrNote) ? solution : request.OfferOrNote.Trim();
            var outreach = new RetentionOutreach
            {
                CustomerId = request.CustomerId,
                Segment = seg,
                Channel = string.IsNullOrWhiteSpace(request.Channel) ? "Call" : request.Channel.Trim(),
                Problem = problem,
                OfferOrNote = offerOrNote,
                Reason = request.Reason.Trim(),
                Solution = solution,
                Outcome = string.IsNullOrWhiteSpace(request.Outcome) ? "Pending" : request.Outcome.Trim(),
                LinkedPromotionCode = string.IsNullOrWhiteSpace(request.LinkedPromotionCode) ? null : request.LinkedPromotionCode.Trim(),
                LinkedBusinessActionId = request.LinkedBusinessActionId,
                ResponsibleStaff = string.IsNullOrWhiteSpace(request.ResponsibleStaff) ? actor : request.ResponsibleStaff.Trim(),
                CreatedBy = actor,
                CreatedAtUtc = DateTime.UtcNow
            };

            db.RetentionOutreaches.Add(outreach);
            await db.SaveChangesAsync();

            db.AuditEntries.Add(new AuditEntry
            {
                OccurredAtUtc = DateTime.UtcNow,
                Actor = actor,
                EntityType = "RetentionOutreach",
                Action = "CreateOutreach",
                Changes = System.Text.Json.JsonSerializer.Serialize(new { outreach.OutreachId, outreach.CustomerId, outreach.Segment, outreach.Problem, outreach.Reason, outreach.Solution, outreach.CreatedBy, outreach.CreatedAtUtc })
            });
            await db.SaveChangesAsync();

            return Results.Created($"/crm/retentions/outreach/{outreach.OutreachId}", outreach);
        });

        crm.MapPut("/outreach/{id:int}", async (int id, UpdateRetentionOutreachRequest request, TenantCrmDbContext db, ClaimsPrincipal user) =>
        {
            if (db.IsLegacyPrototypeTenantA)
                return Results.BadRequest(new { error = "Retention outreach is not available on Plan A (Tenant A)." });

            var outreach = await db.RetentionOutreaches.FindAsync(id);
            if (outreach == null) return Results.NotFound(new { error = $"Retention outreach #{id} not found." });

            string actor = user.FindFirstValue(ClaimTypes.Name) ?? user.FindFirstValue(ClaimTypes.NameIdentifier) ?? db.AuditActor;
            if (!string.IsNullOrWhiteSpace(request.Outcome))
                outreach.Outcome = request.Outcome.Trim();
            if (!string.IsNullOrWhiteSpace(request.Solution))
            {
                outreach.Solution = request.Solution.Trim();
                outreach.OfferOrNote = outreach.Solution;
            }

            db.AuditEntries.Add(new AuditEntry
            {
                OccurredAtUtc = DateTime.UtcNow,
                Actor = actor,
                EntityType = "RetentionOutreach",
                Action = "UpdateOutreach",
                Changes = System.Text.Json.JsonSerializer.Serialize(new { outreach.OutreachId, outreach.Outcome, outreach.Solution })
            });
            await db.SaveChangesAsync();

            return Results.Ok(outreach);
        });

        crm.MapPost("/promotions", async (CreatePromotionRequest request, TenantCrmDbContext db, ClaimsPrincipal user) =>
        {
            if (db.IsLegacyPrototypeTenantA)
                return Results.BadRequest(new { error = "Promotions are not available on Plan A (Tenant A)." });

            if (!TenantPermissions.Has(user, "Staff.Manage"))
                return Results.Forbid();

            if (string.IsNullOrWhiteSpace(request.Code) || string.IsNullOrWhiteSpace(request.Name))
                return Results.BadRequest(new { error = "Promotion code and name are required." });
            if (request.DiscountValue <= 0)
                return Results.BadRequest(new { error = "Discount value must be greater than zero." });

            string normalizedCode = request.Code.Trim().ToUpperInvariant();
            if (await db.PromotionCampaigns.AnyAsync(p => p.Code == normalizedCode))
                return Results.Conflict(new { error = $"Promotion code '{normalizedCode}' already exists." });

            string actor = user.FindFirstValue(ClaimTypes.Name) ?? user.FindFirstValue(ClaimTypes.NameIdentifier) ?? db.AuditActor;
            var promo = new PromotionCampaign
            {
                Code = normalizedCode,
                Name = request.Name.Trim(),
                DiscountType = string.Equals(request.DiscountType, "FixedPeso", StringComparison.OrdinalIgnoreCase) ? "FixedPeso" : "Percent",
                DiscountValue = request.DiscountValue,
                Scope = string.IsNullOrWhiteSpace(request.Scope) ? "All" : request.Scope.Trim(),
                TargetReason = request.TargetReason?.Trim() ?? "Targeted BI promotion",
                ValidFromUtc = request.ValidFromUtc ?? DateTime.UtcNow,
                ValidToUtc = request.ValidToUtc ?? DateTime.UtcNow.AddDays(30),
                MaxUses = request.MaxUses > 0 ? request.MaxUses : null,
                IsActive = true,
                LinkedBusinessActionId = request.LinkedBusinessActionId,
                CreatedBy = actor,
                CreatedAtUtc = DateTime.UtcNow
            };

            db.PromotionCampaigns.Add(promo);
            await db.SaveChangesAsync();
            return Results.Created($"/crm/retentions/promotions/{promo.PromotionCampaignId}", promo);
        });
    }
}
