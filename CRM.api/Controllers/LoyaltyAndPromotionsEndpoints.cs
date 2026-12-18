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

        crm.MapGet("/summary", async (int? branchId, TenantCrmDbContext db, PlatformMasterDbContext master, ClaimsPrincipal user) =>
        {
            var now = DateTime.UtcNow;
            int? userBranchId = db.IsLegacyPrototypeTenantA
                ? null
                : (TenantPermissions.GetUserBranchId(user) ?? (branchId is > 0 ? branchId : null));

            var customers = await db.Customers.AsNoTracking()
                .Where(c => c.IsActive && (!userBranchId.HasValue || c.BranchId == userBranchId.Value))
                .ToListAsync();
            var branchCustomerIds = customers.Select(c => c.CustomerId).ToHashSet();
            var vehicles = await db.Vehicles.AsNoTracking()
                .Where(v => !userBranchId.HasValue || (v.CustomerId.HasValue && branchCustomerIds.Contains(v.CustomerId.Value)))
                .ToListAsync();
            var jobs = await db.JobOrders.AsNoTracking()
                .Where(j => !j.IsArchived && (!userBranchId.HasValue || j.BranchId == userBranchId.Value))
                .ToListAsync();
            var payments = await db.Payments.AsNoTracking()
                .Where(p => !p.IsVoided && (!userBranchId.HasValue || p.BranchId == userBranchId.Value))
                .ToListAsync();
            var refunds = await db.Refunds.AsNoTracking()
                .Where(r => !userBranchId.HasValue || r.BranchId == userBranchId.Value)
                .ToListAsync();
            var feedbacks = await db.Feedbacks.AsNoTracking()
                .Where(f => f.IsActive && (!userBranchId.HasValue || f.BranchId == userBranchId.Value))
                .ToListAsync();
            var complaints = await db.Complaints.AsNoTracking()
                .Where(c => c.IsActive && (!userBranchId.HasValue || c.BranchId == userBranchId.Value))
                .ToListAsync();
            var inquiries = await db.Inquiries.AsNoTracking()
                .Where(i => i.IsActive && (!userBranchId.HasValue || i.BranchId == userBranchId.Value))
                .ToListAsync();
            var outreaches = db.IsLegacyPrototypeTenantA
                ? new List<RetentionOutreach>()
                : await db.RetentionOutreaches.AsNoTracking()
                    .Where(o => !userBranchId.HasValue || o.BranchId == userBranchId.Value)
                    .OrderByDescending(o => o.OutreachId).ToListAsync();
            var promotions = db.IsLegacyPrototypeTenantA
                ? new List<PromotionCampaign>()
                : await db.PromotionCampaigns.AsNoTracking()
                    .Where(p => !userBranchId.HasValue || p.BranchId == null || p.BranchId == userBranchId.Value)
                    .OrderByDescending(p => p.PromotionCampaignId).ToListAsync();
            var loyaltyAccounts = db.IsLegacyPrototypeTenantA
                ? new List<LoyaltyAccount>()
                : await db.LoyaltyAccounts.AsNoTracking()
                    .Where(l => !userBranchId.HasValue || branchCustomerIds.Contains(l.CustomerId))
                    .ToListAsync();
            var loyaltyTransactions = db.IsLegacyPrototypeTenantA
                ? new List<LoyaltyTransaction>()
                : await db.LoyaltyTransactions.AsNoTracking()
                    .Where(t => !userBranchId.HasValue || t.BranchId == userBranchId.Value)
                    .OrderByDescending(t => t.CreatedAtUtc).Take(100).ToListAsync();
            var promotionRedemptions = db.IsLegacyPrototypeTenantA
                ? new List<PromotionRedemption>()
                : await db.PromotionRedemptions.AsNoTracking()
                    .Where(r => !userBranchId.HasValue || r.BranchId == userBranchId.Value)
                    .OrderByDescending(r => r.AppliedAtUtc).Take(100).ToListAsync();

            string currentTenantId = user.FindFirstValue("tenant_id") ?? "";
            var staffMembers = (await (from m in master.Memberships.AsNoTracking()
                                      join u in master.Users.AsNoTracking() on m.UserId equals u.Id
                                      where m.TenantId == currentTenantId
                                      select new { u.UserName, m.FirstName, m.LastName, m.Role }).ToListAsync())
                .Select(x => new { x.UserName, DisplayName = $"{x.FirstName} {x.LastName}".Trim(), x.Role })
                .ToList();
            var staffByUser = staffMembers
                .Where(x => !string.IsNullOrWhiteSpace(x.UserName) && !string.IsNullOrWhiteSpace(x.DisplayName))
                .GroupBy(x => x.UserName!, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.First().DisplayName!, StringComparer.OrdinalIgnoreCase);
            var branchByActor = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var sm in staffMembers)
            {
                string bCode = TenantPermissions.ExtractBranchCode(sm.Role) ?? "HQ";
                if (!string.IsNullOrWhiteSpace(sm.UserName)) branchByActor[sm.UserName] = bCode;
                if (!string.IsNullOrWhiteSpace(sm.DisplayName)) branchByActor[sm.DisplayName] = bCode;
            }
            string ResolveStaffName(string? raw)
            {
                if (string.IsNullOrWhiteSpace(raw)) return "—";
                return staffByUser.TryGetValue(raw.Trim(), out var fullName) && !string.IsNullOrWhiteSpace(fullName) ? fullName : raw.Trim();
            }
            string ResolveBranchCode(string? raw)
            {
                if (string.IsNullOrWhiteSpace(raw)) return "HQ";
                return branchByActor.TryGetValue(raw.Trim(), out var bc) ? bc : "HQ";
            }

            var branchCodeById = db.IsLegacyPrototypeTenantA
                ? new Dictionary<int, string>()
                : await db.Branches.AsNoTracking().ToDictionaryAsync(b => b.BranchId, b => b.BranchCode);
            string ResolveRecordBranchCode(int? branchId, string? fallbackActor)
            {
                if (branchId.HasValue && branchCodeById.TryGetValue(branchId.Value, out var code))
                    return code;
                if (branchId.HasValue)
                    return $"BR-{branchId.Value}";
                return string.IsNullOrWhiteSpace(fallbackActor) ? "ALL" : ResolveBranchCode(fallbackActor);
            }

            var promoRejectAudits = db.IsLegacyPrototypeTenantA
                ? new List<AuditEntry>()
                : await db.AuditEntries.AsNoTracking()
                    .Where(a => a.EntityType == "PromotionCampaign" && a.Action == "Rejected")
                    .OrderByDescending(a => a.AuditEntryId)
                    .ToListAsync();
            var rejectionByPromoId = new Dictionary<int, string>();
            foreach (var aud in promoRejectAudits)
            {
                try
                {
                    var j = System.Text.Json.Nodes.JsonNode.Parse(aud.Changes);
                    int pid = j?["promotionCampaignId"]?.GetValue<int>() ?? 0;
                    string rsn = j?["reason"]?.ToString() ?? "";
                    if (pid > 0 && !string.IsNullOrWhiteSpace(rsn) && !rejectionByPromoId.ContainsKey(pid))
                        rejectionByPromoId[pid] = rsn;
                }
                catch { }
            }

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
                        : completedJobs.Count >= 2 && daysSince < 90
                            ? "VIP Repeat"
                            : !hasOpenJob && daysSince >= 30 && completedJobs.Count > 0
                                ? "Due for Follow-Up"
                                : hasUnconvertedInquiry
                                    ? "Unconverted Inquiry"
                                    : "Active";

                var custVeh = vehicles.FirstOrDefault(v => v.CustomerId == c.CustomerId);
                string vehicleDisplay = custVeh != null ? $"{custVeh.PlateNumber} - {custVeh.Make} {custVeh.Model}" : (custJobs.FirstOrDefault()?.VehicleDisplay ?? "No vehicle on file");
                var loyalty = loyaltyAccounts.FirstOrDefault(l => l.CustomerId == c.CustomerId);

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
                    outreachCount = outreaches.Count(o => o.CustomerId == c.CustomerId),
                    loyaltyTier = loyalty?.Tier ?? "Bronze",
                    loyaltyPoints = loyalty?.PointsBalance ?? 0,
                    lifetimePoints = loyalty?.LifetimePoints ?? 0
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
                    o.BranchId,
                    branchCode = ResolveRecordBranchCode(o.BranchId, o.CreatedBy),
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
                promotions = promotions.Select(p => new
                {
                    p.PromotionCampaignId,
                    p.Code,
                    p.Name,
                    p.DiscountType,
                    p.DiscountValue,
                    p.Scope,
                    p.TargetReason,
                    p.ValidFromUtc,
                    p.ValidToUtc,
                    p.MaxUses,
                    p.TimesUsed,
                    p.IsActive,
                    p.LinkedBusinessActionId,
                    p.BranchId,
                    createdBy = ResolveStaffName(p.CreatedBy),
                    branchCode = p.BranchId.HasValue ? ResolveRecordBranchCode(p.BranchId, p.CreatedBy) : "ALL",
                    rejectionReason = p.IsActive ? null : rejectionByPromoId.GetValueOrDefault(p.PromotionCampaignId),
                    p.CreatedAtUtc
                }),
                loyaltyAccounts = loyaltyAccounts.Select(l => new
                {
                    l.LoyaltyAccountId,
                    l.CustomerId,
                    customerName = customers.FirstOrDefault(c => c.CustomerId == l.CustomerId)?.FullName ?? $"Customer #{l.CustomerId}",
                    l.PointsBalance,
                    l.LifetimePoints,
                    l.Tier,
                    l.UpdatedAtUtc
                }),
                loyaltyTransactions,
                promotionRedemptions = promotionRedemptions.Select(r =>
                {
                    var promo = promotions.FirstOrDefault(p => p.PromotionCampaignId == r.PromotionCampaignId);
                    var cust = customers.FirstOrDefault(c => c.CustomerId == r.CustomerId);
                    return new
                    {
                        r.RedemptionId,
                        r.PromotionCampaignId,
                        promoCode = promo?.Code ?? $"PROMO-{r.PromotionCampaignId}",
                        promoName = promo?.Name ?? "Promotion",
                        r.CustomerId,
                        customerName = cust?.FullName ?? $"Customer #{r.CustomerId}",
                        r.JobOrderId,
                        jobReference = RecordReference.JobOrder(r.JobOrderId),
                        r.BranchId,
                        branchCode = ResolveRecordBranchCode(r.BranchId, r.AppliedBy),
                        r.DiscountAmount,
                        r.AppliedBy,
                        r.AppliedAtUtc
                    };
                })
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
            int? resolvedPromoId = null;
            string? promoCode = string.IsNullOrWhiteSpace(request.LinkedPromotionCode) ? null : request.LinkedPromotionCode.Trim().ToUpperInvariant();
            if (!string.IsNullOrWhiteSpace(promoCode))
            {
                resolvedPromoId = await db.PromotionCampaigns.AsNoTracking()
                    .Where(p => p.Code == promoCode)
                    .Select(p => (int?)p.PromotionCampaignId)
                    .FirstOrDefaultAsync();
            }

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
                LinkedPromotionCode = promoCode,
                PromotionCampaignId = resolvedPromoId,
                LinkedBusinessActionId = request.LinkedBusinessActionId,
                BranchId = TenantPermissions.ResolveOriginBranchId(user, requestedBranchId: request.BranchId),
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

        crm.MapGet("/retention-trend", async (int? days, TenantCrmDbContext db) =>
        {
            var now = DateTime.UtcNow;
            int span = days is > 0 and <= 3650 ? days.Value : 180;
            var startUtc = now.AddDays(-span);

            var jobs = await db.JobOrders.AsNoTracking()
                .Where(j => !j.IsArchived && j.CustomerId.HasValue && (j.Status == "Completed" || j.Status == "Released"))
                .Select(j => new { CustomerId = j.CustomerId!.Value, j.CreatedAt })
                .ToListAsync();

            var feedbacks = await db.Feedbacks.AsNoTracking()
                .Where(f => f.IsActive && f.CreatedAt >= startUtc && f.CreatedAt <= now)
                .Select(f => f.RatingScore)
                .ToListAsync();

            var completedByCustomer = jobs
                .GroupBy(j => j.CustomerId)
                .ToDictionary(g => g.Key, g => g.Select(x => x.CreatedAt).OrderBy(d => d).ToList());

            (int Eligible, int Returned, double Pct) ComputeWindow(DateTime windowEnd)
            {
                DateTime cutoff = windowEnd.AddDays(-90);
                int eligible = 0, returned = 0;
                foreach (var visits in completedByCustomer.Values)
                {
                    var prior = visits.Where(d => d <= windowEnd).ToList();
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
                return (eligible, returned, pct);
            }

            var buckets = new List<(string Label, DateTime End)>();
            var cursor = new DateTime(startUtc.Year, startUtc.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            var endMonth = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            while (cursor <= endMonth)
            {
                var next = cursor.AddMonths(1);
                buckets.Add((cursor.ToString("MMM yyyy"), next > now ? now : next.AddSeconds(-1)));
                cursor = next;
            }

            var overall = ComputeWindow(now);
            double csatPct = feedbacks.Count > 0
                ? Math.Round((double)feedbacks.Count(r => r >= 4) / feedbacks.Count * 100.0, 1)
                : 0.0;

            return Results.Ok(new
            {
                kpis = new
                {
                    retentionRatePct = overall.Pct,
                    retentionEligible = overall.Eligible,
                    retentionReturned = overall.Returned,
                    csatScorePct = csatPct
                },
                graphs = new
                {
                    retentionTrend = buckets.Select(b =>
                    {
                        var r = ComputeWindow(b.End);
                        return new { label = b.Label, retentionRatePct = r.Pct };
                    }).ToList()
                }
            });
        });

        crm.MapPost("/promotions", async (CreatePromotionRequest request, TenantCrmDbContext db, ClaimsPrincipal user) =>
        {
            if (db.IsLegacyPrototypeTenantA)
                return Results.BadRequest(new { error = "Promotions are not available on Plan A (Tenant A)." });

            if (!TenantPermissions.Has(user, "Staff.Manage") && !TenantPermissions.Has(user, "Customers.Manage"))
                return Results.Forbid();

            if (string.IsNullOrWhiteSpace(request.Code) || string.IsNullOrWhiteSpace(request.Name))
                return Results.BadRequest(new { error = "Promotion code and name are required." });
            if (request.DiscountValue <= 0)
                return Results.BadRequest(new { error = "Discount value must be greater than zero." });

            string normalizedCode = request.Code.Trim().ToUpperInvariant();
            if (await db.PromotionCampaigns.AnyAsync(p => p.Code == normalizedCode))
                return Results.Conflict(new { error = $"Promotion code '{normalizedCode}' already exists." });

            bool isOwnerApprover = TenantPermissions.Has(user, "Staff.Manage");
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
                IsActive = isOwnerApprover,
                LinkedBusinessActionId = request.LinkedBusinessActionId,
                BranchId = isOwnerApprover ? (request.BranchId is > 0 ? request.BranchId.Value : (int?)null) : TenantPermissions.GetUserBranchId(user),
                CreatedBy = actor,
                CreatedAtUtc = DateTime.UtcNow
            };

            db.PromotionCampaigns.Add(promo);
            await db.SaveChangesAsync();
            return Results.Created($"/crm/retentions/promotions/{promo.PromotionCampaignId}", promo);
        });

        crm.MapPut("/promotions/{id:int}/toggle", async (int id, TenantCrmDbContext db, ClaimsPrincipal user) =>
        {
            if (db.IsLegacyPrototypeTenantA)
                return Results.BadRequest(new { error = "Promotions are not available on Plan A (Tenant A)." });
            if (!TenantPermissions.Has(user, "Staff.Manage"))
                return Results.Forbid();

            var promo = await db.PromotionCampaigns.FindAsync(id);
            if (promo == null) return Results.NotFound(new { error = $"Promotion #{id} not found." });

            promo.IsActive = !promo.IsActive;
            await db.SaveChangesAsync();
            return Results.Ok(promo);
        });

        crm.MapPost("/promotions/{id:int}/reject", async (int id, RejectPromotionRequest request, TenantCrmDbContext db, ClaimsPrincipal user) =>
        {
            if (db.IsLegacyPrototypeTenantA)
                return Results.BadRequest(new { error = "Promotions are not available on Plan A (Tenant A)." });
            if (!TenantPermissions.Has(user, "Staff.Manage"))
                return Results.Forbid();
            if (string.IsNullOrWhiteSpace(request.Reason))
                return Results.BadRequest(new { error = "A rejection reason is required." });

            var promo = await db.PromotionCampaigns.FindAsync(id);
            if (promo == null) return Results.NotFound(new { error = $"Promotion #{id} not found." });

            promo.IsActive = false;
            string actor = user.FindFirstValue(ClaimTypes.Name) ?? user.FindFirstValue(ClaimTypes.NameIdentifier) ?? db.AuditActor;
            db.AuditEntries.Add(new AuditEntry
            {
                Actor = actor,
                EntityType = "PromotionCampaign",
                Action = "Rejected",
                Changes = System.Text.Json.JsonSerializer.Serialize(new
                {
                    promotionCampaignId = promo.PromotionCampaignId,
                    code = promo.Code,
                    reason = request.Reason.Trim(),
                    rejectedBy = actor
                }),
                OccurredAtUtc = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
            return Results.Ok(promo);
        });

        crm.MapGet("/loyalty/{customerId:int}", async (int customerId, TenantCrmDbContext db) =>
        {
            if (db.IsLegacyPrototypeTenantA)
                return Results.Ok(new { customerId, pointsBalance = 0, lifetimePoints = 0, tier = "Bronze", transactions = Array.Empty<object>(), redemptions = Array.Empty<object>() });

            var acct = await db.LoyaltyAccounts.AsNoTracking().FirstOrDefaultAsync(l => l.CustomerId == customerId);
            var txns = acct == null
                ? new List<LoyaltyTransaction>()
                : await db.LoyaltyTransactions.AsNoTracking().Where(t => t.LoyaltyAccountId == acct.LoyaltyAccountId).OrderByDescending(t => t.CreatedAtUtc).Take(50).ToListAsync();
            var redemptions = await db.PromotionRedemptions.AsNoTracking().Where(r => r.CustomerId == customerId).OrderByDescending(r => r.AppliedAtUtc).Take(50).ToListAsync();

            return Results.Ok(new
            {
                customerId,
                pointsBalance = acct?.PointsBalance ?? 0,
                lifetimePoints = acct?.LifetimePoints ?? 0,
                tier = acct?.Tier ?? "Bronze",
                transactions = txns,
                redemptions
            });
        });

        crm.MapPost("/loyalty/adjust", async (LoyaltyAdjustRequest request, TenantCrmDbContext db, ClaimsPrincipal user) =>
        {
            if (db.IsLegacyPrototypeTenantA)
                return Results.BadRequest(new { error = "Loyalty points management is not available on Plan A (Tenant A)." });
            if (!TenantPermissions.Has(user, "Staff.Manage"))
                return Results.Forbid();
            if (request.CustomerId <= 0 || request.PointsDelta == 0)
                return Results.BadRequest(new { error = "Valid CustomerId and non-zero PointsDelta are required." });
            if (string.IsNullOrWhiteSpace(request.Reason))
                return Results.BadRequest(new { error = "Reason is required for loyalty point adjustment." });

            var customer = await db.Customers.FindAsync(request.CustomerId);
            if (customer == null) return Results.NotFound(new { error = $"Customer #{request.CustomerId} not found." });

            var acct = await db.LoyaltyAccounts.FirstOrDefaultAsync(l => l.CustomerId == request.CustomerId);
            if (acct == null)
            {
                acct = new LoyaltyAccount { CustomerId = request.CustomerId, PointsBalance = 0, LifetimePoints = 0, Tier = "Bronze", UpdatedAtUtc = DateTime.UtcNow };
                db.LoyaltyAccounts.Add(acct);
                await db.SaveChangesAsync();
            }

            if (acct.PointsBalance + request.PointsDelta < 0)
                return Results.Conflict(new { error = $"Insufficient loyalty points. Current balance: {acct.PointsBalance}." });

            acct.PointsBalance += request.PointsDelta;
            if (request.PointsDelta > 0) acct.LifetimePoints += request.PointsDelta;
            acct.Tier = LoyaltyAccount.ComputeTier(acct.LifetimePoints);
            acct.UpdatedAtUtc = DateTime.UtcNow;

            string actor = user.FindFirstValue(ClaimTypes.Name) ?? user.FindFirstValue(ClaimTypes.NameIdentifier) ?? db.AuditActor;
            db.LoyaltyTransactions.Add(new LoyaltyTransaction
            {
                LoyaltyAccountId = acct.LoyaltyAccountId,
                TransactionType = request.PointsDelta > 0 ? "Bonus" : "Adjust",
                PointsDelta = request.PointsDelta,
                Reason = request.Reason.Trim(),
                BranchId = TenantPermissions.ResolveOriginBranchId(user),
                CreatedBy = actor,
                CreatedAtUtc = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
            return Results.Ok(acct);
        });

        crm.MapPost("/loyalty/redeem", async (LoyaltyRedeemRequest request, TenantCrmDbContext db, ClaimsPrincipal user) =>
        {
            if (db.IsLegacyPrototypeTenantA)
                return Results.BadRequest(new { error = "Loyalty redemption is not available on Plan A (Tenant A)." });
            if (request.CustomerId <= 0 || request.PointsToRedeem <= 0)
                return Results.BadRequest(new { error = "CustomerId and positive PointsToRedeem are required." });

            var acct = await db.LoyaltyAccounts.FirstOrDefaultAsync(l => l.CustomerId == request.CustomerId);
            if (acct == null || acct.PointsBalance < request.PointsToRedeem)
                return Results.Conflict(new { error = $"Insufficient loyalty points. Current balance: {acct?.PointsBalance ?? 0}." });

            acct.PointsBalance -= request.PointsToRedeem;
            acct.UpdatedAtUtc = DateTime.UtcNow;
            string actor = user.FindFirstValue(ClaimTypes.Name) ?? user.FindFirstValue(ClaimTypes.NameIdentifier) ?? db.AuditActor;
            int? jobBranchId = request.JobOrderId is > 0
                ? await db.JobOrders.AsNoTracking().Where(j => j.JobOrderId == request.JobOrderId.Value).Select(j => j.BranchId).FirstOrDefaultAsync()
                : null;
            db.LoyaltyTransactions.Add(new LoyaltyTransaction
            {
                LoyaltyAccountId = acct.LoyaltyAccountId,
                JobOrderId = request.JobOrderId,
                TransactionType = "Redeem",
                PointsDelta = -request.PointsToRedeem,
                Reason = string.IsNullOrWhiteSpace(request.Reason) ? "Redeemed loyalty points" : request.Reason.Trim(),
                BranchId = TenantPermissions.ResolveOriginBranchId(user, parentBranchId: jobBranchId),
                CreatedBy = actor,
                CreatedAtUtc = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
            return Results.Ok(new { acct.LoyaltyAccountId, acct.CustomerId, acct.PointsBalance, acct.Tier, redeemedPoints = request.PointsToRedeem });
        });

        crm.MapPost("/promotions/apply", async (ApplyPromotionRequest request, TenantCrmDbContext db, ClaimsPrincipal user) =>
        {
            if (db.IsLegacyPrototypeTenantA)
                return Results.BadRequest(new { error = "Promotions are not available on Plan A (Tenant A)." });
            if (string.IsNullOrWhiteSpace(request.Code) || request.JobOrderId <= 0)
                return Results.BadRequest(new { error = "Promotion code and valid JobOrderId are required." });

            string code = request.Code.Trim().ToUpperInvariant();
            var now = DateTime.UtcNow;
            var promo = await db.PromotionCampaigns.FirstOrDefaultAsync(p => p.Code == code);
            if (promo == null || !promo.IsActive || promo.ValidFromUtc > now || promo.ValidToUtc < now)
                return Results.BadRequest(new { error = $"Promotion code '{code}' is invalid or expired." });
            if (promo.MaxUses.HasValue && promo.TimesUsed >= promo.MaxUses.Value)
                return Results.Conflict(new { error = $"Promotion code '{code}' has reached its maximum usage limit." });

            var job = await db.JobOrders.FirstOrDefaultAsync(j => j.JobOrderId == request.JobOrderId);
            if (job == null) return Results.NotFound(new { error = $"Job Order #{request.JobOrderId} not found." });
            if (string.Equals(job.Status, "Cancelled", StringComparison.OrdinalIgnoreCase))
                return Results.Conflict(new { error = "Cannot apply a promotion to a cancelled Job Order." });
            if (!job.CustomerId.HasValue)
                return Results.BadRequest(new { error = "Job Order must be linked to a customer." });
            if (await db.PromotionRedemptions.AnyAsync(r => r.JobOrderId == job.JobOrderId && r.PromotionCampaignId == promo.PromotionCampaignId))
                return Results.Conflict(new { error = $"Promotion code '{code}' has already been applied to Job Order #{job.JobOrderId}." });

            decimal baseTotal = job.TotalEstimatedCost ?? 0m;
            decimal discount = promo.DiscountType == "FixedPeso"
                ? Math.Min(baseTotal, promo.DiscountValue)
                : Math.Round(baseTotal * (promo.DiscountValue / 100m), 2);

            promo.TimesUsed++;
            string actor = user.FindFirstValue(ClaimTypes.Name) ?? user.FindFirstValue(ClaimTypes.NameIdentifier) ?? db.AuditActor;
            var redemption = new PromotionRedemption
            {
                PromotionCampaignId = promo.PromotionCampaignId,
                JobOrderId = job.JobOrderId,
                CustomerId = job.CustomerId.Value,
                DiscountAmount = discount,
                BranchId = TenantPermissions.ResolveOriginBranchId(user, parentBranchId: job.BranchId),
                AppliedBy = actor,
                AppliedAtUtc = now
            };
            db.PromotionRedemptions.Add(redemption);
            await db.SaveChangesAsync();
            return Results.Ok(redemption);
        });
    }
}
