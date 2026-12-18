#nullable enable
using System.Security.Claims;
using crm.domain.entities;
using CRM.infrastructure.data;
using CRM.infrastructure.services;
using Microsoft.EntityFrameworkCore;

namespace CRM.api;

public static class AppointmentEndpoints
{
    public static void MapAppointmentEndpoints(this WebApplication app)
    {
        var crm = app.MapGroup("/crm/appointments").RequireAuthorization("TenantOperations");

        crm.MapGet("", async (string? status, TenantCrmDbContext db, PlatformMasterDbContext master, ClaimsPrincipal user) =>
        {
            if (db.UseLegacyCatalogTables)
                return Results.Ok(Array.Empty<Appointment>());

            // Auto-reconcile Checked-In appointments whose linked Job Order has already Completed/Released/Cancelled
            var checkedInWithJob = await db.Appointments
                .Where(a => a.IsActive && a.Status == "Checked-In" && a.ConvertedJobOrderId != null)
                .ToListAsync();
            if (checkedInWithJob.Count > 0)
            {
                var linkedJobIds = checkedInWithJob.Select(a => a.ConvertedJobOrderId!.Value).Distinct().ToList();
                var jobStates = await db.JobOrders.AsNoTracking()
                    .Where(j => linkedJobIds.Contains(j.JobOrderId))
                    .Select(j => new { j.JobOrderId, j.Status })
                    .ToDictionaryAsync(j => j.JobOrderId, j => j.Status);

                bool anySynced = false;
                foreach (var a in checkedInWithJob)
                {
                    if (jobStates.TryGetValue(a.ConvertedJobOrderId!.Value, out var jStatus))
                    {
                        if (jStatus is "Completed" or "Released")
                        {
                            a.Status = "Completed";
                            anySynced = true;
                        }
                        else if (jStatus == "Cancelled")
                        {
                            a.Status = "Cancelled";
                            anySynced = true;
                        }
                    }
                }
                if (anySynced)
                    await db.SaveChangesAsync();
            }

            var query = db.Appointments.AsNoTracking().Where(a => a.IsActive);
            if (!string.IsNullOrWhiteSpace(status) && !string.Equals(status, "All", StringComparison.OrdinalIgnoreCase))
                query = query.Where(a => a.Status == status);

            var rawList = await query.ToListAsync();
            // Actionable statuses (Scheduled, Confirmed, Checked-In) surface first ordered by soonest slot;
            // closed statuses (Completed, Cancelled) follow ordered by most recent slot descending.
            static int StatusPriority(string? s) => s switch
            {
                "Scheduled" => 0,
                "Confirmed" => 1,
                "Checked-In" => 2,
                "Completed" => 3,
                "Cancelled" => 4,
                _ => 5
            };
            var list = rawList
                .OrderBy(a => StatusPriority(a.Status) <= 2 ? 0 : 1)
                .ThenBy(a => StatusPriority(a.Status) <= 2 ? a.ScheduledStartUtc.Ticks : -a.ScheduledStartUtc.Ticks)
                .ToList();

            int? userBranchId = TenantPermissions.GetUserBranchId(user);
            if (userBranchId.HasValue)
            {
                string tenantId = user.FindFirstValue("tenant_id") ?? "";
                string? branchCode = user.FindFirstValue("branch_code");
                var branchJobIds = (await db.JobOrders.AsNoTracking()
                    .Where(j => j.BranchId == userBranchId.Value)
                    .Select(j => j.JobOrderId)
                    .ToListAsync()).ToHashSet();

                var branchAdvisors = string.IsNullOrWhiteSpace(tenantId) || string.IsNullOrWhiteSpace(branchCode)
                    ? new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                    : (await (from m in master.Memberships.AsNoTracking()
                              join u in master.Users.AsNoTracking() on m.UserId equals u.Id
                              where m.TenantId == tenantId && m.IsActive
                              select new { u.UserName, m.FirstName, m.LastName, m.Role }).ToListAsync())
                        .Where(x => string.Equals(TenantPermissions.ExtractBranchCode(x.Role), branchCode, StringComparison.OrdinalIgnoreCase))
                        .SelectMany(x => new[] { x.UserName ?? "", $"{x.FirstName} {x.LastName}".Trim() })
                        .Where(s => !string.IsNullOrWhiteSpace(s))
                        .ToHashSet(StringComparer.OrdinalIgnoreCase);

                list = list.Where(a =>
                    a.BranchId == userBranchId.Value
                    || (a.ConvertedJobOrderId.HasValue && branchJobIds.Contains(a.ConvertedJobOrderId.Value))
                    || (!string.IsNullOrWhiteSpace(a.AssignedAdvisor) && branchAdvisors.Contains(a.AssignedAdvisor))).ToList();
            }
            return Results.Ok(list);
        });

        crm.MapPost("", async (CreateAppointmentRequest req, TenantCrmDbContext db, ClaimsPrincipal user) =>
        {
            if (db.UseLegacyCatalogTables)
                return Results.BadRequest(new { error = "Appointments are not available in legacy catalog mode." });

            string serviceSummary = req.ServiceSummary?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(serviceSummary))
                return Results.BadRequest(new { error = "Requested service is required to schedule an appointment." });

            var cust = await db.Customers.AsNoTracking().FirstOrDefaultAsync(c => c.CustomerId == req.CustomerId && c.IsActive);
            if (cust == null) return Results.BadRequest(new { error = "Active customer not found." });

            var veh = await db.Vehicles.AsNoTracking().FirstOrDefaultAsync(v => v.VehicleId == req.VehicleId && v.CustomerId == req.CustomerId);
            if (veh == null) return Results.BadRequest(new { error = "Selected vehicle does not belong to this customer." });

            DateTime startUtc = req.ScheduledStartUtc.ToUniversalTime();
            if (startUtc < DateTime.UtcNow.AddMinutes(-5))
                return Results.BadRequest(new { error = "Appointments cannot be scheduled in the past." });
            DateTime endUtc = req.ScheduledEndUtc.HasValue && req.ScheduledEndUtc.Value > req.ScheduledStartUtc
                ? req.ScheduledEndUtc.Value.ToUniversalTime()
                : startUtc.AddHours(1);

            bool vehicleConflict = await db.Appointments.AsNoTracking().AnyAsync(a =>
                a.IsActive
                && a.VehicleId == veh.VehicleId
                && (a.Status == "Scheduled" || a.Status == "Confirmed")
                && startUtc < a.ScheduledEndUtc
                && endUtc > a.ScheduledStartUtc);
            if (vehicleConflict)
                return Results.Conflict(new { error = "This vehicle already has an overlapping Scheduled or Confirmed appointment in that time slot." });

            var branchId = TenantPermissions.ResolveOriginBranchId(user, requestedBranchId: req.BranchId);
            bool slotConflict = await db.Appointments.AsNoTracking().AnyAsync(a =>
                a.IsActive
                && a.BranchId == branchId
                && (a.Status == "Scheduled" || a.Status == "Confirmed")
                && startUtc < a.ScheduledEndUtc
                && endUtc > a.ScheduledStartUtc);
            if (slotConflict)
                return Results.Conflict(new { error = "This time slot is already booked by another Scheduled or Confirmed appointment. Please choose a different time." });

            var appt = new Appointment
            {
                CustomerId = cust.CustomerId,
                VehicleId = veh.VehicleId,
                InquiryId = req.InquiryId,
                CustomerNameSnapshot = cust.FullName,
                VehicleDetailsSnapshot = $"{veh.PlateNumber} - {veh.Make} {veh.Model}".Trim(' ', '-'),
                ServiceSummary = serviceSummary,
                ScheduledStartUtc = startUtc,
                ScheduledEndUtc = endUtc,
                AssignedAdvisor = req.AssignedAdvisor?.Trim() ?? db.AuditActor,
                Status = "Scheduled",
                Notes = req.Notes?.Trim() ?? "",
                BranchId = branchId,
                IsActive = true,
                CreatedAtUtc = DateTime.UtcNow
            };
            db.Appointments.Add(appt);
            await db.SaveChangesAsync();
            return Results.Created($"/crm/appointments/{appt.AppointmentId}", appt);
        });

        crm.MapPut("/{id:int}", async (int id, UpdateAppointmentRequest req, TenantCrmDbContext db) =>
        {
            if (db.UseLegacyCatalogTables)
                return Results.BadRequest(new { error = "Appointments are not available in legacy catalog mode." });

            var appt = await db.Appointments.FindAsync(id);
            if (appt == null || !appt.IsActive) return Results.NotFound();

            if (appt.Status is "Completed" or "Cancelled")
            {
                if (!string.IsNullOrWhiteSpace(req.Status) && !string.Equals(req.Status.Trim(), appt.Status, StringComparison.OrdinalIgnoreCase))
                    return Results.Conflict(new { error = $"Cannot change status of a {appt.Status.ToLowerInvariant()} appointment." });
                if (req.ScheduledStartUtc.HasValue)
                    return Results.Conflict(new { error = $"Cannot reschedule a {appt.Status.ToLowerInvariant()} appointment." });
            }

            if (appt.ConvertedJobOrderId.HasValue || appt.Status == "Checked-In")
            {
                if (!string.IsNullOrWhiteSpace(req.Status))
                {
                    string next = req.Status.Trim();
                    if (next is not ("Checked-In" or "Completed"))
                        return Results.Conflict(new { error = $"Appointment is already checked in (Job Order #{appt.ConvertedJobOrderId}) and cannot be reverted or cancelled here." });
                }
                if (req.ScheduledStartUtc.HasValue)
                    return Results.Conflict(new { error = "Checked-in appointments cannot be rescheduled." });
            }

            if (req.ScheduledStartUtc.HasValue)
            {
                DateTime newStart = req.ScheduledStartUtc.Value.ToUniversalTime();
                if (newStart < DateTime.UtcNow.AddMinutes(-5) && newStart != appt.ScheduledStartUtc)
                    return Results.BadRequest(new { error = "Appointments cannot be rescheduled into the past." });
                DateTime newEnd = req.ScheduledEndUtc.HasValue && req.ScheduledEndUtc.Value > req.ScheduledStartUtc.Value
                    ? req.ScheduledEndUtc.Value.ToUniversalTime()
                    : newStart.AddHours(1);

                if (appt.VehicleId > 0)
                {
                    bool conflict = await db.Appointments.AsNoTracking().AnyAsync(a =>
                        a.IsActive
                        && a.AppointmentId != appt.AppointmentId
                        && a.VehicleId == appt.VehicleId
                        && (a.Status == "Scheduled" || a.Status == "Confirmed")
                        && newStart < a.ScheduledEndUtc
                        && newEnd > a.ScheduledStartUtc);
                    if (conflict)
                        return Results.Conflict(new { error = "This vehicle already has another Scheduled or Confirmed appointment in that time slot." });
                }

                bool slotConflict = await db.Appointments.AsNoTracking().AnyAsync(a =>
                    a.IsActive
                    && a.AppointmentId != appt.AppointmentId
                    && a.BranchId == appt.BranchId
                    && (a.Status == "Scheduled" || a.Status == "Confirmed")
                    && newStart < a.ScheduledEndUtc
                    && newEnd > a.ScheduledStartUtc);
                if (slotConflict)
                    return Results.Conflict(new { error = "This time slot is already booked by another Scheduled or Confirmed appointment. Please choose a different time." });

                appt.ScheduledStartUtc = newStart;
                appt.ScheduledEndUtc = newEnd;
            }
            else if (req.ScheduledEndUtc.HasValue && req.ScheduledEndUtc.Value.ToUniversalTime() > appt.ScheduledStartUtc)
            {
                appt.ScheduledEndUtc = req.ScheduledEndUtc.Value.ToUniversalTime();
            }

            if (!string.IsNullOrWhiteSpace(req.Status)) appt.Status = req.Status.Trim();
            if (!string.IsNullOrWhiteSpace(req.ServiceSummary)) appt.ServiceSummary = req.ServiceSummary.Trim();
            if (req.AssignedAdvisor != null) appt.AssignedAdvisor = req.AssignedAdvisor.Trim();
            if (req.Notes != null) appt.Notes = req.Notes.Trim();

            await db.SaveChangesAsync();
            return Results.Ok(appt);
        });

        crm.MapPost("/{id:int}/convert", async (int id, TenantCrmDbContext db, ClaimsPrincipal user) =>
        {
            if (db.UseLegacyCatalogTables)
                return Results.BadRequest(new { error = "Appointments are not available in legacy catalog mode." });

            var appt = await db.Appointments.FindAsync(id);
            if (appt == null || !appt.IsActive) return Results.NotFound();
            if (appt.ConvertedJobOrderId.HasValue)
                return Results.Conflict(new { error = $"Appointment is already converted to Job Order #{appt.ConvertedJobOrderId}." });
            if (appt.Status is "Cancelled" or "Completed")
                return Results.Conflict(new { error = $"Cannot check in a {appt.Status.ToLowerInvariant()} appointment." });

            string vehicleDetails = appt.VehicleDetailsSnapshot?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(vehicleDetails) && appt.VehicleId > 0)
            {
                var v = await db.Vehicles.AsNoTracking().FirstOrDefaultAsync(x => x.VehicleId == appt.VehicleId);
                if (v != null) vehicleDetails = v.DisplayName;
            }
            if (string.IsNullOrWhiteSpace(vehicleDetails))
                vehicleDetails = "Customer Vehicle";

            var activeServices = await db.Services.AsNoTracking().Where(s => s.IsActive).ToListAsync();
            var matchedServices = ResolveRequestedServices(appt.ServiceSummary, activeServices);
            decimal estTotal = matchedServices.Sum(name =>
                activeServices.FirstOrDefault(s => s.Name.Equals(name, StringComparison.OrdinalIgnoreCase))?.Price
                ?? JobServices.GetServicePrice(name));

            var job = new JobOrder
            {
                CustomerId = appt.CustomerId,
                VehicleId = appt.VehicleId,
                VehicleDetails = vehicleDetails,
                EstimateId = $"Appointment #{appt.AppointmentId}",
                TotalEstimatedCost = estTotal,
                BranchId = TenantPermissions.ResolveOriginBranchId(user, parentBranchId: appt.BranchId),
                Status = "In Queue",
                StartedAt = default,
                InquiryNotes = $"[From Appointment #{appt.AppointmentId}] {appt.ServiceSummary} {appt.Notes}".Trim(),
                CreatedAt = DateTime.UtcNow
            };
            if (matchedServices.Count > 0)
                JobServices.Assign(db, job, matchedServices);

            db.JobOrders.Add(job);
            await db.SaveChangesAsync();

            appt.Status = "Checked-In";
            appt.ConvertedJobOrderId = job.JobOrderId;
            await db.SaveChangesAsync();

            return Results.Ok(new { appointment = appt, jobOrderId = job.JobOrderId });
        });
    }

    private static List<string> ResolveRequestedServices(string? summary, List<ServiceOffering> activeCatalog)
    {
        if (activeCatalog.Count == 0)
            return [];

        string text = (summary ?? "").Trim();
        var matches = new List<string>();

        if (!string.IsNullOrWhiteSpace(text))
        {
            foreach (var svc in activeCatalog)
            {
                if (text.Contains(svc.Name, StringComparison.OrdinalIgnoreCase))
                    matches.Add(svc.Name);
            }

            if (matches.Count == 0)
            {
                (string Keyword, string TargetHint)[] keywordRules =
                [
                    ("pms", "Oil and filter change"),
                    ("oil", "Oil and filter change"),
                    ("preventive", "Preventive Multi-Point Safety Inspection"),
                    ("brake", "Brake"),
                    ("aircon", "Air-conditioning"),
                    ("freon", "Air-conditioning"),
                    ("align", "Wheel alignment"),
                    ("tire", "Tire"),
                    ("tune", "Engine tune-up"),
                    ("spark", "Engine tune-up"),
                    ("detail", "Exterior detailing"),
                    ("interior", "Interior"),
                    ("ceramic", "Ceramic"),
                    ("tint", "Tint"),
                    ("wash", "Wash"),
                    ("transmission", "Transmission"),
                    ("suspension", "Suspension"),
                    ("underchassis", "Suspension"),
                    ("battery", "Battery"),
                    ("coolant", "Coolant"),
                    ("radiator", "Coolant")
                ];

                foreach (var (kw, hint) in keywordRules)
                {
                    if (text.Contains(kw, StringComparison.OrdinalIgnoreCase))
                    {
                        var found = activeCatalog.FirstOrDefault(s => s.Name.Contains(hint, StringComparison.OrdinalIgnoreCase));
                        if (found != null && !matches.Contains(found.Name, StringComparer.OrdinalIgnoreCase))
                            matches.Add(found.Name);
                    }
                }
            }
        }

        if (matches.Count == 0)
        {
            var fallback = activeCatalog.FirstOrDefault(s => s.Name.Contains("Inspection", StringComparison.OrdinalIgnoreCase))
                ?? activeCatalog[0];
            matches.Add(fallback.Name);
        }

        return matches.Take(3).ToList();
    }
}
