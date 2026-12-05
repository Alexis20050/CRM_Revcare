#nullable enable
using crm.domain.entities;
using CRM.infrastructure.data;
using Microsoft.EntityFrameworkCore;

namespace CRM.api;

public static class AppointmentEndpoints
{
    public static void MapAppointmentEndpoints(this WebApplication app)
    {
        var crm = app.MapGroup("/crm/appointments").RequireAuthorization("TenantOperations");

        crm.MapGet("", async (string? status, TenantCrmDbContext db) =>
        {
            if (db.IsLegacyPrototypeTenantA)
                return Results.Ok(Array.Empty<Appointment>());

            var query = db.Appointments.AsNoTracking().Where(a => a.IsActive);
            if (!string.IsNullOrWhiteSpace(status) && !string.Equals(status, "All", StringComparison.OrdinalIgnoreCase))
                query = query.Where(a => a.Status == status);

            var list = await query.OrderBy(a => a.ScheduledStartUtc).ToListAsync();
            return Results.Ok(list);
        });

        crm.MapPost("", async (CreateAppointmentRequest req, TenantCrmDbContext db) =>
        {
            if (db.IsLegacyPrototypeTenantA)
                return Results.BadRequest(new { error = "Appointments are not available in legacy Tenant A prototype mode." });

            var cust = await db.Customers.AsNoTracking().FirstOrDefaultAsync(c => c.CustomerId == req.CustomerId && c.IsActive);
            if (cust == null) return Results.BadRequest(new { error = "Active customer not found." });

            var veh = await db.Vehicles.AsNoTracking().FirstOrDefaultAsync(v => v.VehicleId == req.VehicleId && v.CustomerId == req.CustomerId);
            if (veh == null) return Results.BadRequest(new { error = "Selected vehicle does not belong to this customer." });

            DateTime startUtc = req.ScheduledStartUtc.ToUniversalTime();
            DateTime endUtc = req.ScheduledEndUtc.HasValue && req.ScheduledEndUtc.Value > req.ScheduledStartUtc
                ? req.ScheduledEndUtc.Value.ToUniversalTime()
                : startUtc.AddHours(1);

            var appt = new Appointment
            {
                CustomerId = cust.CustomerId,
                VehicleId = veh.VehicleId,
                InquiryId = req.InquiryId,
                CustomerNameSnapshot = cust.FullName,
                VehicleDetailsSnapshot = $"{veh.PlateNumber} - {veh.Make} {veh.Model}".Trim(' ', '-'),
                ServiceSummary = req.ServiceSummary?.Trim() ?? "",
                ScheduledStartUtc = startUtc,
                ScheduledEndUtc = endUtc,
                AssignedAdvisor = req.AssignedAdvisor?.Trim() ?? db.AuditActor,
                Status = "Scheduled",
                Notes = req.Notes?.Trim() ?? "",
                IsActive = true,
                CreatedAtUtc = DateTime.UtcNow
            };
            db.Appointments.Add(appt);
            await db.SaveChangesAsync();
            return Results.Created($"/crm/appointments/{appt.AppointmentId}", appt);
        });

        crm.MapPut("/{id:int}", async (int id, UpdateAppointmentRequest req, TenantCrmDbContext db) =>
        {
            if (db.IsLegacyPrototypeTenantA)
                return Results.BadRequest(new { error = "Appointments are not available in legacy Tenant A prototype mode." });

            var appt = await db.Appointments.FindAsync(id);
            if (appt == null || !appt.IsActive) return Results.NotFound();

            if (!string.IsNullOrWhiteSpace(req.Status)) appt.Status = req.Status.Trim();
            if (req.ScheduledStartUtc.HasValue) appt.ScheduledStartUtc = req.ScheduledStartUtc.Value.ToUniversalTime();
            if (req.ScheduledEndUtc.HasValue) appt.ScheduledEndUtc = req.ScheduledEndUtc.Value.ToUniversalTime();
            if (req.ServiceSummary != null) appt.ServiceSummary = req.ServiceSummary.Trim();
            if (req.AssignedAdvisor != null) appt.AssignedAdvisor = req.AssignedAdvisor.Trim();
            if (req.Notes != null) appt.Notes = req.Notes.Trim();

            await db.SaveChangesAsync();
            return Results.Ok(appt);
        });

        crm.MapPost("/{id:int}/convert", async (int id, TenantCrmDbContext db) =>
        {
            if (db.IsLegacyPrototypeTenantA)
                return Results.BadRequest(new { error = "Appointments are not available in legacy Tenant A prototype mode." });

            var appt = await db.Appointments.FindAsync(id);
            if (appt == null || !appt.IsActive) return Results.NotFound();
            if (appt.ConvertedJobOrderId.HasValue)
                return Results.Conflict(new { error = $"Appointment is already converted to Job Order #{appt.ConvertedJobOrderId}." });

            var job = new JobOrder
            {
                CustomerId = appt.CustomerId,
                VehicleId = appt.VehicleId,
                BranchId = 1,
                Status = "In Queue",
                InquiryNotes = $"[From Appointment #{appt.AppointmentId}] {appt.ServiceSummary} {appt.Notes}".Trim(),
                CreatedAt = DateTime.UtcNow
            };
            db.JobOrders.Add(job);
            await db.SaveChangesAsync();

            appt.Status = "Checked-In";
            appt.ConvertedJobOrderId = job.JobOrderId;
            await db.SaveChangesAsync();

            return Results.Ok(new { appointment = appt, jobOrderId = job.JobOrderId });
        });
    }
}
