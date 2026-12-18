#nullable enable
using CRM.infrastructure.data;
using Microsoft.EntityFrameworkCore;

namespace CRM.api;

public static class OperationalReportEndpoints
{
    public static void MapOperationalReportEndpoints(this WebApplication app)
    {
        var crm = app.MapGroup("/crm/reports").RequireAuthorization("TenantOperations");

        crm.MapGet("/operational-summary", async (
            int? days,
            DateTime? fromUtc,
            DateTime? toUtc,
            int? branchId,
            TenantCrmDbContext db,
            PlatformMasterDbContext master,
            System.Security.Claims.ClaimsPrincipal user) =>
        {
            string tenantId = user.FindFirst(c => c.Type == "tenant_id")?.Value ?? "";
            var tenant = await master.Tenants.AsNoTracking().FirstOrDefaultAsync(t => t.TenantId == tenantId);
            string tenantDisplayName = tenant?.DisplayName ?? "RevCare Auto Hub";

            var now = DateTime.UtcNow;
            bool hasDateFilter = fromUtc.HasValue || (days.HasValue && days.Value > 0);
            DateTime startUtc = fromUtc.HasValue
                ? fromUtc.Value.ToUniversalTime()
                : (days is > 0 and <= 3650 ? now.AddDays(-days.Value) : new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc));
            DateTime endUtc = toUtc?.ToUniversalTime() ?? now;

            string rangeLabel = fromUtc.HasValue
                ? $"{startUtc.ToLocalTime():MMM d, yyyy} – {endUtc.ToLocalTime():MMM d, yyyy}"
                : (days is > 0 and <= 3650 ? $"Last {days.Value} Days" : "All Time");

            var allJobs = await db.JobOrders.AsNoTracking().ToListAsync();
            var jobs = allJobs
                .Where(j => (!branchId.HasValue || branchId.Value <= 0 || j.BranchId == branchId.Value)
                         && (!hasDateFilter || (j.CreatedAt >= startUtc && j.CreatedAt <= endUtc)))
                .ToList();
            var jobIds = jobs.Select(j => j.JobOrderId).ToHashSet();
            var branchJobIds = branchId is > 0
                ? allJobs.Where(j => j.BranchId == branchId.Value).Select(j => j.JobOrderId).ToHashSet()
                : null;

            var tasks = (await db.JobTasks.AsNoTracking().ToListAsync())
                .Where(t => jobIds.Contains(t.JobOrderId))
                .ToList();
            var payments = (await db.Payments.AsNoTracking().Where(p => !p.IsVoided).ToListAsync())
                .Where(p => (branchJobIds == null || branchJobIds.Contains(p.JobOrderId))
                         && (!hasDateFilter || (p.CreatedAt >= startUtc && p.CreatedAt <= endUtc)))
                .ToList();
            var refunds = (await db.Refunds.AsNoTracking().ToListAsync())
                .Where(r => (branchJobIds == null || branchJobIds.Contains(r.JobOrderId))
                         && (!hasDateFilter || (r.RefundDateUtc >= startUtc && r.RefundDateUtc <= endUtc)))
                .ToList();
            var customers = await db.Customers.AsNoTracking().Where(c => c.IsActive).ToListAsync();
            var feedbacks = (await db.Feedbacks.AsNoTracking().ToListAsync())
                .Where(f => !hasDateFilter || (f.CreatedAt >= startUtc && f.CreatedAt <= endUtc))
                .ToList();
            var complaints = (await db.Complaints.AsNoTracking().ToListAsync())
                .Where(c => !hasDateFilter || (c.CreatedAt >= startUtc && c.CreatedAt <= endUtc))
                .ToList();

            var activeJobs = jobs.Where(j => j.Status != "Released" && j.Status != "Cancelled" && !j.IsArchived).ToList();
            var completedJobs = jobs.Where(j => j.Status is "Completed" or "Released").ToList();

            var stageCounts = jobs
                .Where(j => !j.IsArchived)
                .GroupBy(j => j.Status)
                .ToDictionary(g => g.Key, g => g.Count());

            decimal totalBilled = activeJobs.Sum(j => j.TotalEstimatedCost ?? 0m);
            decimal totalPaid = payments.Sum(p => p.AmountPaid);
            decimal totalRefunded = refunds.Sum(r => r.Amount);
            decimal netCollections = Math.Max(0m, totalPaid - totalRefunded);

            decimal outstandingBalance = 0m;
            foreach (var job in activeJobs)
            {
                decimal cost = job.TotalEstimatedCost ?? 0m;
                decimal jobPaid = payments.Where(p => p.JobOrderId == job.JobOrderId).Sum(p => p.AmountPaid);
                decimal jobRefund = refunds.Where(r => r.JobOrderId == job.JobOrderId).Sum(r => r.Amount);
                decimal net = Math.Max(0m, jobPaid - jobRefund);
                if (cost > net) outstandingBalance += (cost - net);
            }

            int totalTasks = tasks.Count(t => t.Status != "Cancelled");
            int doneTasks = tasks.Count(t => t.Status is "Done" or "Completed");
            decimal taskPct = totalTasks > 0 ? Math.Round((decimal)doneTasks / totalTasks * 100m, 1) : 0m;

            double avgTurnaround = 0.0;
            var turnaroundList = completedJobs.Where(j => j.TurnaroundHours.HasValue).Select(j => j.TurnaroundHours!.Value).ToList();
            if (turnaroundList.Count > 0) avgTurnaround = Math.Round(turnaroundList.Average(), 1);

            double avgCsat = feedbacks.Count > 0 ? Math.Round(feedbacks.Average(f => (double)f.RatingScore), 1) : 5.0;
            int openComplaints = complaints.Count(c => c.ResolutionStatus != "Resolved");

            var statistics = BiDataFrameAnalyticsService.ComputeStatistics(payments, jobs, tasks);

            return Results.Ok(new
            {
                tenantId,
                tenantDisplayName,
                rangeLabel,
                generatedAtUtc = DateTime.UtcNow,
                statistics,
                overview = new
                {
                    totalCustomers = customers.Count,
                    totalJobOrders = jobs.Count,
                    activeJobOrders = activeJobs.Count,
                    completedJobOrders = completedJobs.Count,
                    jobsByStage = stageCounts
                },
                workshopExecution = new
                {
                    totalTasks,
                    completedTasks = doneTasks,
                    pendingOrOngoingTasks = totalTasks - doneTasks,
                    taskCompletionPercentage = taskPct,
                    averageTurnaroundHours = avgTurnaround
                },
                financialSummary = new
                {
                    totalEstimatedActive = totalBilled,
                    grossCollections = totalPaid,
                    refundsIssued = totalRefunded,
                    netCollections,
                    outstandingReceivables = outstandingBalance
                },
                customerExperience = new
                {
                    feedbackCount = feedbacks.Count,
                    averageCsatScore = avgCsat,
                    openComplaints,
                    totalComplaints = complaints.Count
                }
            });
        });

        crm.MapGet("/full-system", async (
            int? days,
            DateTime? fromUtc,
            DateTime? toUtc,
            int? branchId,
            TenantCrmDbContext db,
            PlatformMasterDbContext master,
            System.Security.Claims.ClaimsPrincipal user) =>
        {
            string tenantId = user.FindFirst(c => c.Type == "tenant_id")?.Value ?? "";
            var tenant = await master.Tenants.AsNoTracking().FirstOrDefaultAsync(t => t.TenantId == tenantId);
            string tenantDisplayName = tenant?.DisplayName ?? "RevCare Auto Hub";

            var now = DateTime.UtcNow;
            bool hasDateFilter = fromUtc.HasValue || (days.HasValue && days.Value > 0);
            DateTime startUtc = fromUtc.HasValue
                ? fromUtc.Value.ToUniversalTime()
                : (days is > 0 and <= 3650 ? now.AddDays(-days.Value) : new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc));
            DateTime endUtc = toUtc?.ToUniversalTime() ?? now;

            string rangeLabel = fromUtc.HasValue
                ? $"{startUtc.ToLocalTime():MMM d, yyyy} – {endUtc.ToLocalTime():MMM d, yyyy}"
                : (days is > 0 and <= 3650 ? $"Last {days.Value} Days" : "All Time");

            var customers = await db.Customers.AsNoTracking().Where(c => c.IsActive).ToListAsync();
            var vehicles = await db.Vehicles.AsNoTracking().ToListAsync();
            var inquiries = (await db.Inquiries.AsNoTracking().Where(i => i.IsActive).ToListAsync())
                .Where(i => !hasDateFilter || (i.CreatedAt >= startUtc && i.CreatedAt <= endUtc)).ToList();
            var appointments = db.UseLegacyCatalogTables
                ? new List<crm.domain.entities.Appointment>()
                : (await db.Appointments.AsNoTracking().Where(a => a.IsActive).ToListAsync())
                    .Where(a => !hasDateFilter || (a.ScheduledStartUtc >= startUtc && a.ScheduledStartUtc <= endUtc)).ToList();

            var allJobs = await db.JobOrders.AsNoTracking().ToListAsync();
            var jobs = allJobs
                .Where(j => (!branchId.HasValue || branchId.Value <= 0 || j.BranchId == branchId.Value)
                         && (!hasDateFilter || (j.CreatedAt >= startUtc && j.CreatedAt <= endUtc)))
                .ToList();
            var jobIds = jobs.Select(j => j.JobOrderId).ToHashSet();
            var branchJobIds = branchId is > 0
                ? allJobs.Where(j => j.BranchId == branchId.Value).Select(j => j.JobOrderId).ToHashSet()
                : null;

            var tasks = (await db.JobTasks.AsNoTracking().ToListAsync()).Where(t => jobIds.Contains(t.JobOrderId)).ToList();
            var payments = (await db.Payments.AsNoTracking().Where(p => !p.IsVoided).ToListAsync())
                .Where(p => (branchJobIds == null || branchJobIds.Contains(p.JobOrderId))
                         && (!hasDateFilter || (p.CreatedAt >= startUtc && p.CreatedAt <= endUtc))).ToList();
            var refunds = (await db.Refunds.AsNoTracking().ToListAsync())
                .Where(r => (branchJobIds == null || branchJobIds.Contains(r.JobOrderId))
                         && (!hasDateFilter || (r.RefundDateUtc >= startUtc && r.RefundDateUtc <= endUtc))).ToList();
            var claims = db.IsLegacyPrototypeTenantA
                ? new List<crm.domain.entities.InsuranceClaim>()
                : (await db.InsuranceClaims.AsNoTracking().ToListAsync())
                    .Where(c => branchJobIds == null || branchJobIds.Contains(c.JobOrderId)).ToList();
            var feedbacks = (await db.Feedbacks.AsNoTracking().ToListAsync())
                .Where(f => !hasDateFilter || (f.CreatedAt >= startUtc && f.CreatedAt <= endUtc)).ToList();
            var complaints = (await db.Complaints.AsNoTracking().ToListAsync())
                .Where(c => !hasDateFilter || (c.CreatedAt >= startUtc && c.CreatedAt <= endUtc)).ToList();
            var promos = db.IsLegacyPrototypeTenantA
                ? new List<crm.domain.entities.PromotionCampaign>()
                : await db.PromotionCampaigns.AsNoTracking().ToListAsync();
            var redemptions = db.IsLegacyPrototypeTenantA
                ? new List<crm.domain.entities.PromotionRedemption>()
                : (await db.PromotionRedemptions.AsNoTracking().ToListAsync())
                    .Where(r => !hasDateFilter || (r.AppliedAtUtc >= startUtc && r.AppliedAtUtc <= endUtc)).ToList();
            var staffCount = await db.Staff.AsNoTracking().CountAsync(s => s.IsActive);
            var branchCount = await db.Branches.AsNoTracking().CountAsync(b => b.IsActive);

            var activeJobs = jobs.Where(j => j.Status != "Released" && j.Status != "Cancelled" && !j.IsArchived).ToList();
            var completedJobs = jobs.Where(j => j.Status is "Completed" or "Released").ToList();
            var cancelledJobs = jobs.Count(j => j.Status == "Cancelled");
            var stageCounts = jobs.Where(j => !j.IsArchived).GroupBy(j => j.Status).ToDictionary(g => g.Key, g => g.Count());

            decimal totalBilled = activeJobs.Sum(j => j.TotalEstimatedCost ?? 0m);
            decimal totalPaid = payments.Sum(p => p.AmountPaid);
            decimal totalRefunded = refunds.Sum(r => r.Amount);
            decimal netCollections = Math.Max(0m, totalPaid - totalRefunded);

            decimal outstandingBalance = 0m;
            foreach (var job in activeJobs)
            {
                decimal cost = job.TotalEstimatedCost ?? 0m;
                decimal jobPaid = payments.Where(p => p.JobOrderId == job.JobOrderId).Sum(p => p.AmountPaid);
                decimal jobRefund = refunds.Where(r => r.JobOrderId == job.JobOrderId).Sum(r => r.Amount);
                decimal net = Math.Max(0m, jobPaid - jobRefund);
                if (cost > net) outstandingBalance += (cost - net);
            }

            int totalTasks = tasks.Count(t => t.Status != "Cancelled");
            int doneTasks = tasks.Count(t => t.Status is "Done" or "Completed");
            decimal taskPct = totalTasks > 0 ? Math.Round((decimal)doneTasks / totalTasks * 100m, 1) : 0m;
            var turnaroundList = completedJobs.Where(j => j.TurnaroundHours.HasValue).Select(j => j.TurnaroundHours!.Value).ToList();
            double avgTurnaround = turnaroundList.Count > 0 ? Math.Round(turnaroundList.Average(), 1) : 0.0;

            int convertedInq = inquiries.Count(i => i.ConvertedJobOrderId.HasValue || string.Equals(i.Status, "Converted", StringComparison.OrdinalIgnoreCase));
            decimal inqConvPct = inquiries.Count > 0 ? Math.Round((decimal)convertedInq / inquiries.Count * 100m, 1) : 0m;

            double avgCsat = feedbacks.Count > 0 ? Math.Round(feedbacks.Average(f => (double)f.RatingScore), 1) : 5.0;
            int openComplaints = complaints.Count(c => c.ResolutionStatus != "Resolved");

            var statistics = BiDataFrameAnalyticsService.ComputeStatistics(payments, jobs, tasks);

            return Results.Ok(new
            {
                tenantId,
                tenantDisplayName,
                rangeLabel,
                generatedAtUtc = DateTime.UtcNow,
                statistics,
                crmPipeline = new
                {
                    totalCustomers = customers.Count,
                    totalVehicles = vehicles.Count,
                    totalInquiries = inquiries.Count,
                    convertedInquiries = convertedInq,
                    inquiryConversionPct = inqConvPct,
                    totalAppointments = appointments.Count,
                    checkedInAppointments = appointments.Count(a => a.Status is "Checked-In" or "Completed")
                },
                overview = new
                {
                    totalJobOrders = jobs.Count,
                    activeJobOrders = activeJobs.Count,
                    completedJobOrders = completedJobs.Count,
                    cancelledJobOrders = cancelledJobs,
                    jobsByStage = stageCounts
                },
                workshopExecution = new
                {
                    totalTasks,
                    completedTasks = doneTasks,
                    pendingOrOngoingTasks = totalTasks - doneTasks,
                    taskCompletionPercentage = taskPct,
                    averageTurnaroundHours = avgTurnaround
                },
                financialSummary = new
                {
                    totalEstimatedActive = totalBilled,
                    grossCollections = totalPaid,
                    refundsIssued = totalRefunded,
                    netCollections,
                    outstandingReceivables = outstandingBalance,
                    totalInsuranceClaims = claims.Count,
                    approvedInsuranceClaims = claims.Count(c => c.Status == "Approved"),
                    approvedInsurerCoverage = claims.Where(c => c.Status == "Approved").Sum(c => c.InsurerResponsibility)
                },
                loyaltyAndExperience = new
                {
                    activePromotions = promos.Count(p => p.IsActive),
                    promoRedemptions = redemptions.Count,
                    totalPromoDiscounts = redemptions.Sum(r => r.DiscountAmount),
                    feedbackCount = feedbacks.Count,
                    averageCsatScore = avgCsat,
                    openComplaints,
                    totalComplaints = complaints.Count
                },
                workforce = new
                {
                    activeStaffCount = staffCount,
                    activeBranchesCount = branchCount
                }
            });
        });

        crm.MapGet("/financial-summary", async (TenantCrmDbContext db) =>
        {
            var payments = await db.Payments.AsNoTracking().ToListAsync();
            var refunds = await db.Refunds.AsNoTracking().ToListAsync();

            var validPayments = payments.Where(p => !p.IsVoided).ToList();
            var voidedPayments = payments.Where(p => p.IsVoided).ToList();

            var methodTotals = validPayments
                .GroupBy(p => p.PaymentMethod)
                .ToDictionary(g => g.Key, g => g.Sum(p => p.AmountPaid));

            var typeTotals = validPayments
                .GroupBy(p => p.PaymentType)
                .ToDictionary(g => g.Key, g => g.Sum(p => p.AmountPaid));

            decimal gross = validPayments.Sum(p => p.AmountPaid);
            decimal refunded = refunds.Sum(r => r.Amount);
            decimal net = Math.Max(0m, gross - refunded);

            return Results.Ok(new
            {
                grossCollections = gross,
                refundsTotal = refunded,
                netRevenue = net,
                validPaymentCount = validPayments.Count,
                voidedPaymentCount = voidedPayments.Count,
                collectionsByMethod = methodTotals,
                collectionsByType = typeTotals,
                refundCount = refunds.Count
            });
        });

        crm.MapGet("/workshop-performance", async (TenantCrmDbContext db) =>
        {
            var jobs = await db.JobOrders.AsNoTracking().ToListAsync();
            var tasks = await db.JobTasks.AsNoTracking().ToListAsync();

            var mechanicWorkload = jobs
                .Where(j => !string.IsNullOrWhiteSpace(j.AssignedMechanic))
                .GroupBy(j => j.AssignedMechanic!)
                .ToDictionary(g => g.Key, g => new
                {
                    totalJobsAssigned = g.Count(),
                    activeJobs = g.Count(j => j.Status is "In Queue" or "In Progress" or "QA Checking"),
                    completedJobs = g.Count(j => j.Status is "Completed" or "Released")
                });

            var taskStatusBreakdown = tasks
                .GroupBy(t => t.Status)
                .ToDictionary(g => g.Key, g => g.Count());

            return Results.Ok(new
            {
                mechanicWorkload,
                taskStatusBreakdown,
                activeTaskCount = tasks.Count(t => t.Status is "Pending" or "Ongoing"),
                completedTaskCount = tasks.Count(t => t.Status is "Done" or "Completed")
            });
        });
    }
}
