#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using crm.domain.entities;
using CRM.infrastructure.data;
using Microsoft.EntityFrameworkCore;

namespace CRM.infrastructure.services;

public sealed record ReadinessResult(
    bool IsPermitted,
    IReadOnlyList<string> SatisfiedRequirements,
    IReadOnlyList<string> MissingRequirements,
    string Message
)
{
    public static ReadinessResult Allowed(string message, IEnumerable<string>? satisfied = null)
        => new(true, (satisfied ?? Array.Empty<string>()).ToList(), Array.Empty<string>(), message);

    public static ReadinessResult Denied(string message, IEnumerable<string>? missing = null, IEnumerable<string>? satisfied = null)
        => new(false, (satisfied ?? Array.Empty<string>()).ToList(), (missing ?? new[] { message }).ToList(), message);
}

public sealed record TaskProgressSummary(
    int TotalTasks,
    int CompletedTasks,
    int OngoingTasks,
    int PendingTasks,
    int AttentionTasks,
    decimal CompletionPercentage,
    string DisplayText
);

public static class WorkshopReadinessService
{
    public static TaskProgressSummary CalculateTaskProgress(IEnumerable<JobTask>? tasks)
    {
        if (tasks == null)
            return new TaskProgressSummary(0, 0, 0, 0, 0, 0m, "0/0 tasks completed (0%)");

        var taskList = tasks.Where(t => t.Status != "Cancelled" && t.Status != "Withdrawn").ToList();
        int total = taskList.Count;
        int completed = taskList.Count(t => t.Status is "Done" or "Completed");
        int ongoing = taskList.Count(t => t.Status is "Ongoing" or "In Progress");
        int pending = taskList.Count(t => t.Status is "Pending");
        int attention = taskList.Count(t => t.Status is "Rework" or "Failed" or "Rejected");

        decimal pct = total == 0 ? 0m : Math.Round((decimal)completed / total * 100m, 1, MidpointRounding.AwayFromZero);
        string text = total == 0
            ? "No service tasks assigned"
            : $"{completed}/{total} tasks done ({pct:0.#}%)";

        return new TaskProgressSummary(total, completed, ongoing, pending, attention, pct, text);
    }

    public sealed record TermsAcceptanceEvidence(
        int JobOrderId,
        string Version,
        string? PolicyTitle,
        string? PolicyContentHash,
        string CustomerName,
        string AcceptanceMethod,
        string Actor,
        DateTime AcceptedAtUtc,
        string? Notes,
        string RawChanges);

    public static bool TryParseTermsAcceptanceEvidence(
        string? changesJson,
        int expectedJobOrderId,
        string defaultActor,
        DateTime defaultOccurredAtUtc,
        out TermsAcceptanceEvidence? evidence)
    {
        evidence = null;
        if (string.IsNullOrWhiteSpace(changesJson))
            return false;

        try
        {
            using var doc = System.Text.Json.JsonDocument.Parse(changesJson);
            var root = doc.RootElement;
            if (root.ValueKind != System.Text.Json.JsonValueKind.Object)
                return false;

            if (!TryGetIntProperty(root, "jobOrderId", "JobOrderId", out int parsedJobId) || parsedJobId != expectedJobOrderId)
                return false;

            if (!TryGetBoolProperty(root, "customerAcknowledged", "CustomerAcknowledged", out bool acknowledged) || !acknowledged)
                return false;

            string? version = GetStringProperty(root, "version", "Version");
            if (string.IsNullOrWhiteSpace(version))
                return false;

            string? policyTitle = GetStringProperty(root, "policyTitle", "PolicyTitle");
            string? policyContentHash = GetStringProperty(root, "policyContentHash", "PolicyContentHash");
            string customerName = GetStringProperty(root, "customerName", "CustomerName") ?? "Customer";
            string method = GetStringProperty(root, "acceptanceMethod", "AcceptanceMethod") ?? "Digital Intake Form";
            string actor = GetStringProperty(root, "actor", "Actor") ?? defaultActor;
            string? notes = GetStringProperty(root, "notes", "Notes");
            DateTime acceptedAtUtc = defaultOccurredAtUtc;
            if (root.TryGetProperty("acceptedAtUtc", out var dtProp) && dtProp.TryGetDateTime(out var parsedDt))
                acceptedAtUtc = parsedDt;

            evidence = new TermsAcceptanceEvidence(
                parsedJobId,
                version.Trim(),
                policyTitle,
                policyContentHash,
                customerName,
                method,
                actor,
                acceptedAtUtc,
                notes,
                changesJson);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static bool TryGetIntProperty(System.Text.Json.JsonElement root, string name1, string name2, out int value)
    {
        if (root.TryGetProperty(name1, out var p1) && p1.TryGetInt32(out value)) return true;
        if (root.TryGetProperty(name2, out var p2) && p2.TryGetInt32(out value)) return true;
        value = 0;
        return false;
    }

    private static bool TryGetBoolProperty(System.Text.Json.JsonElement root, string name1, string name2, out bool value)
    {
        if (root.TryGetProperty(name1, out var p1) && (p1.ValueKind == System.Text.Json.JsonValueKind.True || p1.ValueKind == System.Text.Json.JsonValueKind.False))
        {
            value = p1.GetBoolean();
            return true;
        }
        if (root.TryGetProperty(name2, out var p2) && (p2.ValueKind == System.Text.Json.JsonValueKind.True || p2.ValueKind == System.Text.Json.JsonValueKind.False))
        {
            value = p2.GetBoolean();
            return true;
        }
        value = false;
        return false;
    }

    private static string? GetStringProperty(System.Text.Json.JsonElement root, string name1, string name2)
    {
        if (root.TryGetProperty(name1, out var p1) && p1.ValueKind == System.Text.Json.JsonValueKind.String) return p1.GetString();
        if (root.TryGetProperty(name2, out var p2) && p2.ValueKind == System.Text.Json.JsonValueKind.String) return p2.GetString();
        return null;
    }

    public static List<TermsAcceptanceEvidence> GetTermsAcceptancesForJob(TenantCrmDbContext tc, int jobOrderId)
    {
        var entries = tc.AuditEntries.AsNoTracking()
            .Where(a => a.EntityType == "JobOrder" && a.Action == "TermsAcceptance")
            .OrderByDescending(a => a.OccurredAtUtc)
            .Select(a => new { a.Changes, a.Actor, a.OccurredAtUtc })
            .ToList();

        var results = new List<TermsAcceptanceEvidence>();
        foreach (var entry in entries)
        {
            if (TryParseTermsAcceptanceEvidence(entry.Changes, jobOrderId, entry.Actor, entry.OccurredAtUtc, out var ev) && ev != null)
                results.Add(ev);
        }
        return results;
    }

    public static (bool Accepted, string? Version) GetTermsAcceptanceInfo(DbContext db, JobOrder job)
    {
        if (db is TenantCrmDbContext tc)
        {
            var latest = GetTermsAcceptancesForJob(tc, job.JobOrderId).FirstOrDefault();
            return latest != null ? (true, latest.Version) : (false, null);
        }

        if (db is MasterCrmDbContext mc)
        {
            var entries = mc.AuditEntries.AsNoTracking()
                .Where(a => a.EntityType == "JobOrder" && a.Action == "TermsAcceptance")
                .OrderByDescending(a => a.OccurredAtUtc)
                .ToList();
            foreach (var entry in entries)
            {
                if (TryParseTermsAcceptanceEvidence(entry.Changes, job.JobOrderId, entry.Actor, entry.OccurredAtUtc, out var ev) && ev != null)
                    return (true, ev.Version);
            }
        }

        return (false, null);
    }

    public static ReadinessResult EvaluateStartWork(DbContext db, JobOrder job, bool requireTermsAcceptance = false)
    {
        var satisfied = new List<string>();
        var missing = new List<string>();

        if (job.Status != "In Queue")
            missing.Add($"Current stage is '{job.Status}'. Only 'In Queue' jobs can be started.");
        else
            satisfied.Add("Stage is In Queue");

        if (IsJobPendingCancellation(db, job.JobOrderId))
            missing.Add("Job has an active cancellation request pending review.");
        else
            satisfied.Add("No pending cancellation request");

        if (!job.CustomerId.HasValue || !db.Set<Customer>().Any(c => c.CustomerId == job.CustomerId.Value && c.IsActive))
            missing.Add("Valid active customer is required.");
        else
            satisfied.Add("Customer is active");

        decimal cost = job.TotalEstimatedCost ?? 0m;
        if (cost <= 0)
            missing.Add("Total estimated cost must be greater than zero before starting work.");
        else
            satisfied.Add($"Estimated cost is ₱{cost:N2}");

        // 50% deposit requirement
        decimal requiredDeposit = decimal.Round(cost * 0.5m, 2, MidpointRounding.AwayFromZero);
        decimal validPaid = db.Set<Payment>()
            .Where(p => p.JobOrderId == job.JobOrderId && !p.IsVoided)
            .Sum(p => (decimal?)p.AmountPaid) ?? 0m;

        decimal refunded = 0m;
        if (db is MasterCrmDbContext mDb)
        {
            refunded = mDb.Refunds
                .Where(r => r.JobOrderId == job.JobOrderId)
                .Sum(r => (decimal?)r.Amount) ?? 0m;
        }
        decimal netPaid = Math.Max(0, validPaid - refunded);

        if (netPaid < requiredDeposit)
            missing.Add($"A 50% deposit of ₱{requiredDeposit:N2} is required before work can start (Net paid: ₱{netPaid:N2}). Remaining deposit: ₱{Math.Max(0, requiredDeposit - netPaid):N2}.");
        else
            satisfied.Add($"50% deposit satisfied (Net paid: ₱{netPaid:N2})");

        if (requireTermsAcceptance)
        {
            var (termsAccepted, termsVer) = GetTermsAcceptanceInfo(db, job);
            if (!termsAccepted)
                missing.Add("Customer terms and conditions acceptance is required before starting work.");
            else
                satisfied.Add($"Terms accepted ({termsVer ?? "v1.0"})");
        }
            satisfied.Add($"Deposit satisfied (Paid: ₱{netPaid:N2} >= ₱{requiredDeposit:N2})");

        // Services & team assignment requirement (supports split task specialists + Lead Mechanic on mixed jobs)
        int taskCount = db.Set<JobTask>().Count(t => t.JobOrderId == job.JobOrderId && t.Status != "Cancelled" && t.Status != "Withdrawn");
        if (taskCount == 0)
        {
            missing.Add("Job must have at least one authorized service task.");
        }
        else
        {
            satisfied.Add($"{taskCount} service task(s) assigned");
            var teamValidation = MechanicEligibilityService.ValidateJobTeamReadiness(db, job);
            if (!teamValidation.IsValid)
                missing.Add(teamValidation.ErrorMessage ?? "An active eligible mechanic or split specialist team must be assigned before work can start.");
            else
                satisfied.Add($"Eligible workshop team assigned: {job.AssignedMechanicDisplay}");
        }

        if (missing.Count > 0)
            return ReadinessResult.Denied(missing[0], missing, satisfied);

        return ReadinessResult.Allowed("All start work requirements are satisfied. Work can begin.", satisfied);
    }

    public static ReadinessResult EvaluateAddService(DbContext db, JobOrder job)
    {
        var satisfied = new List<string>();
        var missing = new List<string>();

        if (job.Status is "Completed" or "Released")
            missing.Add($"Job is {job.Status}. Completed and released jobs cannot accept new services.");
        else if (job.Status == "Cancelled")
            missing.Add("Job is Cancelled. Cancelled jobs cannot accept new services.");
        else
            satisfied.Add($"Job stage '{job.Status}' allows adding services");

        if (IsJobPendingCancellation(db, job.JobOrderId))
            missing.Add("Job has a pending cancellation request. Ordinary processing is suspended.");
        else
            satisfied.Add("No pending cancellation");

        if (missing.Count > 0)
            return ReadinessResult.Denied(missing[0], missing, satisfied);

        return ReadinessResult.Allowed("New services may be added with customer authorization.", satisfied);
    }

    public static ReadinessResult EvaluateAssignMechanic(DbContext db, JobOrder job, string? mechanicUserId = null)
    {
        var satisfied = new List<string>();
        var missing = new List<string>();

        if (job.Status is "Completed" or "Released")
            missing.Add($"Job is {job.Status}. Completed and released jobs cannot be assigned or reassigned.");
        else if (job.Status == "Cancelled")
            missing.Add("Job is Cancelled. Cancelled jobs cannot be reassigned.");
        else
            satisfied.Add($"Job status '{job.Status}' allows mechanic assignment");

        if (IsJobPendingCancellation(db, job.JobOrderId))
            missing.Add("Job has an active cancellation request pending review.");
        else
            satisfied.Add("No pending cancellation");

        if (!string.IsNullOrWhiteSpace(mechanicUserId))
        {
            var validation = MechanicEligibilityService.ValidateAssignment(db, job, mechanicUserId);
            if (!validation.IsValid)
                missing.Add(validation.ErrorMessage ?? "Selected staff member is not eligible.");
            else
                satisfied.Add("Selected mechanic is active, eligible, and specialty-compatible");
        }

        if (missing.Count > 0)
            return ReadinessResult.Denied(missing[0], missing, satisfied);

        return ReadinessResult.Allowed("Mechanic assignment permitted.", satisfied);
    }

    public static ReadinessResult EvaluateReassignMechanic(DbContext db, JobOrder job, string? newMechanicUserId, string? reason)
    {
        var assignCheck = EvaluateAssignMechanic(db, job, newMechanicUserId);
        if (!assignCheck.IsPermitted)
            return assignCheck;

        var satisfied = new List<string>(assignCheck.SatisfiedRequirements);
        var missing = new List<string>();

        if (string.IsNullOrWhiteSpace(reason))
            missing.Add("A mandatory reassignment reason is required to reassign a job order.");
        else
            satisfied.Add("Reassignment reason provided");

        if (string.IsNullOrWhiteSpace(newMechanicUserId))
            missing.Add("Select a replacement mechanic.");
        else if (newMechanicUserId == job.AssignedMechanicUserId)
            missing.Add("The selected mechanic is already assigned to this job.");

        if (missing.Count > 0)
            return ReadinessResult.Denied(missing[0], missing, satisfied);

        return ReadinessResult.Allowed("Mechanic reassignment permitted.", satisfied);
    }

    public static ReadinessResult EvaluateFinalInspection(DbContext db, JobOrder job)
    {
        var satisfied = new List<string>();
        var missing = new List<string>();

        if (job.Status != "In Progress")
            missing.Add($"Job status is '{job.Status}'. Final inspection is conducted only during 'In Progress'.");
        else
            satisfied.Add("Job is In Progress");

        int unfinished = db.Set<JobTask>()
            .Count(t => t.JobOrderId == job.JobOrderId && t.Status != "Done" && t.Status != "Completed" && t.Status != "Cancelled" && t.Status != "Withdrawn");

        if (unfinished > 0)
            missing.Add($"{unfinished} service task(s) still unfinished. Complete all tasks before final inspection.");
        else
            satisfied.Add("All required service tasks are completed");

        if (IsJobPendingCancellation(db, job.JobOrderId))
            missing.Add("Job has a pending cancellation request.");
        else
            satisfied.Add("No pending cancellation");

        if (missing.Count > 0)
            return ReadinessResult.Denied(missing[0], missing, satisfied);

        return ReadinessResult.Allowed("Final quality inspection can be performed and recorded.", satisfied);
    }

    public static ReadinessResult EvaluateCompleteJob(DbContext db, JobOrder job, bool inspectionConfirmed = false)
    {
        var satisfied = new List<string>();
        var missing = new List<string>();

        if (job.Status != "In Progress")
            missing.Add($"Job status is '{job.Status}'. Only 'In Progress' jobs can be completed.");
        else
            satisfied.Add("Job is In Progress");

        int unfinished = db.Set<JobTask>()
            .Count(t => t.JobOrderId == job.JobOrderId && t.Status != "Done" && t.Status != "Completed" && t.Status != "Cancelled" && t.Status != "Withdrawn");

        if (unfinished > 0)
            missing.Add($"{unfinished} service task(s) still unfinished. All tasks must be completed first.");
        else
            satisfied.Add("All required service tasks are completed");

        if (IsJobPendingCancellation(db, job.JobOrderId))
            missing.Add("Job has an active cancellation request pending review.");
        else
            satisfied.Add("No pending cancellation");

        if (missing.Count > 0)
            return ReadinessResult.Denied(missing[0], missing, satisfied);

        return ReadinessResult.Allowed("Job is ready for completion.", satisfied);
    }

    public static ReadinessResult EvaluateReleaseVehicle(DbContext db, JobOrder job)
    {
        var satisfied = new List<string>();
        var missing = new List<string>();

        if (job.Status != "Completed")
            missing.Add($"Job status is '{job.Status}'. Vehicles can only be released after the job is 'Completed'.");
        else
            satisfied.Add("Job status is Completed");

        decimal cost = job.TotalEstimatedCost ?? 0m;
        if (cost <= 0)
            missing.Add("A valid total estimated cost must be recorded before releasing the vehicle.");
        else
            satisfied.Add($"Estimated total cost is ₱{cost:N2}");

        decimal validPaid = db.Set<Payment>()
            .Where(p => p.JobOrderId == job.JobOrderId && !p.IsVoided)
            .Sum(p => (decimal?)p.AmountPaid) ?? 0m;

        decimal refunded = 0m;
        if (db is MasterCrmDbContext mDb)
        {
            refunded = mDb.Refunds
                .Where(r => r.JobOrderId == job.JobOrderId)
                .Sum(r => (decimal?)r.Amount) ?? 0m;
        }
        decimal netPaid = Math.Max(0, validPaid - refunded);
        decimal balance = Math.Max(0, cost - netPaid);

        if (balance > 0)
            missing.Add($"Release blocked: Outstanding balance of ₱{balance:N2} must be fully settled before vehicle release (Net paid: ₱{netPaid:N2} of ₱{cost:N2}).");
        else
            satisfied.Add($"Balance fully settled (Net paid: ₱{netPaid:N2} of ₱{cost:N2})");

        if (IsJobPendingCancellation(db, job.JobOrderId))
            missing.Add("Job has an active cancellation request.");
        else
            satisfied.Add("No pending cancellation");

        if (missing.Count > 0)
            return ReadinessResult.Denied(missing[0], missing, satisfied);

        return ReadinessResult.Allowed("Vehicle is fully paid and ready for release to customer.", satisfied);
    }

    public static ReadinessResult EvaluateReceivePayment(DbContext db, JobOrder job, decimal amountToPay = 0m)
    {
        var satisfied = new List<string>();
        var missing = new List<string>();

        if (job.Status == "Cancelled")
            missing.Add("Job is Cancelled. Cancelled jobs cannot accept ordinary payments.");
        else
            satisfied.Add($"Job status '{job.Status}' accepts payments");

        if (IsJobPendingCancellation(db, job.JobOrderId))
            missing.Add("Job has a pending cancellation request. Payment collection is suspended.");
        else
            satisfied.Add("No pending cancellation");

        decimal cost = job.TotalEstimatedCost ?? 0m;
        if (cost <= 0)
            missing.Add("Estimated cost must be set on the job order before recording payments.");
        else
            satisfied.Add($"Estimated cost is ₱{cost:N2}");

        if (missing.Count > 0)
            return ReadinessResult.Denied(missing[0], missing, satisfied);

        return ReadinessResult.Allowed("Payment can be recorded.", satisfied);
    }

    public static ReadinessResult EvaluateCancelJob(DbContext db, JobOrder job)
    {
        var satisfied = new List<string>();
        var missing = new List<string>();

        if (job.Status is "Completed" or "Released")
            missing.Add($"Job is already {job.Status}. Completed or released jobs cannot be cancelled.");
        else if (job.Status == "Cancelled")
            missing.Add("Job is already Cancelled.");
        else
            satisfied.Add($"Job status '{job.Status}' permits cancellation");

        if (missing.Count > 0)
            return ReadinessResult.Denied(missing[0], missing, satisfied);

        decimal paid = db.Set<Payment>()
            .Where(p => p.JobOrderId == job.JobOrderId && !p.IsVoided)
            .Sum(p => (decimal?)p.AmountPaid) ?? 0m;

        if (job.Status == "In Queue" && paid == 0)
            return ReadinessResult.Allowed("Eligible for direct cancellation (Unpaid In-Queue job).", satisfied);

        return ReadinessResult.Allowed($"Requires cancellation and refund review (Status: {job.Status}, Paid: ₱{paid:N2}).", satisfied);
    }

    public static ReadinessResult EvaluateArchive(DbContext db, JobOrder job, string? reason = null)
    {
        var satisfied = new List<string>();
        var missing = new List<string>();

        // Archive eligibility:
        // Eligible: Released (with zero balance) OR Cancelled (with completed financial resolution)
        // Prohibited: In Queue, In Progress, Completed (unreleased), pending cancellation, pending refund, unresolved balance
        if (job.Status is "In Queue" or "In Progress")
        {
            missing.Add($"Job is {job.Status}. Active workshop transactions cannot be archived. They must complete or cancel through normal workflows.");
        }
        else if (job.Status == "Completed")
        {
            missing.Add("Job is Completed but unreleased. Settle the balance and release the vehicle before archiving.");
        }
        else if (job.Status == "Released")
        {
            decimal cost = job.TotalEstimatedCost ?? 0m;
            decimal validPaid = db.Set<Payment>()
                .Where(p => p.JobOrderId == job.JobOrderId && !p.IsVoided)
                .Sum(p => (decimal?)p.AmountPaid) ?? 0m;
            decimal refunded = 0m;
            if (db is MasterCrmDbContext mDb)
            {
                refunded = mDb.Refunds.Where(r => r.JobOrderId == job.JobOrderId).Sum(r => (decimal?)r.Amount) ?? 0m;
            }
            decimal netPaid = Math.Max(0, validPaid - refunded);
            if (cost > 0 && netPaid < cost)
            {
                missing.Add($"Released job has an unsettled balance of ₱{cost - netPaid:N2}. Unresolved financial obligations block archival.");
            }
            else
            {
                satisfied.Add("Job is Released with settled balance");
            }
        }
        else if (job.Status == "Cancelled")
        {
            if (IsJobPendingCancellation(db, job.JobOrderId))
            {
                missing.Add("Job has an unresolved cancellation review or pending refund. Complete financial resolution before archiving.");
            }
            else
            {
                satisfied.Add("Job is Cancelled with resolved financial obligations");
            }
        }
        else
        {
            missing.Add($"Operational status '{job.Status}' is not eligible for archiving.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            missing.Add("A mandatory archive reason is required.");
        }
        else
        {
            satisfied.Add("Archive reason provided");
        }

        if (missing.Count > 0)
            return ReadinessResult.Denied(missing[0], missing, satisfied);

        return ReadinessResult.Allowed("Job Order is eligible for archiving.", satisfied);
    }

    public static ReadinessResult EvaluateRestore(DbContext db, JobOrder job, string? reason = null)
    {
        var satisfied = new List<string>();
        var missing = new List<string>();

        if (string.IsNullOrWhiteSpace(reason))
            missing.Add("A mandatory restoration reason is required.");
        else
            satisfied.Add("Restoration reason provided");

        if (missing.Count > 0)
            return ReadinessResult.Denied(missing[0], missing, satisfied);

        return ReadinessResult.Allowed("Job Order is eligible for restoration to active view.", satisfied);
    }

    public static bool IsJobPendingCancellation(DbContext db, int jobOrderId)
    {
        if (db is not MasterCrmDbContext mDb) return false;

        return mDb.JobCancellationRequests.Local.Any(r => r.JobOrderId == jobOrderId && (r.Status == "Pending Review" || r.Status == "Requires Information" || r.Status == "Approved" || r.Status == "Pending Refund"))
            || (!mDb.JobCancellationRequests.Local.Any(r => r.JobOrderId == jobOrderId && (r.Status == "Completed" || r.Status == "Rejected" || r.Status == "Withdrawn"))
                && mDb.JobCancellationRequests.Any(r => r.JobOrderId == jobOrderId && (r.Status == "Pending Review" || r.Status == "Requires Information" || r.Status == "Approved" || r.Status == "Pending Refund")));
    }

    public sealed record FinancialSettlementSnapshot(
        decimal NetPaid,
        decimal TotalPaid,
        decimal TotalVoided,
        decimal TotalRefunded,
        decimal RequiredDeposit,
        decimal RemainingDeposit,
        bool DepositSatisfied,
        bool HasDepositDeficiency,
        int UnknownPurposePaymentCount,
        decimal? CollectibleBalance,
        bool HasUnresolvedCancellation,
        string SettlementStatus);

    public sealed record JobReadinessDetailSnapshot(
        bool CanAdvanceStage,
        ReadinessResult StartWorkReadiness,
        bool HasTimestampAnomaly,
        decimal? CollectibleBalance);

    public static FinancialSettlementSnapshot EvaluateFinancialSettlement(DbContext db, JobOrder job)
    {
        var payments = db.Set<Payment>().AsNoTracking()
            .Where(p => p.JobOrderId == job.JobOrderId)
            .ToList();

        var validPayments = payments.Where(p => !p.IsVoided).ToList();
        var voidedPayments = payments.Where(p => p.IsVoided).ToList();

        decimal totalPaid = validPayments.Sum(p => p.AmountPaid);
        decimal totalVoided = voidedPayments.Sum(p => p.AmountPaid);
        int unknownPurposeCount = validPayments.Count(p =>
            string.Equals(p.PaymentPurpose, "Unknown", StringComparison.OrdinalIgnoreCase));

        decimal totalRefunded = db.Set<Refund>().AsNoTracking()
            .Where(r => r.JobOrderId == job.JobOrderId)
            .Sum(r => (decimal?)r.Amount) ?? 0m;

        decimal netPaid = Math.Max(0m, totalPaid - totalRefunded);
        decimal rawCost = job.TotalEstimatedCost ?? 0m;
        decimal promoDiscount = db is TenantCrmDbContext tdb && !tdb.IsLegacyPrototypeTenantA
            ? db.Set<PromotionRedemption>().AsNoTracking()
                .Where(r => r.JobOrderId == job.JobOrderId)
                .Sum(r => (decimal?)r.DiscountAmount) ?? 0m
            : 0m;
        decimal cost = Math.Max(0m, rawCost - promoDiscount);
        decimal requiredDeposit = cost > 0m
            ? decimal.Round(cost * 0.5m, 2, MidpointRounding.AwayFromZero)
            : 0m;
        decimal remainingDeposit = Math.Max(0m, requiredDeposit - netPaid);
        bool depositSatisfied = cost <= 0m || netPaid >= requiredDeposit;
        bool hasDepositDeficiency = job.Status is "In Progress" or "Completed" && !depositSatisfied;

        if (job.Status == "Cancelled")
        {
            var completedCancel = db.Set<JobCancellationRequest>().AsNoTracking()
                .Where(r => r.JobOrderId == job.JobOrderId && r.Status == "Completed")
                .OrderByDescending(r => r.RequestId)
                .FirstOrDefault();

            if (completedCancel != null)
            {
                decimal collectible = Math.Max(0m, completedCancel.IncurredCharges - netPaid);
                string cancStatus = collectible > 0m ? "Cancelled — Balance Due" : "Cancelled — Settled";
                return new FinancialSettlementSnapshot(
                    netPaid, totalPaid, totalVoided, totalRefunded,
                    requiredDeposit, remainingDeposit, depositSatisfied, hasDepositDeficiency,
                    unknownPurposeCount, collectible, false, cancStatus);
            }

            if (netPaid > 0m || IsJobPendingCancellation(db, job.JobOrderId))
            {
                return new FinancialSettlementSnapshot(
                    netPaid, totalPaid, totalVoided, totalRefunded,
                    requiredDeposit, remainingDeposit, depositSatisfied, hasDepositDeficiency,
                    unknownPurposeCount, null, true, "Cancelled — Unresolved Settlement");
            }

            return new FinancialSettlementSnapshot(
                netPaid, totalPaid, totalVoided, totalRefunded,
                requiredDeposit, remainingDeposit, depositSatisfied, hasDepositDeficiency,
                unknownPurposeCount, 0m, false, "Cancelled — Settled");
        }

        decimal activeCollectible = Math.Max(0m, cost - netPaid);
        string activeStatus = cost > 0m && netPaid >= cost
            ? "Paid in Full"
            : (depositSatisfied && netPaid > 0m ? "Deposit Paid" : "Unpaid");

        return new FinancialSettlementSnapshot(
            netPaid, totalPaid, totalVoided, totalRefunded,
            requiredDeposit, remainingDeposit, depositSatisfied, hasDepositDeficiency,
            unknownPurposeCount, activeCollectible, false, activeStatus);
    }

    public static JobReadinessDetailSnapshot EvaluateJobReadinessDetail(DbContext db, JobOrder job)
    {
        var startWorkReadiness = EvaluateStartWork(db, job, requireTermsAcceptance: false);
        ReadinessResult active = job.Status switch
        {
            "In Queue" => startWorkReadiness,
            "In Progress" => EvaluateCompleteJob(db, job),
            "Completed" => EvaluateReleaseVehicle(db, job),
            _ => ReadinessResult.Denied($"Stage '{job.Status}' cannot advance further.")
        };

        var settlement = EvaluateFinancialSettlement(db, job);
        bool hasTimestampAnomaly =
            (job.Status == "In Queue" && job.StartedAt != default) ||
            (job.Status == "In Progress" && job.StartedAt == default);

        return new JobReadinessDetailSnapshot(
            active.IsPermitted,
            startWorkReadiness,
            hasTimestampAnomaly,
            settlement.CollectibleBalance);
    }
}
