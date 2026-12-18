#nullable enable
using System.Security.Claims;
using crm.domain.entities;
using CRM.infrastructure.data;
using CRM.infrastructure.services;
using Microsoft.EntityFrameworkCore;

namespace CRM.api;

public static class BiAnalyticsEndpoints
{
    public static void MapBiAnalyticsEndpoints(this WebApplication app)
    {
        var crm = app.MapGroup("/crm/bi").RequireAuthorization("TenantOperations");

        crm.MapGet("/dashboard", async (
            int? days,
            DateTime? fromUtc,
            DateTime? toUtc,
            int? branchId,
            int? tzOffsetMinutes,
            TenantCrmDbContext db,
            PlatformMasterDbContext master,
            ClaimsPrincipal user) =>
        {
            string tenantId = user.FindFirstValue("tenant_id") ?? "";
            var tenant = await master.Tenants.AsNoTracking().FirstOrDefaultAsync(t => t.TenantId == tenantId);
            string tenantDisplayName = tenant?.DisplayName ?? "RevCare Auto Hub";
            int? effectiveBranchId = TenantPermissions.GetUserBranchId(user) ?? (branchId is > 0 ? branchId : null);
            int offsetMinutes = Math.Clamp(tzOffsetMinutes ?? 0, -720, 840);

            var now = DateTime.UtcNow;
            DateTime endUtc = toUtc?.ToUniversalTime() ?? now;
            DateTime startUtc;
            bool isAllTime = days == 0 && !fromUtc.HasValue;
            if (fromUtc.HasValue)
            {
                startUtc = fromUtc.Value.ToUniversalTime();
            }
            else if (isAllTime)
            {
                startUtc = now.AddYears(-5);
            }
            else
            {
                int lookback = Math.Clamp(days ?? 30, 1, 3650);
                startUtc = endUtc.AddDays(-lookback);
            }
            if (endUtc <= startUtc) endUtc = startUtc.AddDays(1);

            double spanDays = (endUtc - startUtc).TotalDays;
            string granularity = spanDays <= 35 ? "Daily" : spanDays <= 105 ? "Weekly" : "Monthly";

            var customers = await db.Customers.AsNoTracking().Where(c => c.IsActive).ToListAsync();
            var jobs = await db.JobOrders.AsNoTracking().Where(j => !j.IsArchived).ToListAsync();
            var tasks = await db.JobTasks.AsNoTracking().Where(t => !t.IsArchived).ToListAsync();
            var payments = await db.Payments.AsNoTracking().Where(p => !p.IsVoided).ToListAsync();
            var refunds = await db.Refunds.AsNoTracking().ToListAsync();
            var inquiries = await db.Inquiries.AsNoTracking().Where(i => i.IsActive).ToListAsync();
            var estimates = await db.Estimates.AsNoTracking().ToListAsync();
            var complaints = await db.Complaints.AsNoTracking().Where(c => c.IsActive).ToListAsync();
            var feedbacks = await db.Feedbacks.AsNoTracking().Where(f => f.IsActive).ToListAsync();

            if (effectiveBranchId.HasValue)
            {
                int bid = effectiveBranchId.Value;
                jobs = jobs.Where(j => j.BranchId == bid).ToList();
                var branchJobIds = jobs.Select(j => j.JobOrderId).ToHashSet();
                var branchCustIds = jobs.Where(j => j.CustomerId.HasValue).Select(j => j.CustomerId!.Value).ToHashSet();
                tasks = tasks.Where(t => branchJobIds.Contains(t.JobOrderId)).ToList();
                payments = payments.Where(p => p.BranchId == bid || branchJobIds.Contains(p.JobOrderId)).ToList();
                refunds = refunds.Where(r => branchJobIds.Contains(r.JobOrderId)).ToList();
                complaints = complaints.Where(c => !c.JobOrderId.HasValue || branchJobIds.Contains(c.JobOrderId.Value)).ToList();
                feedbacks = feedbacks.Where(f => branchJobIds.Contains(f.JobOrderId)).ToList();
                inquiries = inquiries.Where(i =>
                    (i.ConvertedJobOrderId.HasValue && branchJobIds.Contains(i.ConvertedJobOrderId.Value)) ||
                    (i.CustomerId.HasValue && branchCustIds.Contains(i.CustomerId.Value))).ToList();
                customers = customers.Where(c => branchCustIds.Contains(c.CustomerId)).ToList();
            }

            var jobById = jobs.ToDictionary(j => j.JobOrderId);

            // Range-filtered subsets
            var rangePayments = payments.Where(p => p.CreatedAt >= startUtc && p.CreatedAt <= endUtc).ToList();
            var rangeRefunds = refunds.Where(r => r.RefundDateUtc >= startUtc && r.RefundDateUtc <= endUtc).ToList();
            var rangeInquiries = inquiries.Where(i => i.CreatedAt >= startUtc && i.CreatedAt <= endUtc).ToList();
            var rangeComplaints = complaints.Where(c => c.CreatedAt >= startUtc && c.CreatedAt <= endUtc).ToList();
            var rangeFeedbacks = feedbacks.Where(f => f.CreatedAt >= startUtc && f.CreatedAt <= endUtc).ToList();
            var rangeJobs = jobs.Where(j => j.CreatedAt >= startUtc && j.CreatedAt <= endUtc).ToList();
            var rangeJobIds = rangeJobs.Select(j => j.JobOrderId).ToHashSet();
            var rangeTasks = tasks.Where(t => rangeJobIds.Contains(t.JobOrderId) && t.Status != "Cancelled" && t.Status != "Withdrawn").ToList();

            // 1. Net Collections & Growth vs previous equal window
            decimal grossRange = rangePayments.Sum(p => p.AmountPaid);
            decimal refundedRange = rangeRefunds.Sum(r => r.Amount);
            decimal netCollections = Math.Max(0m, grossRange - refundedRange);

            DateTime prevStart = startUtc.AddDays(-spanDays);
            decimal prevNet = Math.Max(0m,
                payments.Where(p => p.CreatedAt >= prevStart && p.CreatedAt < startUtc).Sum(p => p.AmountPaid)
                - refunds.Where(r => r.RefundDateUtc >= prevStart && r.RefundDateUtc < startUtc).Sum(r => r.Amount));
            double revenueGrowthPct = prevNet > 0m ? Math.Round((double)((netCollections - prevNet) / prevNet) * 100.0, 1) : 0.0;

            // Build time buckets for Graph 1 (Revenue Trend) & Graph 2 (Customer Retention Rate)
            var buckets = BuildTimeBuckets(startUtc, endUtc, granularity, isAllTime, jobs, offsetMinutes);

            var revenuePoints = buckets.Select(b =>
            {
                decimal g = rangePayments.Where(p => p.CreatedAt >= b.Start && p.CreatedAt < b.End).Sum(p => p.AmountPaid);
                decimal rf = rangeRefunds.Where(r => r.RefundDateUtc >= b.Start && r.RefundDateUtc < b.End).Sum(r => r.Amount);
                return new
                {
                    b.Label,
                    startUtc = b.Start,
                    endUtc = b.End,
                    grossPaid = g,
                    refunded = rf,
                    netRevenue = Math.Max(0m, g - rf)
                };
            }).ToList();

            // 2. Customer Retention Rate (percentage of eligible customers returning within 90 days)
            var completedByCustomer = jobs
                .Where(j => j.CustomerId.HasValue && j.Status is "Completed" or "Released")
                .GroupBy(j => j.CustomerId!.Value)
                .ToDictionary(g => g.Key, g => g.Select(j => j.CreatedAt).OrderBy(d => d).ToList());

            (int Eligible, int Returned, double Pct) ComputeRetentionWindow(DateTime windowEnd)
            {
                DateTime eligibilityCutoff = windowEnd.AddDays(-90);
                int eligible = 0;
                int returned = 0;
                foreach (var kv in completedByCustomer)
                {
                    var visits = kv.Value;
                    // Customer had at least one visit up to windowEnd and prior to windowEnd (or >=2 visits within 90d of each other up to windowEnd)
                    var priorVisits = visits.Where(d => d <= windowEnd).ToList();
                    if (priorVisits.Count == 0) continue;

                    bool hasRepeatWithin90 = false;
                    for (int i = 1; i < priorVisits.Count; i++)
                    {
                        if ((priorVisits[i] - priorVisits[i - 1]).TotalDays <= 90.0)
                        {
                            hasRepeatWithin90 = true;
                            break;
                        }
                    }

                    if (priorVisits[0] <= eligibilityCutoff || priorVisits.Count >= 2)
                    {
                        eligible++;
                        if (hasRepeatWithin90) returned++;
                    }
                }
                double pct = eligible > 0 ? Math.Round((double)returned / eligible * 100.0, 1) : 0.0;
                return (eligible, returned, pct);
            }

            var overallRetention = ComputeRetentionWindow(endUtc);
            var retentionPoints = buckets.Select(b =>
            {
                var r = ComputeRetentionWindow(b.End);
                return new
                {
                    b.Label,
                    startUtc = b.Start,
                    endUtc = b.End,
                    eligibleCount = r.Eligible,
                    returnedCount = r.Returned,
                    retentionRatePct = r.Pct
                };
            }).ToList();

            // 3. Service Demand Analysis (Most Availed Services)
            var serviceDemand = rangeTasks
                .GroupBy(t => string.IsNullOrWhiteSpace(t.ServiceNameSnapshot) ? t.ServiceId : t.ServiceNameSnapshot!)
                .Select(g => new
                {
                    serviceName = g.Key,
                    category = MechanicEligibilityService.ClassifyServiceName(g.Key) == WorkshopJobCategory.Detailing ? "Detailing" : "Mechanical",
                    count = g.Count(),
                    completedCount = g.Count(t => t.Status is "Done" or "Completed"),
                    revenue = g.Sum(t => t.AgreedPrice ?? 0m)
                })
                .OrderByDescending(x => x.count)
                .ThenByDescending(x => x.revenue)
                .Take(8)
                .ToList();

            // 4. Inquiry-to-Job Order Conversion Funnel (strictly linked inquiries, zero inflation!)
            var estimatesByInquiry = estimates
                .Where(e => e.InquiryId.HasValue)
                .GroupBy(e => e.InquiryId!.Value)
                .ToDictionary(g => g.Key, g => g.ToList());

            int totalInq = rangeInquiries.Count;
            int estPrepared = 0;
            int custApproved = 0;
            int convertedInq = 0;

            foreach (var inq in rangeInquiries)
            {
                bool isConverted = inq.ConvertedJobOrderId.HasValue || string.Equals(inq.Status, "Converted", StringComparison.OrdinalIgnoreCase);
                estimatesByInquiry.TryGetValue(inq.InquiryId, out var linkedEsts);
                bool hasLinkedEst = (linkedEsts != null && linkedEsts.Count > 0)
                    || (inq.ConvertedJobOrderId.HasValue && jobById.TryGetValue(inq.ConvertedJobOrderId.Value, out var cj) && cj.ApprovedEstimateId.HasValue);
                bool isApproved = (linkedEsts != null && linkedEsts.Any(e => e.Status is "Approved" or "Converted")) || isConverted;

                if (hasLinkedEst || isConverted) estPrepared++;
                if (isApproved) custApproved++;
                if (isConverted) convertedInq++;
            }

            double conversionRatePct = totalInq > 0 ? Math.Round((double)convertedInq / totalInq * 100.0, 1) : 0.0;
            var funnelByPlatform = rangeInquiries
                .GroupBy(i => string.IsNullOrWhiteSpace(i.InquiryPlatform) ? "Walk-in" : i.InquiryPlatform)
                .Select(g => new
                {
                    platform = g.Key,
                    total = g.Count(),
                    converted = g.Count(i => i.ConvertedJobOrderId.HasValue || string.Equals(i.Status, "Converted", StringComparison.OrdinalIgnoreCase))
                })
                .OrderByDescending(x => x.total)
                .ToList();

            // 5. Customer Complaint Analysis (by Category)
            var complaintAnalysis = rangeComplaints
                .GroupBy(c => string.IsNullOrWhiteSpace(c.ComplaintType) ? "Other" : c.ComplaintType.Trim())
                .Select(g => new
                {
                    category = g.Key,
                    count = g.Count(),
                    openCount = g.Count(c => !string.Equals(c.ResolutionStatus, "Resolved", StringComparison.OrdinalIgnoreCase)),
                    resolvedCount = g.Count(c => string.Equals(c.ResolutionStatus, "Resolved", StringComparison.OrdinalIgnoreCase)),
                    resolutionRatePct = g.Any()
                        ? Math.Round((double)g.Count(c => string.Equals(c.ResolutionStatus, "Resolved", StringComparison.OrdinalIgnoreCase)) / g.Count() * 100.0, 1)
                        : 0.0
                })
                .OrderByDescending(x => x.count)
                .ToList();

            int openComplaintsCount = complaints.Count(c => !string.Equals(c.ResolutionStatus, "Resolved", StringComparison.OrdinalIgnoreCase));
            int urgentComplaintsCount = complaints.Count(c => !string.Equals(c.ResolutionStatus, "Resolved", StringComparison.OrdinalIgnoreCase) && c.IsUrgent);
            string topComplaintCategory = complaintAnalysis.FirstOrDefault()?.category
                ?? complaints.Where(c => !string.Equals(c.ResolutionStatus, "Resolved", StringComparison.OrdinalIgnoreCase))
                    .GroupBy(c => string.IsNullOrWhiteSpace(c.ComplaintType) ? "Other" : c.ComplaintType.Trim())
                    .OrderByDescending(g => g.Count())
                    .Select(g => g.Key)
                    .FirstOrDefault()
                ?? "None";

            // 6. Customer Satisfaction Analysis (CSAT Distribution)
            int totalRatings = rangeFeedbacks.Count;
            int satisfiedRatings = rangeFeedbacks.Count(f => f.RatingScore >= 4);
            double csatScore = totalRatings > 0 ? Math.Round((double)satisfiedRatings / totalRatings * 100.0, 1) : 0.0;

            // Prior-window comparison deltas (percentage points) + Workshop Job Throughput
            DateTime prevStartUtc = startUtc.AddDays(-spanDays);
            double retentionDeltaPp = 0.0;
            double conversionDeltaPp = 0.0;
            double csatDeltaPp = 0.0;
            if (!isAllTime)
            {
                var prevRet = ComputeRetentionWindow(startUtc);
                if (prevRet.Eligible > 0)
                    retentionDeltaPp = Math.Round(overallRetention.Pct - prevRet.Pct, 1);

                var prevInqs = inquiries.Where(i => i.CreatedAt >= prevStartUtc && i.CreatedAt < startUtc).ToList();
                if (prevInqs.Count > 0)
                {
                    int prevConv = prevInqs.Count(i => i.ConvertedJobOrderId.HasValue || string.Equals(i.Status, "Converted", StringComparison.OrdinalIgnoreCase));
                    double prevConvPct = Math.Round((double)prevConv / prevInqs.Count * 100.0, 1);
                    conversionDeltaPp = Math.Round(conversionRatePct - prevConvPct, 1);
                }

                var prevFbs = feedbacks.Where(f => f.CreatedAt >= prevStartUtc && f.CreatedAt < startUtc).ToList();
                if (prevFbs.Count > 0)
                {
                    double prevCsat = Math.Round((double)prevFbs.Count(f => f.RatingScore >= 4) / prevFbs.Count * 100.0, 1);
                    csatDeltaPp = Math.Round(csatScore - prevCsat, 1);
                }
            }

            int totalJobsInRange = rangeJobs.Count;
            int completedJobsInRange = rangeJobs.Count(j => j.Status is "Completed" or "Released");
            double jobThroughputPct = totalJobsInRange > 0 ? Math.Round((double)completedJobsInRange / totalJobsInRange * 100.0, 1) : 0.0;
            var turnarounds = rangeJobs.Where(j => j.TurnaroundHours.HasValue).Select(j => j.TurnaroundHours!.Value).ToList();
            double avgTurnaroundHours = turnarounds.Count > 0 ? Math.Round(turnarounds.Average(), 1) : 0.0;

            var csatBuckets = new[]
            {
                (Score: 5, Label: "Very satisfied"),
                (Score: 4, Label: "Satisfied"),
                (Score: 3, Label: "Neutral"),
                (Score: 2, Label: "Dissatisfied"),
                (Score: 1, Label: "Very dissatisfied")
            }.Select(s =>
            {
                int count = rangeFeedbacks.Count(f => f.RatingScore == s.Score);
                return new
                {
                    score = s.Score,
                    label = s.Label,
                    count,
                    percentage = totalRatings > 0 ? Math.Round((double)count / totalRatings * 100.0, 1) : 0.0
                };
            }).ToList();

            // Recommended Business Actions based on actual BI findings, prioritized by severity and untracked status
            var activeActionsByFinding = new Dictionary<string, (int ActiveCount, string LatestStatus)>(StringComparer.OrdinalIgnoreCase);
            if (!db.IsLegacyPrototypeTenantA)
            {
                var actionQuery = db.BusinessActions.AsNoTracking();
                if (effectiveBranchId.HasValue)
                    actionQuery = actionQuery.Where(a => a.BranchId == effectiveBranchId.Value);
                var existingActions = await actionQuery.OrderByDescending(a => a.ActionId).ToListAsync();
                foreach (var grp in existingActions.GroupBy(a => a.SourceFinding ?? "", StringComparer.OrdinalIgnoreCase))
                {
                    if (string.IsNullOrWhiteSpace(grp.Key)) continue;
                    int activeCnt = grp.Count(a => !string.Equals(a.Status, "Completed", StringComparison.OrdinalIgnoreCase));
                    string latestStatus = grp.First().Status;
                    activeActionsByFinding[grp.Key] = (activeCnt, latestStatus);
                }
            }

            var scoredRecommendations = new List<(bool HasActive, int Score, object Payload)>();
            void AddRecommendation(string title, string summary, string sourceFinding, string systemAction, string targetGroup, string suggestedReason, string targetModule, string severity, int score)
            {
                activeActionsByFinding.TryGetValue(sourceFinding, out var tracked);
                scoredRecommendations.Add((tracked.ActiveCount > 0, score, new
                {
                    title,
                    summary,
                    sourceFinding,
                    systemAction,
                    targetGroup,
                    suggestedReason,
                    targetModule,
                    severity,
                    activeActionCount = tracked.ActiveCount,
                    latestActionStatus = tracked.LatestStatus ?? ""
                }));
            }

            if (overallRetention.Eligible >= 3 && overallRetention.Pct < 70.0)
            {
                bool high = overallRetention.Pct < 45.0;
                AddRecommendation(
                    title: "Customer retention campaign",
                    summary: $"Retention is {overallRetention.Pct}% ({overallRetention.Returned}/{overallRetention.Eligible} returned within 90d). Follow up with eligible customers.",
                    sourceFinding: "Low customer retention",
                    systemAction: "Create customer follow-up",
                    targetGroup: "Customers due for 90-day service return",
                    suggestedReason: $"Retention rate is {overallRetention.Pct}% over the selected window; schedule advisor follow-up to encourage repeat visits.",
                    targetModule: "retentions",
                    severity: high ? "High" : "Medium",
                    score: high ? 95 : 65);
            }
            int unconvertedCount = Math.Max(0, totalInq - convertedInq);
            if (unconvertedCount >= 3 || (totalInq > 0 && conversionRatePct < 80.0))
            {
                bool high = unconvertedCount >= 15 || conversionRatePct < 60.0;
                AddRecommendation(
                    title: "Unconverted inquiries",
                    summary: $"{unconvertedCount} inquiry/ies ({100.0 - conversionRatePct:0.#}%) have not converted to Job Orders.",
                    sourceFinding: "Low inquiry conversion",
                    systemAction: "Create inquiry follow-up",
                    targetGroup: $"{unconvertedCount} unconverted inquiries",
                    suggestedReason: $"Recover {unconvertedCount} potential customers from unconverted inquiries and unapproved estimates.",
                    targetModule: "inquiries",
                    severity: high ? "High" : "Medium",
                    score: high ? 90 : 60);
            }
            int lowRatings = rangeFeedbacks.Count(f => f.RatingScore <= 3);
            if (lowRatings >= 2 || (rangeFeedbacks.Count > 0 && csatScore < 85.0))
            {
                bool high = lowRatings >= 10 || csatScore < 75.0;
                AddRecommendation(
                    title: "Service recovery",
                    summary: $"{lowRatings} customer rating(s) at 3 stars or below (CSAT {csatScore:0.#}%) require service recovery outreach.",
                    sourceFinding: "Low satisfaction",
                    systemAction: "Create customer recovery action",
                    targetGroup: $"{lowRatings} dissatisfied/neutral customers",
                    suggestedReason: $"Address {lowRatings} low feedback scores (CSAT {csatScore:0.#}%) to prevent customer churn.",
                    targetModule: "feedbacks",
                    severity: high ? "High" : "Medium",
                    score: high ? 92 : 62);
            }
            if (openComplaintsCount > 0)
            {
                string topCat = complaintAnalysis.FirstOrDefault()?.category ?? "Service issues";
                bool high = urgentComplaintsCount > 0 || openComplaintsCount >= 10;
                string urgentNote = urgentComplaintsCount > 0 ? $" ({urgentComplaintsCount} urgent)" : "";
                AddRecommendation(
                    title: "Resolve recurring complaints",
                    summary: $"{openComplaintsCount} open complaint(s){urgentNote}; top category: {topCat}.",
                    sourceFinding: "Recurring complaints",
                    systemAction: "Create complaint resolution action",
                    targetGroup: $"Open complaints ({topCat})",
                    suggestedReason: $"Prioritize {openComplaintsCount} open complaints{urgentNote} led by '{topCat}' to reduce repeated customer concerns.",
                    targetModule: "complaints",
                    severity: high ? "High" : "Medium",
                    score: high ? 98 : 68);
            }
            if (revenueGrowthPct <= -5.0)
            {
                bool high = revenueGrowthPct <= -15.0;
                AddRecommendation(
                    title: "Service Promotion",
                    summary: $"Net collections dropped {Math.Abs(revenueGrowthPct):0.#}% vs. previous period.",
                    sourceFinding: "Declining revenue",
                    systemAction: "Create targeted promotion",
                    targetGroup: "Low-demand period service promo",
                    suggestedReason: $"Improve revenue during softer demand period ({revenueGrowthPct:0.#}% vs prior window).",
                    targetModule: "retentions",
                    severity: high ? "High" : "Medium",
                    score: high ? 94 : 64);
            }
            if (serviceDemand.Count >= 2 && serviceDemand[0].count >= 3)
            {
                string top1 = serviceDemand[0].serviceName;
                string top2 = serviceDemand[1].serviceName;
                int topSum = serviceDemand[0].count + serviceDemand[1].count;
                AddRecommendation(
                    title: "Service Bundle Opportunity",
                    summary: $"Highest demand services ({top1}, {top2} — {topSum} jobs). Create or update service bundles.",
                    sourceFinding: "High service demand",
                    systemAction: "Create service bundle",
                    targetGroup: $"{top1} + {top2} bundle",
                    suggestedReason: $"Capitalize on top-requested services ({top1} and {top2}, {topSum} jobs) with a bundled package.",
                    targetModule: "workshop",
                    severity: "Opportunity",
                    score: 40);
            }

            var statistics = BiDataFrameAnalyticsService.ComputeStatistics(
                rangePayments,
                rangeJobs,
                rangeTasks,
                revenuePoints.Select(r => (double)r.netRevenue).ToList());

            if (statistics.Anomalies.SlowJobCount > 0)
            {
                AddRecommendation(
                    title: "Turnaround Outlier Alert",
                    summary: $"{statistics.Anomalies.SlowJobCount} completed job(s) exceeded the P90 threshold ({statistics.Anomalies.SlowJobThresholdHours:0.#} hrs). Review bay bottlenecks.",
                    sourceFinding: "DataFrame P90 turnaround outlier",
                    systemAction: "Audit slow jobs & assign lead review",
                    targetGroup: $"Jobs > {statistics.Anomalies.SlowJobThresholdHours:0.#}h",
                    suggestedReason: $"Address {statistics.Anomalies.SlowJobCount} turnaround outlier(s) detected by Microsoft.Data.Analysis above P90 ({statistics.Anomalies.SlowJobThresholdHours:0.#}h).",
                    targetModule: "workshop",
                    severity: "Warning",
                    score: 65);
            }

            var recommendedActions = scoredRecommendations
                .OrderBy(r => r.HasActive ? 1 : 0)
                .ThenByDescending(r => r.Score)
                .Select(r => r.Payload)
                .ToList();

            var customerById = customers.ToDictionary(c => c.CustomerId);
            var topCustomers = rangeJobs
                .Where(j => j.CustomerId.HasValue && customerById.ContainsKey(j.CustomerId.Value))
                .GroupBy(j => j.CustomerId!.Value)
                .Select(g =>
                {
                    var cust = customerById[g.Key];
                    var cJobIds = g.Select(j => j.JobOrderId).ToHashSet();
                    decimal paid = rangePayments.Where(p => cJobIds.Contains(p.JobOrderId)).Sum(p => p.AmountPaid);
                    decimal refunded = rangeRefunds.Where(r => cJobIds.Contains(r.JobOrderId)).Sum(r => r.Amount);
                    decimal netSpend = Math.Max(0m, paid - refunded);
                    return new
                    {
                        customerId = cust.CustomerId,
                        customerName = cust.FullName,
                        netSpend,
                        jobCount = g.Count()
                    };
                })
                .OrderByDescending(x => x.netSpend)
                .ThenByDescending(x => x.jobCount)
                .Take(5)
                .ToList();

            return Results.Ok(new
            {
                tenantId,
                tenantDisplayName,
                generatedAtUtc = now,
                range = new
                {
                    days = isAllTime ? 0 : (int)Math.Round(spanDays),
                    startUtc,
                    endUtc,
                    granularity
                },
                kpis = new
                {
                    netCollections,
                    grossCollections = grossRange,
                    refundsTotal = refundedRange,
                    revenueGrowthPct,
                    retentionRatePct = overallRetention.Pct,
                    retentionEligible = overallRetention.Eligible,
                    retentionReturned = overallRetention.Returned,
                    retentionDeltaPp,
                    csatScorePct = csatScore,
                    csatDeltaPp,
                    totalRatings,
                    conversionRatePct,
                    conversionDeltaPp,
                    totalInquiries = totalInq,
                    convertedInquiries = convertedInq,
                    totalJobsInRange,
                    completedJobsInRange,
                    jobThroughputPct,
                    avgTurnaroundHours,
                    activeCustomers = customers.Count,
                    openComplaints = openComplaintsCount,
                    urgentComplaints = urgentComplaintsCount,
                    topComplaintCategory
                },
                statistics,
                graphs = new
                {
                    revenueTrend = revenuePoints,
                    retentionTrend = retentionPoints,
                    serviceDemand,
                    conversionFunnel = new
                    {
                        inquiries = totalInq,
                        estimatesPrepared = estPrepared,
                        customerApproved = custApproved,
                        convertedToJobOrders = convertedInq,
                        overallConversionPct = conversionRatePct,
                        byPlatform = funnelByPlatform
                    },
                    complaintAnalysis,
                    satisfactionDistribution = new
                    {
                        csatScorePct = csatScore,
                        totalRatings,
                        buckets = csatBuckets
                    },
                    topCustomers
                },
                recommendedActions
            });
        });

        crm.MapGet("/drilldown", async (
            string graph,
            string? segment,
            int? days,
            DateTime? fromUtc,
            DateTime? toUtc,
            int? tzOffsetMinutes,
            TenantCrmDbContext db) =>
        {
            int offsetMinutes = Math.Clamp(tzOffsetMinutes ?? 0, -720, 840);
            var now = DateTime.UtcNow;
            DateTime startUtc;
            DateTime endUtc = toUtc?.ToUniversalTime() ?? now;
            bool isAllTime = days == 0 && !fromUtc.HasValue;
            if (fromUtc.HasValue)
            {
                startUtc = fromUtc.Value.ToUniversalTime();
            }
            else if (isAllTime)
            {
                startUtc = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            }
            else
            {
                int span = days is > 0 and <= 3650 ? days.Value : 180;
                startUtc = endUtc.AddDays(-span);
            }

            double spanDays = Math.Max(1, (endUtc - startUtc).TotalDays);
            string granularity = (isAllTime || spanDays > 90) ? "Monthly" : (spanDays > 30 ? "Weekly" : "Daily");
            string activeSeg = string.IsNullOrWhiteSpace(segment) ? "All" : segment.Trim();

            var customers = await db.Customers.AsNoTracking().Where(c => c.IsActive).ToDictionaryAsync(c => c.CustomerId);
            var vehicles = await db.Vehicles.AsNoTracking().ToDictionaryAsync(v => v.VehicleId);
            var jobs = await db.JobOrders.AsNoTracking().Where(j => !j.IsArchived).ToListAsync();
            var jobsById = jobs.ToDictionary(j => j.JobOrderId);
            var tasks = await db.JobTasks.AsNoTracking().Where(t => !t.IsArchived).ToListAsync();
            var payments = await db.Payments.AsNoTracking().Where(p => !p.IsVoided).ToListAsync();
            var refunds = await db.Refunds.AsNoTracking().ToListAsync();
            var inquiries = await db.Inquiries.AsNoTracking().Where(i => i.IsActive).ToListAsync();
            var estimates = await db.Estimates.AsNoTracking().ToListAsync();
            var complaints = await db.Complaints.AsNoTracking().Where(c => c.IsActive).ToListAsync();
            var feedbacks = await db.Feedbacks.AsNoTracking().Where(f => f.IsActive).ToListAsync();
            var services = await db.Services.AsNoTracking().ToListAsync();

            var buckets = BuildTimeBuckets(startUtc, endUtc, granularity, isAllTime, jobs, offsetMinutes);

            string normGraph = (graph ?? "revenue").Trim().ToLowerInvariant();
            if (normGraph == "revenue")
            {
                var rPays = payments.Where(p => p.CreatedAt >= startUtc && p.CreatedAt <= endUtc).ToList();
                var rRefs = refunds.Where(r => r.RefundDateUtc >= startUtc && r.RefundDateUtc <= endUtc).ToList();
                var segList = new List<string> { "All" };
                segList.AddRange(buckets.Select(b => b.Label));

                var matchedBucket = buckets.FirstOrDefault(b => string.Equals(b.Label, activeSeg, StringComparison.OrdinalIgnoreCase));
                var filteredPays = matchedBucket.Label != null
                    ? rPays.Where(p => p.CreatedAt >= matchedBucket.Start && p.CreatedAt < matchedBucket.End).ToList()
                    : rPays;

                decimal gross = filteredPays.Sum(p => p.AmountPaid);
                decimal refSum = (matchedBucket.Label != null
                    ? rRefs.Where(r => r.RefundDateUtc >= matchedBucket.Start && r.RefundDateUtc < matchedBucket.End)
                    : rRefs).Sum(r => r.Amount);
                decimal net = Math.Max(0m, gross - refSum);
                decimal avgTicket = filteredPays.Count > 0 ? Math.Round(gross / filteredPays.Count, 2) : 0m;

                var breakdown = buckets.Select(b =>
                {
                    decimal bg = rPays.Where(p => p.CreatedAt >= b.Start && p.CreatedAt < b.End).Sum(p => p.AmountPaid);
                    decimal br = rRefs.Where(r => r.RefundDateUtc >= b.Start && r.RefundDateUtc < b.End).Sum(r => r.Amount);
                    int cnt = rPays.Count(p => p.CreatedAt >= b.Start && p.CreatedAt < b.End);
                    return new Dictionary<string, object?>
                    {
                        ["Period"] = b.Label,
                        ["Transactions"] = cnt,
                        ["Gross"] = bg,
                        ["Refunds"] = br,
                        ["NetRevenue"] = Math.Max(0m, bg - br)
                    };
                }).ToList();

                var detailRows = filteredPays.OrderByDescending(p => p.CreatedAt).Take(120).Select(p =>
                {
                    jobsById.TryGetValue(p.JobOrderId, out var j);
                    string custName = j?.CustomerId != null && customers.TryGetValue(j.CustomerId.Value, out var c) ? c.FullName : "Customer";
                    return new Dictionary<string, object?>
                    {
                        ["jobOrderId"] = p.JobOrderId,
                        ["JobRef"] = $"JO-{p.JobOrderId:D5}",
                        ["Customer"] = custName,
                        ["Method"] = p.PaymentMethod,
                        ["Purpose"] = p.PaymentPurpose,
                        ["Payer"] = p.PayerType,
                        ["Amount"] = p.AmountPaid,
                        ["Date"] = p.CreatedAt.ToString("yyyy-MM-dd")
                    };
                }).ToList();

                string scopeLabel = matchedBucket.Label != null ? $"period {matchedBucket.Label}" : "the selected period";
                string revSummary = $"During {scopeLabel}, the shop collected ₱{net:N0} in net revenue from {filteredPays.Count} valid payment(s) after ₱{refSum:N0} in refunds, averaging ₱{avgTicket:N0} per transaction. " +
                    (refSum > 0
                        ? "Review the period summary and payment receipt table below to see where collections and refunds occurred."
                        : "The tables below break down collections by period and list each operational payment receipt.");

                return Results.Ok(new
                {
                    graph = normGraph,
                    title = "Monthly Revenue Trend — Financial Breakdown",
                    subtitle = "Period collections, refunds, payment methods, and linked receipts.",
                    analysisSummary = revSummary,
                    dataFrameEngine = BiDataFrameAnalyticsService.EngineName,
                    dataFrameInsights = BiDataFrameAnalyticsService.BuildRevenueInsights(
                        filteredPays,
                        breakdown.Select(b => Convert.ToDouble(b["NetRevenue"] ?? 0m)).ToList()),
                    targetModule = "payments",
                    targetModuleLabel = "Open Record Payments & Balances →",
                    recommendedFinding = "Declining revenue",
                    recommendedAction = "Create targeted promotion",
                    suggestedReason = $"Reviewed revenue drill-down ({activeSeg}): Net ₱{net:N0} across {filteredPays.Count} transactions.",
                    segments = segList,
                    activeSegment = matchedBucket.Label ?? "All",
                    kpis = new object[]
                    {
                        new { title = "Net Collections", value = $"₱{net:N0}", sub = $"{filteredPays.Count} valid payments", accent = "blue" },
                        new { title = "Gross Collections", value = $"₱{gross:N0}", sub = "Before refunds", accent = "green" },
                        new { title = "Refunds Disbursed", value = $"₱{refSum:N0}", sub = "Approved refunds", accent = "red" },
                        new { title = "Avg Payment Ticket", value = $"₱{avgTicket:N0}", sub = "Per transaction", accent = "amber" }
                    },
                    breakdownTitle = "Period-by-Period Revenue Summary",
                    breakdownRows = breakdown,
                    recordsTitle = $"Payment Transactions ({(matchedBucket.Label ?? "All Periods")})",
                    records = detailRows
                });
            }

            if (normGraph == "retention")
            {
                var completedByCust = jobs
                    .Where(j => j.CustomerId.HasValue && j.Status is "Completed" or "Released")
                    .GroupBy(j => j.CustomerId!.Value)
                    .ToDictionary(g => g.Key, g => g.OrderBy(j => j.CreatedAt).ToList());

                (int Eligible, int Returned, double Pct, List<Dictionary<string, object?>> Rows) EvaluateRetention(DateTime windowEnd)
                {
                    DateTime eligibilityCutoff = windowEnd.AddDays(-90);
                    int eligible = 0;
                    int returned = 0;
                    var rows = new List<Dictionary<string, object?>>();

                    foreach (var kv in completedByCust)
                    {
                        var priorJobs = kv.Value.Where(j => j.CreatedAt <= windowEnd).ToList();
                        if (priorJobs.Count == 0) continue;

                        bool hasRepeatWithin90 = false;
                        int? daysToReturn = null;
                        for (int idx = 1; idx < priorJobs.Count; idx++)
                        {
                            double diff = (priorJobs[idx].CreatedAt - priorJobs[idx - 1].CreatedAt).TotalDays;
                            if (diff <= 90.0)
                            {
                                hasRepeatWithin90 = true;
                                daysToReturn = (int)Math.Round(diff);
                                break;
                            }
                        }

                        if (priorJobs[0].CreatedAt <= eligibilityCutoff || priorJobs.Count >= 2)
                        {
                            eligible++;
                            if (hasRepeatWithin90) returned++;

                            customers.TryGetValue(kv.Key, out var cust);
                            var lastJob = priorJobs[^1];
                            rows.Add(new Dictionary<string, object?>
                            {
                                ["jobOrderId"] = lastJob.JobOrderId,
                                ["Customer"] = cust?.FullName ?? $"Customer #{kv.Key}",
                                ["Contact"] = cust?.ContactNumber ?? "-",
                                ["TotalVisits"] = priorJobs.Count,
                                ["LastVisit"] = lastJob.CreatedAt.ToString("yyyy-MM-dd"),
                                ["DaysToReturn"] = daysToReturn?.ToString() ?? "-",
                                ["Status"] = hasRepeatWithin90 ? "Returned <= 90d" : "At Risk / Due"
                            });
                        }
                    }

                    double pct = eligible > 0 ? Math.Round((double)returned / eligible * 100.0, 1) : 0.0;
                    return (eligible, returned, pct, rows);
                }

                var overall = EvaluateRetention(endUtc);
                var segList = new List<string> { "All", "Returned <= 90d", "At Risk / Due" };
                var filteredRows = activeSeg is "Returned <= 90d" or "At Risk / Due"
                    ? overall.Rows.Where(r => Equals(r["Status"], activeSeg)).ToList()
                    : overall.Rows;

                var cohortBreakdown = buckets.Select(b =>
                {
                    var r = EvaluateRetention(b.End);
                    return new Dictionary<string, object?>
                    {
                        ["Period"] = b.Label,
                        ["EligibleCohort"] = r.Eligible,
                        ["Returned90d"] = r.Returned,
                        ["RetentionPct"] = $"{r.Pct}%"
                    };
                }).ToList();

                int atRiskCount = Math.Max(0, overall.Eligible - overall.Returned);
                string retSummary = $"Out of {overall.Eligible} eligible customer(s) in this period, {overall.Returned} returned for another completed service within 90 days ({overall.Pct}% retention rate), while {atRiskCount} customer(s) are still due for a return visit. Use the breakdown and customer roster below to see who returned and who needs follow-up outreach.";

                return Results.Ok(new
                {
                    graph = normGraph,
                    title = "Customer Retention Rate — 90-Day Cohort Analysis",
                    subtitle = "Tracks repeat completed service visits within 90 days (matching Dashboard KPIs).",
                    analysisSummary = retSummary,
                    dataFrameEngine = BiDataFrameAnalyticsService.EngineName,
                    dataFrameInsights = BiDataFrameAnalyticsService.BuildRetentionInsights(
                        buckets.Select(b => EvaluateRetention(b.End).Pct).ToList()),
                    targetModule = "retentions",
                    targetModuleLabel = "Open Manage Loyalty & Promotions →",
                    recommendedFinding = "Low customer retention",
                    recommendedAction = "Create customer follow-up",
                    suggestedReason = $"90-day retention is {overall.Pct}% ({overall.Returned}/{overall.Eligible}); follow up with at-risk customers.",
                    segments = segList,
                    activeSegment = segList.Contains(activeSeg) ? activeSeg : "All",
                    kpis = new object[]
                    {
                        new { title = "90-Day Return Rate", value = $"{overall.Pct}%", sub = $"{overall.Returned} of {overall.Eligible} eligible", accent = "green" },
                        new { title = "Returned Customers", value = overall.Returned.ToString(), sub = "Repeat visits <= 90d", accent = "blue" },
                        new { title = "At Risk / Due", value = Math.Max(0, overall.Eligible - overall.Returned).ToString(), sub = "Need outreach", accent = "amber" },
                        new { title = "Total Active Customers", value = customers.Count.ToString(), sub = "In CRM directory", accent = "purple" }
                    },
                    breakdownTitle = "Retention Cohort Trend (Cumulative through Period)",
                    breakdownRows = cohortBreakdown,
                    recordsTitle = $"Customer Retention Roster ({(segList.Contains(activeSeg) ? activeSeg : "All")})",
                    records = filteredRows
                });
            }

            if (normGraph == "service-demand")
            {
                var rangeJobIds = jobs.Where(j => j.CreatedAt >= startUtc && j.CreatedAt <= endUtc).Select(j => j.JobOrderId).ToHashSet();
                var rangeTasks = tasks.Where(t => rangeJobIds.Contains(t.JobOrderId)).ToList();
                var svcPrices = services.ToDictionary(s => s.Name, s => s.Price, StringComparer.OrdinalIgnoreCase);

                string TaskSvcName(JobTask t) => string.IsNullOrWhiteSpace(t.ServiceNameSnapshot) ? t.ServiceId : t.ServiceNameSnapshot!;
                string TaskSvcCat(JobTask t) => MechanicEligibilityService.ClassifyServiceName(TaskSvcName(t)) == WorkshopJobCategory.Detailing ? "Detailing" : "Mechanical";

                var ranked = rangeTasks.GroupBy(TaskSvcName)
                    .Select(g =>
                    {
                        decimal unitPrice = svcPrices.GetValueOrDefault(g.Key, 0m);
                        int cnt = g.Count();
                        decimal rev = g.Sum(x => x.AgreedPrice ?? unitPrice);
                        return new
                        {
                            Service = g.Key,
                            Category = TaskSvcCat(g.First()),
                            Jobs = g.Select(x => x.JobOrderId).Distinct().Count(),
                            Tasks = cnt,
                            Done = g.Count(x => x.Status is "Done" or "Completed"),
                            EstValue = rev
                        };
                    })
                    .OrderByDescending(x => x.Tasks)
                    .ToList();

                var segList = new List<string> { "All" };
                segList.AddRange(ranked.Select(r => r.Service));
                string matchedSvc = ranked.FirstOrDefault(r => string.Equals(r.Service, activeSeg, StringComparison.OrdinalIgnoreCase))?.Service ?? "All";

                var filteredTasks = matchedSvc == "All"
                    ? rangeTasks
                    : rangeTasks.Where(t => string.Equals(TaskSvcName(t), matchedSvc, StringComparison.OrdinalIgnoreCase)).ToList();

                int mechCnt = rangeTasks.Count(t => TaskSvcCat(t) != "Detailing");
                int detCnt = rangeTasks.Count(t => TaskSvcCat(t) == "Detailing");

                var breakdown = ranked.Select(r => new Dictionary<string, object?>
                {
                    ["Service"] = r.Service,
                    ["Category"] = r.Category,
                    ["Tasks"] = r.Tasks,
                    ["Completed"] = r.Done,
                    ["SharePct"] = rangeTasks.Count > 0 ? $"{Math.Round((double)r.Tasks / rangeTasks.Count * 100, 1)}%" : "0%",
                    ["EstRevenue"] = r.EstValue
                }).ToList();

                var detailRows = filteredTasks.OrderByDescending(t => t.JobOrderId).Take(120).Select(t =>
                {
                    jobsById.TryGetValue(t.JobOrderId, out var j);
                    string custName = j?.CustomerId != null && customers.TryGetValue(j.CustomerId.Value, out var c) ? c.FullName : "Customer";
                    return new Dictionary<string, object?>
                    {
                        ["jobOrderId"] = t.JobOrderId,
                        ["JobRef"] = $"JO-{t.JobOrderId:D5}",
                        ["Customer"] = custName,
                        ["Service"] = TaskSvcName(t),
                        ["Category"] = TaskSvcCat(t),
                        ["TaskStatus"] = t.Status,
                        ["AssignedLead"] = string.IsNullOrWhiteSpace(j?.AssignedMechanic) ? "Unassigned" : j.AssignedMechanic
                    };
                }).ToList();

                var topSvc = ranked.FirstOrDefault();
                string svcSummary = $"In the selected period, the workshop handled {rangeTasks.Count} service task(s) across {ranked.Count} service(s) ({mechCnt} Mechanical and {detCnt} Detailing). " +
                    (topSvc != null
                        ? $"'{topSvc.Service}' was the most requested service with {topSvc.Tasks} task(s). Review the service ranking and operational task table below to see workload and revenue by service."
                        : "Review the service ranking and operational task table below to see workload and revenue by service.");

                return Results.Ok(new
                {
                    graph = normGraph,
                    title = "Service Demand Analysis — Service Mix & Workload",
                    subtitle = "Most availed services, Mechanical vs. Detailing mix, and linked workshop tasks.",
                    analysisSummary = svcSummary,
                    dataFrameEngine = BiDataFrameAnalyticsService.EngineName,
                    dataFrameInsights = BiDataFrameAnalyticsService.BuildServiceDemandInsights(
                        jobs.Where(j => j.CreatedAt >= startUtc && j.CreatedAt <= endUtc).ToList(),
                        rangeTasks),
                    targetModule = "workshop",
                    targetModuleLabel = "Open Update Service Progress →",
                    recommendedFinding = "High service demand",
                    recommendedAction = "Create service bundle",
                    suggestedReason = $"Top service '{ranked.FirstOrDefault()?.Service ?? "N/A"}' accounts for {ranked.FirstOrDefault()?.Tasks ?? 0} tasks; bundle popular services.",
                    segments = segList,
                    activeSegment = matchedSvc,
                    kpis = new object[]
                    {
                        new { title = "Total Service Tasks", value = rangeTasks.Count.ToString(), sub = $"{ranked.Count} distinct services", accent = "blue" },
                        new { title = "Top Requested Service", value = ranked.FirstOrDefault()?.Tasks.ToString() ?? "0", sub = ranked.FirstOrDefault()?.Service ?? "None", accent = "green" },
                        new { title = "Mechanical Tasks", value = mechCnt.ToString(), sub = "Repair & PMS", accent = "amber" },
                        new { title = "Detailing Tasks", value = detCnt.ToString(), sub = "Coating & wash", accent = "purple" }
                    },
                    breakdownTitle = "Service Ranking & Revenue Contribution",
                    breakdownRows = breakdown,
                    recordsTitle = $"Workshop Tasks ({matchedSvc})",
                    records = detailRows
                });
            }

            if (normGraph == "conversion")
            {
                var rInq = inquiries.Where(i => i.CreatedAt >= startUtc && i.CreatedAt <= endUtc).ToList();
                var inqIds = rInq.Select(i => i.InquiryId).ToHashSet();
                var linkedEsts = estimates.Where(e => e.InquiryId.HasValue && inqIds.Contains(e.InquiryId.Value)).ToList();
                var estByInq = linkedEsts.GroupBy(e => e.InquiryId!.Value).ToDictionary(g => g.Key, g => g.First());

                bool IsConverted(Inquiry i) => i.ConvertedJobOrderId.HasValue || string.Equals(i.Status, "Converted", StringComparison.OrdinalIgnoreCase);
                bool HasEst(Inquiry i) => estByInq.ContainsKey(i.InquiryId) || IsConverted(i) || (i.ConvertedJobOrderId.HasValue && jobsById.TryGetValue(i.ConvertedJobOrderId.Value, out var cj) && cj.ApprovedEstimateId.HasValue);
                bool IsApproved(Inquiry i) => IsConverted(i) || (estByInq.TryGetValue(i.InquiryId, out var e) && e.Status is "Approved" or "Converted");

                int estCnt = rInq.Count(HasEst);
                int appCnt = rInq.Count(IsApproved);
                int convCnt = rInq.Count(IsConverted);
                double convPct = rInq.Count > 0 ? Math.Round((double)convCnt / rInq.Count * 100.0, 1) : 0.0;

                var segList = new List<string> { "All", "Customer Inquiries", "Estimates Prepared", "Customer Approved", "Converted to Jobs", "Unconverted" };
                var filteredInq = activeSeg switch
                {
                    "Estimates Prepared" => rInq.Where(HasEst).ToList(),
                    "Customer Approved" => rInq.Where(IsApproved).ToList(),
                    "Converted to Jobs" => rInq.Where(IsConverted).ToList(),
                    "Unconverted" => rInq.Where(i => !IsConverted(i)).ToList(),
                    _ => rInq
                };

                var channelBreakdown = rInq.GroupBy(i => string.IsNullOrWhiteSpace(i.InquiryPlatform) ? "Walk-in" : i.InquiryPlatform)
                    .Select(g => new Dictionary<string, object?>
                    {
                        ["Channel"] = g.Key,
                        ["Inquiries"] = g.Count(),
                        ["WithEstimate"] = g.Count(HasEst),
                        ["Converted"] = g.Count(IsConverted),
                        ["ConversionPct"] = g.Any() ? $"{Math.Round((double)g.Count(IsConverted) / g.Count() * 100.0, 1)}%" : "0%"
                    }).ToList();

                var detailRows = filteredInq.OrderByDescending(i => i.CreatedAt).Take(120).Select(i =>
                {
                    estByInq.TryGetValue(i.InquiryId, out var est);
                    return new Dictionary<string, object?>
                    {
                        ["jobOrderId"] = i.ConvertedJobOrderId,
                        ["InquiryRef"] = $"INQ-{i.InquiryId:D5}",
                        ["Customer"] = i.CustomerName,
                        ["Channel"] = i.InquiryPlatform,
                        ["Status"] = i.Status,
                        ["Estimate"] = est != null ? $"{est.EstimateNumber} ({est.Status})" : "No Estimate",
                        ["JobRef"] = i.ConvertedJobOrderId.HasValue ? $"JO-{i.ConvertedJobOrderId.Value:D5}" : "-"
                    };
                }).ToList();

                string convSummary = $"Out of {rInq.Count} customer inquiry(ies) in this period, {estCnt} received a price estimate, {appCnt} were approved by the customer, and {convCnt} became actual job orders ({convPct}% conversion rate). Check the channel summary and inquiry table below to see which sources convert best and which leads still need follow-up.";

                return Results.Ok(new
                {
                    graph = normGraph,
                    title = "Inquiry-to-Job Order Conversion — Funnel Breakdown",
                    subtitle = "Channel conversion performance, estimate approvals, and unconverted leads.",
                    analysisSummary = convSummary,
                    dataFrameEngine = BiDataFrameAnalyticsService.EngineName,
                    dataFrameInsights = BiDataFrameAnalyticsService.BuildRateDistributionInsights(
                        "Platform Conversion",
                        rInq.GroupBy(i => string.IsNullOrWhiteSpace(i.InquiryPlatform) ? "Walk-in" : i.InquiryPlatform)
                            .Select(g => g.Any() ? Math.Round((double)g.Count(IsConverted) / g.Count() * 100.0, 1) : 0.0)
                            .ToList()),
                    targetModule = "inquiries",
                    targetModuleLabel = "Open Manage Leads →",
                    recommendedFinding = "Low inquiry conversion",
                    recommendedAction = "Create inquiry follow-up",
                    suggestedReason = $"{Math.Max(0, rInq.Count - convCnt)} inquiries remain unconverted ({100.0 - convPct:0.#}%); schedule advisor follow-up.",
                    segments = segList,
                    activeSegment = segList.Contains(activeSeg) ? activeSeg : "All",
                    kpis = new object[]
                    {
                        new { title = "Total Inquiries", value = rInq.Count.ToString(), sub = "In selected window", accent = "blue" },
                        new { title = "Estimates Prepared", value = estCnt.ToString(), sub = $"{(rInq.Count > 0 ? Math.Round((double)estCnt / rInq.Count * 100, 1) : 0)}% of inquiries", accent = "amber" },
                        new { title = "Customer Approved", value = appCnt.ToString(), sub = "Ready / converted", accent = "purple" },
                        new { title = "Converted to Jobs", value = $"{convPct}%", sub = $"{convCnt} job orders created", accent = "green" }
                    },
                    breakdownTitle = "Conversion by Inquiry Channel",
                    breakdownRows = channelBreakdown,
                    recordsTitle = $"Inquiries & Estimates ({(segList.Contains(activeSeg) ? activeSeg : "All")})",
                    records = detailRows
                });
            }

            if (normGraph == "complaints")
            {
                var rComps = complaints.Where(c => c.CreatedAt >= startUtc && c.CreatedAt <= endUtc).ToList();
                var cats = rComps.GroupBy(c => string.IsNullOrWhiteSpace(c.ComplaintType) ? "Other" : c.ComplaintType)
                    .OrderByDescending(g => g.Count())
                    .ToList();

                var segList = new List<string> { "All" };
                segList.AddRange(cats.Select(c => c.Key));
                string matchedCat = cats.FirstOrDefault(c => string.Equals(c.Key, activeSeg, StringComparison.OrdinalIgnoreCase))?.Key ?? "All";

                var filtered = matchedCat == "All"
                    ? rComps
                    : rComps.Where(c => string.Equals(string.IsNullOrWhiteSpace(c.ComplaintType) ? "Other" : c.ComplaintType, matchedCat, StringComparison.OrdinalIgnoreCase)).ToList();

                int openCnt = filtered.Count(c => c.ResolutionStatus != "Resolved");
                int resolvedCnt = filtered.Count(c => c.ResolutionStatus == "Resolved");
                int urgentCnt = filtered.Count(c => c.IsUrgent && c.ResolutionStatus != "Resolved");
                double resPct = filtered.Count > 0 ? Math.Round((double)resolvedCnt / filtered.Count * 100.0, 1) : 0.0;

                var breakdown = cats.Select(g => new Dictionary<string, object?>
                {
                    ["Category"] = g.Key,
                    ["Total"] = g.Count(),
                    ["Open"] = g.Count(x => x.ResolutionStatus != "Resolved"),
                    ["Resolved"] = g.Count(x => x.ResolutionStatus == "Resolved"),
                    ["Urgent"] = g.Count(x => x.IsUrgent && x.ResolutionStatus != "Resolved")
                }).ToList();

                var detailRows = filtered.OrderByDescending(c => c.CreatedAt).Take(120).Select(c =>
                {
                    string custName = c.CustomerId.HasValue && customers.TryGetValue(c.CustomerId.Value, out var cust) ? cust.FullName : "Customer";
                    return new Dictionary<string, object?>
                    {
                        ["jobOrderId"] = c.JobOrderId,
                        ["JobRef"] = c.JobOrderId.HasValue ? $"JO-{c.JobOrderId.Value:D5}" : "-",
                        ["Customer"] = custName,
                        ["Category"] = c.ComplaintType,
                        ["Status"] = c.ResolutionStatus,
                        ["Urgent"] = c.IsUrgent ? "YES" : "No",
                        ["Description"] = c.Description,
                        ["ActionTaken"] = c.ActionTaken
                    };
                }).ToList();

                string catScope = matchedCat == "All" ? "across all categories" : $"under '{matchedCat}'";
                string compSummary = $"There are {filtered.Count} customer complaint(s) recorded {catScope}: {resolvedCnt} resolved ({resPct}% resolution rate) and {openCnt} still open or under investigation ({urgentCnt} marked urgent). Review the category summary and operational complaint log below to prioritize unresolved issues.";

                return Results.Ok(new
                {
                    graph = normGraph,
                    title = "Complaints by Category — Resolution & Root Cause",
                    subtitle = "Open vs. resolved complaints across categories with linked customer and job details.",
                    analysisSummary = compSummary,
                    dataFrameEngine = BiDataFrameAnalyticsService.EngineName,
                    dataFrameInsights = BiDataFrameAnalyticsService.BuildRateDistributionInsights(
                        "Category Resolution",
                        cats.Select(g => g.Any() ? Math.Round((double)g.Count(x => x.ResolutionStatus == "Resolved") / g.Count() * 100.0, 1) : 0.0).ToList()),
                    targetModule = "complaints",
                    targetModuleLabel = "Open Manage Follow-ups & Feedback →",
                    recommendedFinding = "Recurring complaints",
                    recommendedAction = "Create complaint resolution action",
                    suggestedReason = $"Reviewed '{matchedCat}' complaints: {openCnt} open / {urgentCnt} urgent out of {filtered.Count}.",
                    segments = segList,
                    activeSegment = matchedCat,
                    kpis = new object[]
                    {
                        new { title = "Total Complaints", value = filtered.Count.ToString(), sub = matchedCat, accent = "blue" },
                        new { title = "Open / Investigating", value = openCnt.ToString(), sub = "Needs action", accent = "red" },
                        new { title = "Resolution Rate", value = $"{resPct}%", sub = $"{resolvedCnt} resolved", accent = "green" },
                        new { title = "Urgent Open", value = urgentCnt.ToString(), sub = "High priority", accent = "amber" }
                    },
                    breakdownTitle = "Complaints Breakdown by Category",
                    breakdownRows = breakdown,
                    recordsTitle = $"Complaint Records ({matchedCat})",
                    records = detailRows
                });
            }

            if (normGraph == "top-customers")
            {
                var rangeTopJobs = jobs.Where(j => j.CreatedAt >= startUtc && j.CreatedAt <= endUtc).ToList();
                var rangeTopPays = payments.Where(p => p.CreatedAt >= startUtc && p.CreatedAt <= endUtc).ToList();
                var rangeTopRefs = refunds.Where(r => r.RefundDateUtc >= startUtc && r.RefundDateUtc <= endUtc).ToList();
                var topList = rangeTopJobs
                    .Where(j => j.CustomerId.HasValue && customers.ContainsKey(j.CustomerId.Value))
                    .GroupBy(j => j.CustomerId!.Value)
                    .Select(g =>
                    {
                        var c = customers[g.Key];
                        var cJobIds = g.Select(j => j.JobOrderId).ToHashSet();
                        decimal paid = rangeTopPays.Where(p => cJobIds.Contains(p.JobOrderId)).Sum(p => p.AmountPaid);
                        decimal refunded = rangeTopRefs.Where(r => cJobIds.Contains(r.JobOrderId)).Sum(r => r.Amount);
                        decimal net = Math.Max(0m, paid - refunded);
                        return new { c.CustomerId, c.FullName, c.ContactNumber, NetSpend = net, Jobs = g.Count(), LastVisit = g.Max(x => x.CreatedAt) };
                    })
                    .OrderByDescending(x => x.NetSpend)
                    .ThenByDescending(x => x.Jobs)
                    .ToList();

                var segs = new List<string> { "All" };
                segs.AddRange(topList.Take(8).Select(x => x.FullName));
                string matched = segs.FirstOrDefault(s => s.Equals(segment, StringComparison.OrdinalIgnoreCase)) ?? "All";

                decimal totalTopSpend = topList.Take(5).Sum(x => x.NetSpend);
                var bd = topList.Take(10).Select(x => new Dictionary<string, object?>
                {
                    ["Customer"] = x.FullName,
                    ["Jobs"] = x.Jobs,
                    ["Net Spend"] = $"₱{x.NetSpend:N2}",
                    ["Last Visit"] = x.LastVisit.ToString("yyyy-MM-dd")
                }).ToList();

                var filteredCusts = matched == "All" ? topList.Take(15).ToList() : topList.Where(x => x.FullName == matched).ToList();
                var recRows = filteredCusts.Select(x => new Dictionary<string, object?>
                {
                    ["customerId"] = x.CustomerId,
                    ["Customer"] = x.FullName,
                    ["Contact"] = x.ContactNumber,
                    ["Jobs"] = x.Jobs,
                    ["Net Spend"] = $"₱{x.NetSpend:N2}",
                    ["Last Visit"] = x.LastVisit.ToString("yyyy-MM-dd")
                }).ToList();

                string topName = topList.FirstOrDefault()?.FullName ?? "N/A";
                decimal topAmt = topList.FirstOrDefault()?.NetSpend ?? 0m;
                return Results.Ok(new
                {
                    graph = "top-customers",
                    title = "Top Customers — Revenue & Repeat Visits",
                    subtitle = "Highest-spending customers ranked by net collections and completed service visits.",
                    analysisSummary = $"Top 5 customers contributed ₱{totalTopSpend:N2} across {topList.Take(5).Sum(x => x.Jobs)} job order(s), led by {topName} (₱{topAmt:N2}). Focus VIP loyalty rewards and priority scheduling on these high-value accounts.",
                    dataFrameEngine = BiDataFrameAnalyticsService.EngineName,
                    dataFrameInsights = BiDataFrameAnalyticsService.BuildSpendInsights(
                        topList.Select(x => (double)x.NetSpend).ToList()),
                    targetModule = "retentions",
                    targetModuleLabel = "Open Manage Loyalty & Retention →",
                    recommendedFinding = "Low customer retention",
                    recommendedAction = "Create customer follow-up",
                    suggestedReason = $"Reward top-spending repeat customers led by {topName} (₱{topAmt:N2}) with VIP loyalty perks.",
                    segments = segs,
                    activeSegment = matched,
                    kpis = new object[]
                    {
                        new { title = "Top Customer", value = topName, sub = $"₱{topAmt:N2} net spend", accent = "blue" },
                        new { title = "Top 5 Spend", value = $"₱{totalTopSpend:N2}", sub = "Combined net collections", accent = "green" },
                        new { title = "Active Spenders", value = topList.Count.ToString(), sub = "Customers with jobs", accent = "purple" },
                        new { title = "Top 5 Jobs", value = topList.Take(5).Sum(x => x.Jobs).ToString(), sub = "Total visits", accent = "amber" }
                    },
                    breakdownTitle = "Top 10 Customers by Net Spend",
                    breakdownRows = bd,
                    recordsTitle = $"Customer Spend Breakdown ({matched})",
                    records = recRows
                });
            }

            // Default: satisfaction
            var rFbs = feedbacks.Where(f => f.CreatedAt >= startUtc && f.CreatedAt <= endUtc).ToList();
            string ScoreLabel(int s) => s switch { 5 => "Very satisfied", 4 => "Satisfied", 3 => "Neutral", 2 => "Dissatisfied", _ => "Very dissatisfied" };
            var satSegs = new List<string> { "All", "Very satisfied", "Satisfied", "Neutral", "Dissatisfied", "Very dissatisfied" };
            string matchedSat = satSegs.FirstOrDefault(s => string.Equals(s, activeSeg, StringComparison.OrdinalIgnoreCase)) ?? "All";

            var filteredFbs = matchedSat == "All"
                ? rFbs
                : rFbs.Where(f => string.Equals(ScoreLabel(f.RatingScore), matchedSat, StringComparison.OrdinalIgnoreCase)).ToList();

            double csat = rFbs.Count > 0 ? Math.Round((double)rFbs.Count(f => f.RatingScore >= 4) / rFbs.Count * 100.0, 1) : 0.0;
            double avgStars = rFbs.Count > 0 ? Math.Round(rFbs.Average(f => (double)f.RatingScore), 2) : 0.0;
            int lowScoreCount = rFbs.Count(f => f.RatingScore <= 3);

            var satBreakdown = new[] { 5, 4, 3, 2, 1 }.Select(sc =>
            {
                int cnt = rFbs.Count(f => f.RatingScore == sc);
                return new Dictionary<string, object?>
                {
                    ["Rating"] = $"{sc}★ ({ScoreLabel(sc)})",
                    ["Count"] = cnt,
                    ["SharePct"] = rFbs.Count > 0 ? $"{Math.Round((double)cnt / rFbs.Count * 100.0, 1)}%" : "0%"
                };
            }).ToList();

            var fbRows = filteredFbs.OrderByDescending(f => f.CreatedAt).Take(120).Select(f =>
            {
                jobsById.TryGetValue(f.JobOrderId, out var j);
                string custName = j?.CustomerId != null && customers.TryGetValue(j.CustomerId.Value, out var c) ? c.FullName : "Customer";
                string veh = j?.VehicleId != null && vehicles.TryGetValue(j.VehicleId.Value, out var v) ? $"{v.Make} {v.Model}" : "-";
                return new Dictionary<string, object?>
                {
                    ["jobOrderId"] = f.JobOrderId,
                    ["JobRef"] = $"JO-{f.JobOrderId:D5}",
                    ["Customer"] = custName,
                    ["Vehicle"] = veh,
                    ["Rating"] = $"{f.RatingScore}★ ({ScoreLabel(f.RatingScore)})",
                    ["Highlights"] = f.PositiveRemarks,
                    ["Improvement"] = f.AreasForImprovement
                };
            }).ToList();

            string satScope = matchedSat == "All" ? "across all ratings" : $"for '{matchedSat}'";
            string satSummary = $"Customers gave an average rating of {avgStars:0.0} out of 5 stars {satScope}, achieving a {csat}% satisfaction score (4–5 stars) from {rFbs.Count} feedback response(s), with {lowScoreCount} rating(s) at 3 stars or below. Use the rating breakdown and customer feedback table below to see what customers praised and who needs follow-up recovery.";

            return Results.Ok(new
            {
                graph = "satisfaction",
                title = "Customer Satisfaction Analysis — CSAT & Feedback",
                subtitle = "Rating distribution across 1–5 stars, highlights, and service recovery opportunities.",
                analysisSummary = satSummary,
                dataFrameEngine = BiDataFrameAnalyticsService.EngineName,
                dataFrameInsights = BiDataFrameAnalyticsService.BuildRatingInsights(
                    rFbs.Select(f => (double)f.RatingScore).ToList()),
                targetModule = "feedbacks",
                targetModuleLabel = "Open Manage Follow-ups & Feedback →",
                recommendedFinding = "Low satisfaction",
                recommendedAction = "Create customer recovery action",
                suggestedReason = $"CSAT is {csat}% (avg {avgStars}/5.0); {lowScoreCount} ratings at 3★ or below need recovery outreach.",
                segments = satSegs,
                activeSegment = matchedSat,
                kpis = new object[]
                {
                    new { title = "CSAT Score (4–5★)", value = $"{csat}%", sub = $"{rFbs.Count} total ratings", accent = "green" },
                    new { title = "Average Rating", value = $"{avgStars:0.0} / 5", sub = "Overall star average", accent = "blue" },
                    new { title = "5-Star Reviews", value = rFbs.Count(f => f.RatingScore == 5).ToString(), sub = "Promoters", accent = "purple" },
                    new { title = "Recovery Needed", value = lowScoreCount.ToString(), sub = "3★ and below", accent = "red" }
                },
                breakdownTitle = "Rating Distribution (1★ to 5★)",
                breakdownRows = satBreakdown,
                recordsTitle = $"Customer Feedback ({matchedSat})",
                records = fbRows
            });
        });
    }

    private static List<(string Label, DateTime Start, DateTime End)> BuildTimeBuckets(
        DateTime startUtc,
        DateTime endUtc,
        string granularity,
        bool isAllTime,
        List<JobOrder> allJobs,
        int offsetMinutes = 0)
    {
        var list = new List<(string Label, DateTime Start, DateTime End)>();
        DateTime effectiveStart = startUtc;
        if (isAllTime && allJobs.Count > 0)
        {
            var earliest = allJobs.Min(j => j.CreatedAt);
            if (earliest > effectiveStart)
            {
                var earliestLocal = earliest.AddMinutes(offsetMinutes);
                var monthStartLocal = new DateTime(earliestLocal.Year, earliestLocal.Month, 1);
                effectiveStart = DateTime.SpecifyKind(monthStartLocal.AddMinutes(-offsetMinutes), DateTimeKind.Utc);
            }
        }

        DateTime localStart = effectiveStart.AddMinutes(offsetMinutes);
        DateTime localEnd = endUtc.AddMinutes(offsetMinutes);

        DateTime ToUtcBoundary(DateTime localBoundary) =>
            DateTime.SpecifyKind(localBoundary.AddMinutes(-offsetMinutes), DateTimeKind.Utc);

        if (granularity == "Daily")
        {
            var curLocal = localStart.Date;
            var limitLocal = localEnd.Date.AddDays(1);
            while (curLocal < limitLocal)
            {
                var nextLocal = curLocal.AddDays(1);
                list.Add((curLocal.ToString("MMM dd"), ToUtcBoundary(curLocal), ToUtcBoundary(nextLocal)));
                curLocal = nextLocal;
            }
        }
        else if (granularity == "Weekly")
        {
            var curLocal = localStart.Date;
            var limitLocal = localEnd.Date.AddDays(1);
            while (curLocal < limitLocal)
            {
                var nextLocal = curLocal.AddDays(7);
                if (nextLocal > limitLocal) nextLocal = limitLocal;
                list.Add((curLocal.ToString("MMM dd"), ToUtcBoundary(curLocal), ToUtcBoundary(nextLocal)));
                curLocal = nextLocal;
            }
        }
        else
        {
            var curLocal = new DateTime(localStart.Year, localStart.Month, 1);
            var endMonthLimit = localEnd;
            while (curLocal <= endMonthLimit)
            {
                var nextLocal = curLocal.AddMonths(1);
                list.Add((curLocal.ToString("MMM yyyy"), ToUtcBoundary(curLocal), ToUtcBoundary(nextLocal)));
                curLocal = nextLocal;
            }
        }
        return list;
    }
}
