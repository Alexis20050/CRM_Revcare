using System.Security.Claims;
using System.Text.Json;
using crm.domain.entities;
using CRM.infrastructure.data;
using Microsoft.EntityFrameworkCore;

namespace CRM.api;

public static class InsuranceEndpoints
{
    public static void MapInsuranceEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/crm/insurance").RequireAuthorization("TenantOperations");

        // List claims
        group.MapGet("", async (int? customerId, int? jobOrderId, string? status, TenantCrmDbContext db, ClaimsPrincipal user) =>
        {
            var claims = await GetEnrichedClaimsAsync(db, user, customerId, jobOrderId, status);
            return Results.Ok(claims);
        });

        // Get claim by reference
        group.MapGet("/{claimRef}", async (string claimRef, TenantCrmDbContext db, ClaimsPrincipal user) =>
        {
            var claims = await GetEnrichedClaimsAsync(db, user);
            var claim = claims.FirstOrDefault(c => string.Equals(c.ClaimReference, claimRef.Trim(), StringComparison.OrdinalIgnoreCase));
            if (claim == null) return Results.NotFound(new { error = $"Insurance claim '{claimRef}' not found." });

            return Results.Ok(claim);
        });

        // Create new insurance claim
        group.MapPost("", async (InsuranceClaimCreateRequest request, TenantCrmDbContext db, ClaimsPrincipal user) =>
        {
            if (string.IsNullOrWhiteSpace(request.ProviderName))
                return Results.BadRequest(new { error = "Insurance provider name is required." });
            if (string.IsNullOrWhiteSpace(request.ClaimReference))
                return Results.BadRequest(new { error = "Claim or authorization reference is required." });
            if (request.JobOrderId <= 0)
                return Results.BadRequest(new { error = "Valid JobOrderId is required." });
            if (request.RequestedCoverage.HasValue && request.RequestedCoverage.Value <= 0m)
                return Results.BadRequest(new { error = "Requested coverage amount must be greater than zero." });
            if (request.CustomerDeductible.HasValue && request.CustomerDeductible.Value < 0m)
                return Results.BadRequest(new { error = "Customer deductible cannot be negative." });

            var jobQuery = db.JobOrders.AsQueryable();
            if (!db.IsLegacyPrototypeTenantA)
                jobQuery = jobQuery.Include(j => j.Vehicle);
            var job = await jobQuery.FirstOrDefaultAsync(j => j.JobOrderId == request.JobOrderId);
            if (job == null) return Results.NotFound(new { error = $"Job Order #{request.JobOrderId} not found." });

            int? userBranchId = TenantPermissions.GetUserBranchId(user);
            if (!db.IsLegacyPrototypeTenantA && userBranchId.HasValue && job.BranchId.HasValue && job.BranchId.Value != userBranchId.Value)
                return Results.Forbid();

            if (string.Equals(job.Status, "Cancelled", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(job.Status, "Released", StringComparison.OrdinalIgnoreCase))
                return Results.Conflict(new { error = $"Cannot file an insurance claim for {job.Status.ToLowerInvariant()} Job Order {RecordReference.JobOrder(job.JobOrderId)}." });

            decimal requestedCov = request.RequestedCoverage ?? job.TotalEstimatedCost ?? 0m;
            if (requestedCov <= 0m)
                return Results.BadRequest(new { error = "Requested coverage amount must be greater than zero." });
            if (job.TotalEstimatedCost.HasValue && job.TotalEstimatedCost.Value > 0m && requestedCov > job.TotalEstimatedCost.Value)
                return Results.BadRequest(new { error = $"Requested coverage (₱{requestedCov:N2}) cannot exceed the Job Order estimate (₱{job.TotalEstimatedCost.Value:N2})." });
            if ((request.CustomerDeductible ?? 0m) > requestedCov)
                return Results.BadRequest(new { error = "Customer deductible cannot exceed requested coverage." });

            var existingEntries = await db.AuditEntries.AsNoTracking()
                .Where(a => a.EntityType == "InsuranceClaim")
                .ToListAsync();
            var existingClaims = ConsolidateClaims(existingEntries);
            if (existingClaims.Any(c => string.Equals(c.ClaimReference, request.ClaimReference.Trim(), StringComparison.OrdinalIgnoreCase)))
                return Results.Conflict(new { error = $"Insurance claim reference '{request.ClaimReference}' already exists." });

            string actorName = user.FindFirstValue(ClaimTypes.Name) ?? user.FindFirstValue(ClaimTypes.NameIdentifier) ?? db.AuditActor;

            var claim = new InsuranceClaimRecord(
                ClaimReference: request.ClaimReference.Trim().ToUpperInvariant(),
                ProviderName: request.ProviderName.Trim(),
                JobOrderId: request.JobOrderId,
                CustomerId: job.CustomerId ?? 0,
                VehicleId: job.VehicleId ?? 0,
                EstimateId: job.ApprovedEstimateId,
                Status: "Pending",
                RequestedCoverage: requestedCov,
                ApprovedCoverage: 0m,
                CustomerResponsibility: request.CustomerDeductible ?? 0m,
                InsurerResponsibility: 0m,
                ActualReceivedPayments: 0m,
                Notes: request.Notes?.Trim() ?? "",
                ApprovalReference: null,
                ReviewedBy: null,
                ReviewedAtUtc: null,
                CreatedAtUtc: DateTime.UtcNow
            );

            db.AuditEntries.Add(new AuditEntry
            {
                OccurredAtUtc = DateTime.UtcNow,
                Actor = actorName,
                BranchId = TenantPermissions.ResolveOriginBranchId(user, parentBranchId: job.BranchId),
                EntityType = "InsuranceClaim",
                Action = "Created",
                Changes = JsonSerializer.Serialize(claim)
            });

            await db.SaveChangesAsync();
            return Results.Created($"/crm/insurance/{claim.ClaimReference}", claim);
        });

        // Approve insurance claim
        group.MapPost("/{claimRef}/approve", async (string claimRef, InsuranceApprovalRequest request, TenantCrmDbContext db, ClaimsPrincipal user) =>
        {
            var entries = await db.AuditEntries.AsNoTracking()
                .Where(a => a.EntityType == "InsuranceClaim")
                .OrderBy(a => a.AuditEntryId)
                .ToListAsync();

            var claims = ConsolidateClaims(entries);
            var claim = claims.FirstOrDefault(c => string.Equals(c.ClaimReference, claimRef.Trim(), StringComparison.OrdinalIgnoreCase));
            if (claim == null) return Results.NotFound(new { error = $"Insurance claim '{claimRef}' not found." });

            var job = await db.JobOrders.AsNoTracking().FirstOrDefaultAsync(j => j.JobOrderId == claim.JobOrderId);
            if (job == null) return Results.NotFound(new { error = $"Job Order #{claim.JobOrderId} not found." });

            int? userBranchId = TenantPermissions.GetUserBranchId(user);
            if (!db.IsLegacyPrototypeTenantA && userBranchId.HasValue && job.BranchId.HasValue && job.BranchId.Value != userBranchId.Value)
                return Results.Forbid();

            if (string.Equals(job.Status, "Cancelled", StringComparison.OrdinalIgnoreCase))
                return Results.Conflict(new { error = $"Cannot approve an insurance claim on cancelled Job Order {RecordReference.JobOrder(job.JobOrderId)}." });

            if (claim.Status == "Approved")
                return Results.BadRequest(new { error = "Claim is already approved." });
            if (claim.Status == "Declined")
                return Results.Conflict(new { error = "Declined claim cannot be approved." });

            if (request.ApprovedCoverage <= 0m)
                return Results.BadRequest(new { error = "Approved coverage amount must be greater than zero." });
            if (request.CustomerResponsibility < 0m)
                return Results.BadRequest(new { error = "Customer responsibility cannot be negative." });

            decimal customerResp = request.CustomerResponsibility >= 0m ? request.CustomerResponsibility : claim.CustomerResponsibility;
            decimal insurerResp = Math.Max(0m, request.ApprovedCoverage - customerResp);

            string actorName = user.FindFirstValue(ClaimTypes.Name) ?? user.FindFirstValue(ClaimTypes.NameIdentifier) ?? db.AuditActor;

            var updated = claim with
            {
                Status = "Approved",
                ApprovedCoverage = request.ApprovedCoverage,
                CustomerResponsibility = customerResp,
                InsurerResponsibility = insurerResp,
                ApprovalReference = request.ApprovalReference?.Trim() ?? claimRef,
                ReviewedBy = actorName,
                ReviewedAtUtc = DateTime.UtcNow,
                Notes = string.IsNullOrWhiteSpace(request.Notes) ? claim.Notes : $"{claim.Notes} | Approval: {request.Notes.Trim()}".Trim()
            };

            // Non-negotiable rule: Insurance approval NEVER creates a Payment or alters JobOrder.TotalPaid
            db.AuditEntries.Add(new AuditEntry
            {
                OccurredAtUtc = DateTime.UtcNow,
                Actor = actorName,
                EntityType = "InsuranceClaim",
                Action = "Approved",
                Changes = JsonSerializer.Serialize(updated)
            });

            await db.SaveChangesAsync();

            decimal received = await db.Payments.AsNoTracking()
                .Where(p => p.JobOrderId == updated.JobOrderId && p.PayerType == "Insurance" && !p.IsVoided)
                .SumAsync(p => p.AmountPaid);

            return Results.Ok(new
            {
                claim = updated with { ActualReceivedPayments = received },
                message = $"Insurance claim '{claimRef}' approved for ₱{request.ApprovedCoverage:N2}. Insurer responsibility: ₱{insurerResp:N2}, Customer deductible: ₱{customerResp:N2}. (Note: Actual funds must be recorded via payment receipt upon remittance.)"
            });
        });

        // Decline insurance claim
        group.MapPost("/{claimRef}/decline", async (string claimRef, InsuranceDeclineRequest request, TenantCrmDbContext db, ClaimsPrincipal user) =>
        {
            if (string.IsNullOrWhiteSpace(request.Reason))
                return Results.BadRequest(new { error = "Reason for declining claim is required." });

            var entries = await db.AuditEntries.AsNoTracking()
                .Where(a => a.EntityType == "InsuranceClaim")
                .OrderBy(a => a.AuditEntryId)
                .ToListAsync();

            var claims = ConsolidateClaims(entries);
            var claim = claims.FirstOrDefault(c => string.Equals(c.ClaimReference, claimRef.Trim(), StringComparison.OrdinalIgnoreCase));
            if (claim == null) return Results.NotFound(new { error = $"Insurance claim '{claimRef}' not found." });

            var job = await db.JobOrders.AsNoTracking().FirstOrDefaultAsync(j => j.JobOrderId == claim.JobOrderId);
            if (job != null)
            {
                int? userBranchId = TenantPermissions.GetUserBranchId(user);
                if (!db.IsLegacyPrototypeTenantA && userBranchId.HasValue && job.BranchId.HasValue && job.BranchId.Value != userBranchId.Value)
                    return Results.Forbid();
            }

            if (claim.Status == "Declined")
                return Results.BadRequest(new { error = "Claim is already declined." });

            decimal received = await db.Payments.AsNoTracking()
                .Where(p => p.JobOrderId == claim.JobOrderId && p.PayerType == "Insurance" && !p.IsVoided)
                .SumAsync(p => p.AmountPaid);
            if (claim.Status == "Approved" && received > 0m)
                return Results.Conflict(new { error = $"Cannot decline claim '{claimRef}' because ₱{received:N2} in insurance payments has already been received." });

            string actorName = user.FindFirstValue(ClaimTypes.Name) ?? user.FindFirstValue(ClaimTypes.NameIdentifier) ?? db.AuditActor;

            var updated = claim with
            {
                Status = "Declined",
                ReviewedBy = actorName,
                ReviewedAtUtc = DateTime.UtcNow,
                Notes = $"{claim.Notes} | Declined: {request.Reason.Trim()}".Trim()
            };

            db.AuditEntries.Add(new AuditEntry
            {
                OccurredAtUtc = DateTime.UtcNow,
                Actor = actorName,
                EntityType = "InsuranceClaim",
                Action = "Declined",
                Changes = JsonSerializer.Serialize(updated)
            });

            await db.SaveChangesAsync();
            return Results.Ok(new { claim = updated, message = $"Insurance claim '{claimRef}' declined: {request.Reason}" });
        });

        // Record received insurance payment
        group.MapPost("/{claimRef}/record-payment", async (string claimRef, InsurancePaymentRecordRequest request, TenantCrmDbContext db, ClaimsPrincipal user) =>
        {
            if (request.AmountPaid <= 0m)
                return Results.BadRequest(new { error = "Payment amount must be greater than zero." });

            Guid submissionId = request.SubmissionId.HasValue && request.SubmissionId.Value != Guid.Empty
                ? request.SubmissionId.Value
                : Guid.NewGuid();

            string method = string.IsNullOrWhiteSpace(request.PaymentMethod) ? "Bank Transfer" : request.PaymentMethod.Trim();

            var entries = await db.AuditEntries.AsNoTracking()
                .Where(a => a.EntityType == "InsuranceClaim")
                .OrderBy(a => a.AuditEntryId)
                .ToListAsync();

            var claims = ConsolidateClaims(entries);
            var claim = claims.FirstOrDefault(c => string.Equals(c.ClaimReference, claimRef.Trim(), StringComparison.OrdinalIgnoreCase));
            if (claim == null) return Results.NotFound(new { error = $"Insurance claim '{claimRef}' not found." });

            var job = await db.JobOrders.Include(j => j.Payments).FirstOrDefaultAsync(j => j.JobOrderId == claim.JobOrderId);
            if (job == null) return Results.NotFound(new { error = $"Job Order #{claim.JobOrderId} not found." });

            int? userBranchId = TenantPermissions.GetUserBranchId(user);
            if (!db.IsLegacyPrototypeTenantA && userBranchId.HasValue && job.BranchId.HasValue && job.BranchId.Value != userBranchId.Value)
                return Results.Forbid();

            var existingPayment = await db.Payments.AsNoTracking().SingleOrDefaultAsync(p => p.SubmissionId == submissionId);
            if (existingPayment != null)
            {
                if (existingPayment.JobOrderId == claim.JobOrderId &&
                    existingPayment.AmountPaid == request.AmountPaid &&
                    existingPayment.PaymentMethod == method &&
                    existingPayment.PayerType == "Insurance")
                {
                    decimal existingTotal = job.Payments.Where(p => p.PayerType == "Insurance" && !p.IsVoided).Sum(p => p.AmountPaid);
                    return Results.Ok(new
                    {
                        message = $"Recorded insurance payment of ₱{request.AmountPaid:N2} for claim '{claim.ClaimReference}'.",
                        paymentId = existingPayment.PaymentId,
                        receiptReference = existingPayment.ReceiptReference,
                        totalInsurerPayments = existingTotal,
                        jobOutstandingBalance = job.OutstandingBalance
                    });
                }

                return Results.Conflict(new { error = "SubmissionId was already used for a different payment." });
            }

            if (string.Equals(job.Status, "Cancelled", StringComparison.OrdinalIgnoreCase))
                return Results.Conflict(new { error = $"Cannot record insurance payment on cancelled Job Order {RecordReference.JobOrder(job.JobOrderId)}." });

            if (claim.Status != "Approved")
                return Results.BadRequest(new { error = $"Cannot record payment against a {claim.Status} claim. Claim must be Approved first." });

            decimal currentReceived = job.Payments.Where(p => p.PayerType == "Insurance" && !p.IsVoided).Sum(p => p.AmountPaid);
            if (currentReceived + request.AmountPaid > claim.ApprovedCoverage)
                return Results.Conflict(new { error = $"Payment of ₱{request.AmountPaid:N2} exceeds approved coverage of ₱{claim.ApprovedCoverage:N2} (Already received: ₱{currentReceived:N2})." });

            decimal jobRemaining = job.OutstandingBalance ?? 0m;
            if (job.TotalEstimatedCost.HasValue && request.AmountPaid > jobRemaining)
                return Results.Conflict(new { error = $"Payment of ₱{request.AmountPaid:N2} exceeds remaining job collectible balance of ₱{jobRemaining:N2}." });

            string actorName = user.FindFirstValue(ClaimTypes.Name) ?? user.FindFirstValue(ClaimTypes.NameIdentifier) ?? db.AuditActor;

            var payment = new Payment
            {
                JobOrderId = claim.JobOrderId,
                AmountPaid = request.AmountPaid,
                PaymentMethod = method,
                PaymentType = "Insurance Settlement",
                PayerType = "Insurance",
                PaymentPurpose = $"Claim {claim.ClaimReference} ({claim.ProviderName})",
                SubmissionId = submissionId,
                BranchId = userBranchId ?? job.BranchId ?? 1,
                CreatedAt = DateTime.UtcNow
            };

            db.Payments.Add(payment);

            db.AuditEntries.Add(new AuditEntry
            {
                OccurredAtUtc = DateTime.UtcNow,
                Actor = actorName,
                EntityType = "InsuranceClaim",
                Action = "PaymentReceived",
                Changes = JsonSerializer.Serialize(new
                {
                    claim.ClaimReference,
                    PaymentAmount = request.AmountPaid,
                    NewTotal = currentReceived + request.AmountPaid,
                    ReferenceNotes = request.ReferenceNotes ?? ""
                })
            });

            await db.SaveChangesAsync();

            return Results.Ok(new
            {
                message = $"Recorded insurance payment of ₱{request.AmountPaid:N2} for claim '{claim.ClaimReference}'.",
                paymentId = payment.PaymentId,
                receiptReference = payment.ReceiptReference,
                totalInsurerPayments = currentReceived + request.AmountPaid,
                jobOutstandingBalance = job.OutstandingBalance
            });
        });
    }

    internal static async Task<List<InsuranceClaimView>> GetEnrichedClaimsAsync(
        TenantCrmDbContext db,
        ClaimsPrincipal user,
        int? customerId = null,
        int? jobOrderId = null,
        string? status = null)
    {
        var entries = await db.AuditEntries.AsNoTracking()
            .Where(a => a.EntityType == "InsuranceClaim")
            .OrderBy(a => a.AuditEntryId)
            .ToListAsync();

        var claims = ConsolidateClaims(entries);

        if (customerId.HasValue && customerId.Value > 0)
            claims = claims.Where(c => c.CustomerId == customerId.Value).ToList();
        if (jobOrderId.HasValue && jobOrderId.Value > 0)
            claims = claims.Where(c => c.JobOrderId == jobOrderId.Value).ToList();
        if (!string.IsNullOrWhiteSpace(status))
            claims = claims.Where(c => string.Equals(c.Status, status.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();

        if (claims.Count == 0)
            return [];

        var jobIds = claims.Select(c => c.JobOrderId).Distinct().ToList();
        var jobsQuery = db.JobOrders.AsNoTracking();
        if (!db.IsLegacyPrototypeTenantA)
            jobsQuery = jobsQuery.Include(j => j.Vehicle);
        var jobs = await jobsQuery
            .Where(j => jobIds.Contains(j.JobOrderId))
            .ToDictionaryAsync(j => j.JobOrderId);

        int? userBranchId = TenantPermissions.GetUserBranchId(user);
        if (!db.IsLegacyPrototypeTenantA && userBranchId.HasValue)
        {
            claims = claims.Where(c => !jobs.TryGetValue(c.JobOrderId, out var j) || !j.BranchId.HasValue || j.BranchId.Value == userBranchId.Value).ToList();
        }

        var custIds = claims.Select(c => c.CustomerId)
            .Concat(jobs.Values.Where(j => j.CustomerId.HasValue).Select(j => j.CustomerId!.Value))
            .Where(id => id > 0)
            .Distinct()
            .ToList();
        var customers = await db.Customers.AsNoTracking()
            .Where(c => custIds.Contains(c.CustomerId))
            .ToDictionaryAsync(c => c.CustomerId);

        var insurancePayments = await db.Payments.AsNoTracking()
            .Where(p => jobIds.Contains(p.JobOrderId) && p.PayerType == "Insurance" && !p.IsVoided)
            .ToListAsync();

        var result = new List<InsuranceClaimView>(claims.Count);
        foreach (var c in claims)
        {
            jobs.TryGetValue(c.JobOrderId, out var job);
            int resolvedCustId = c.CustomerId > 0 ? c.CustomerId : (job?.CustomerId ?? 0);
            customers.TryGetValue(resolvedCustId, out var cust);

            decimal received = insurancePayments.Where(p => p.JobOrderId == c.JobOrderId).Sum(p => p.AmountPaid);
            decimal remaining = c.Status == "Approved" ? Math.Max(0m, c.ApprovedCoverage - received) : 0m;
            string settlementState = c.Status switch
            {
                "Pending" => "Pending Review",
                "Declined" => "Declined",
                "Approved" when received <= 0m => "Approved — Awaiting Remittance",
                "Approved" when remaining > 0m => "Partially Remitted",
                "Approved" => "Settled",
                _ => c.Status
            };

            result.Add(new InsuranceClaimView(
                ClaimReference: c.ClaimReference,
                ProviderName: c.ProviderName,
                JobOrderId: c.JobOrderId,
                JobReference: RecordReference.JobOrder(c.JobOrderId),
                JobStatus: job?.Status ?? "Unknown",
                TotalEstimatedCost: job?.TotalEstimatedCost,
                CustomerId: resolvedCustId,
                CustomerName: cust?.FullName ?? "Walk-in / Unlinked",
                CustomerContact: cust?.ContactNumber ?? "Not recorded",
                VehicleId: c.VehicleId > 0 ? c.VehicleId : (job?.VehicleId ?? 0),
                VehicleDisplay: job?.VehicleDisplay ?? "Vehicle not recorded",
                EstimateId: c.EstimateId,
                Status: c.Status,
                SettlementState: settlementState,
                RequestedCoverage: c.RequestedCoverage,
                ApprovedCoverage: c.ApprovedCoverage,
                CustomerResponsibility: c.CustomerResponsibility,
                InsurerResponsibility: c.InsurerResponsibility,
                ActualReceivedPayments: received,
                RemainingCoverage: remaining,
                Notes: c.Notes,
                ApprovalReference: c.ApprovalReference,
                ReviewedBy: c.ReviewedBy,
                ReviewedAtUtc: c.ReviewedAtUtc,
                CreatedAtUtc: c.CreatedAtUtc
            ));
        }

        return result;
    }

    internal static List<InsuranceClaimRecord> ConsolidateClaims(List<AuditEntry> entries)
    {
        var dict = new Dictionary<string, InsuranceClaimRecord>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in entries)
        {
            if (entry.Action is not ("Created" or "Approved" or "Declined") || string.IsNullOrWhiteSpace(entry.Changes)) continue;
            try
            {
                var record = JsonSerializer.Deserialize<InsuranceClaimRecord>(entry.Changes);
                if (record != null && !string.IsNullOrWhiteSpace(record.ClaimReference))
                {
                    dict[record.ClaimReference] = record;
                }
            }
            catch { }
        }
        return dict.Values.OrderByDescending(c => c.CreatedAtUtc).ToList();
    }
}
