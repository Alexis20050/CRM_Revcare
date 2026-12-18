using CRM.infrastructure.data;
using CRM.infrastructure.services;
using crm.domain.entities;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
namespace CRM.api;

public static class CrmEndpoints
{
    public static void MapCrmEndpoints(this WebApplication app)
    {
        var crm = app.MapGroup("/crm").RequireAuthorization("TenantOperations");
crm.MapGet("/customers", async (bool? includeArchived, TenantCrmDbContext db, ClaimsPrincipal user) =>
{
    int? userBranchId = TenantPermissions.GetUserBranchId(user);
    var query = db.Customers.AsNoTracking().Where(c => includeArchived == true || c.IsActive);
    if (!db.IsLegacyPrototypeTenantA && userBranchId.HasValue)
        query = query.Where(c => c.BranchId == userBranchId.Value);
    return Results.Ok(await query.OrderBy(c => c.FirstName).ThenBy(c => c.LastName).ToListAsync());
});

crm.MapPost("/customers", async (Customer customer, TenantCrmDbContext db, ClaimsPrincipal user) =>
{
    Customer.NormalizeNames(customer);
    if (string.IsNullOrWhiteSpace(customer.FullName)) return Results.BadRequest("FirstName and LastName (or FullName) are required.");
    if (string.IsNullOrWhiteSpace(customer.ContactNumber)) return Results.BadRequest("ContactNumber is required.");
    if (!System.Text.RegularExpressions.Regex.IsMatch(customer.ContactNumber.Trim(), @"^\d{11}$"))
        return Results.BadRequest("ContactNumber must be exactly 11 digits (e.g., 09171234567).");
    if (!string.IsNullOrWhiteSpace(customer.Email) &&
        !System.Text.RegularExpressions.Regex.IsMatch(customer.Email.Trim(), @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
        return Results.BadRequest("Email is not a valid email address.");
    customer.CustomerId = 0;
    customer.ContactNumber = customer.ContactNumber.Trim();
    customer.Email = string.IsNullOrWhiteSpace(customer.Email) ? "" : customer.Email.Trim();
    customer.BranchId = TenantPermissions.ResolveOriginBranchId(user, requestedBranchId: customer.BranchId);
    customer.CreatedAt = DateTime.UtcNow;
    customer.IsActive = true;

    string normPhone = new string(customer.ContactNumber.Where(char.IsDigit).ToArray());
    var existingCustomers = await db.Customers.AsNoTracking()
        .Select(c => new { c.CustomerId, c.ContactNumber, c.Email })
        .ToListAsync();
    if (existingCustomers.Any(c => new string((c.ContactNumber ?? "").Where(char.IsDigit).ToArray()) == normPhone))
        return Results.Conflict(new { error = "A customer with this contact number already exists." });
    if (!string.IsNullOrWhiteSpace(customer.Email) &&
        existingCustomers.Any(c => string.Equals(c.Email?.Trim(), customer.Email, StringComparison.OrdinalIgnoreCase)))
        return Results.Conflict(new { error = "A customer with this email address already exists." });

    db.Customers.Add(customer);
    try
    {
        await db.SaveChangesAsync();
        return Results.Created($"/crm/customers/{customer.CustomerId}", customer);
    }
    catch (DbUpdateException) { return Results.Problem("Could not save customer. Check for database constraint violations.", statusCode: 409); }
});

crm.MapPut("/customers/{id:int}", async (int id, Customer updated, TenantCrmDbContext db) =>
{
    var item = await db.Customers.FindAsync(id);
    if (item is null) return Results.NotFound();
    Customer.NormalizeNames(updated);
    if (string.IsNullOrWhiteSpace(updated.FullName)) return Results.BadRequest("FirstName and LastName (or FullName) are required.");
    if (string.IsNullOrWhiteSpace(updated.ContactNumber)) return Results.BadRequest("ContactNumber is required.");
    if (!System.Text.RegularExpressions.Regex.IsMatch(updated.ContactNumber.Trim(), @"^\d{11}$"))
        return Results.BadRequest("ContactNumber must be exactly 11 digits (e.g., 09171234567).");
    if (!string.IsNullOrWhiteSpace(updated.Email) &&
        !System.Text.RegularExpressions.Regex.IsMatch(updated.Email.Trim(), @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
        return Results.BadRequest("Email is not a valid email address.");
    if (updated.RowVersion is not { Length: > 0 }) return Results.BadRequest("Reload the record before saving.");
    string cleanPhone = updated.ContactNumber.Trim();
    string cleanEmail = string.IsNullOrWhiteSpace(updated.Email) ? "" : updated.Email.Trim();
    string normPhone = new string(cleanPhone.Where(char.IsDigit).ToArray());
    var otherCustomers = await db.Customers.AsNoTracking()
        .Where(c => c.CustomerId != id)
        .Select(c => new { c.CustomerId, c.ContactNumber, c.Email })
        .ToListAsync();
    if (otherCustomers.Any(c => new string((c.ContactNumber ?? "").Where(char.IsDigit).ToArray()) == normPhone))
        return Results.Conflict(new { error = "Another customer with this contact number already exists." });
    if (!string.IsNullOrWhiteSpace(cleanEmail) &&
        otherCustomers.Any(c => string.Equals(c.Email?.Trim(), cleanEmail, StringComparison.OrdinalIgnoreCase)))
        return Results.Conflict(new { error = "Another customer with this email address already exists." });

    db.Entry(item).Property("RowVersion").OriginalValue = updated.RowVersion;
    item.FirstName = updated.FirstName;
    item.LastName = updated.LastName;
    item.FullName = updated.FullName;
    item.ContactNumber = cleanPhone;
    item.Email = cleanEmail;
    item.IsActive = updated.IsActive;
    db.Entry(item).Property("RowVersion").OriginalValue = updated.RowVersion;
    try { await db.SaveChangesAsync(); return Results.Ok(item); }
    catch (DbUpdateConcurrencyException) { return Results.Conflict("Record was modified by another user."); }
    catch (DbUpdateException) { return Results.Problem("Could not update customer.", statusCode: 409); }
});

crm.MapDelete("/customers/{id:int}", async (int id, TenantCrmDbContext db) =>
{
    var item = await db.Customers.FindAsync(id);
    if (item is null) return Results.NotFound();
    item.IsActive = false; // soft delete
    await db.SaveChangesAsync();
    return Results.Ok(item);
});

crm.MapPost("/customers/{id:int}/restore", async (int id, TenantCrmDbContext db) =>
{
    var item = await db.Customers.FindAsync(id);
    if (item is null) return Results.NotFound();
    item.IsActive = true;
    await db.SaveChangesAsync();
    return Results.Ok(item);
});

crm.MapGet("/customers/{id:int}/profile", async (int id, TenantCrmDbContext db, ClaimsPrincipal user) =>
{
    var cust = await db.Customers.AsNoTracking().FirstOrDefaultAsync(c => c.CustomerId == id);
    if (cust is null) return Results.NotFound();
    int? userBranchId = TenantPermissions.GetUserBranchId(user);
    if (!db.IsLegacyPrototypeTenantA && userBranchId.HasValue && cust.BranchId.HasValue && cust.BranchId.Value != userBranchId.Value)
        return Results.NotFound();

    var vehicles = await db.Vehicles.AsNoTracking().Where(v => v.CustomerId == id).OrderByDescending(v => v.VehicleId).ToListAsync();
    var jobs = await db.JobOrders.AsNoTracking().Include(j => j.Payments).Where(j => j.CustomerId == id).OrderByDescending(j => j.JobOrderId).ToListAsync();
    var jobIds = jobs.Select(j => j.JobOrderId).ToList();
    var payments = await db.Payments.AsNoTracking().Where(p => jobIds.Contains(p.JobOrderId)).OrderByDescending(p => p.PaymentId).ToListAsync();
    var refunds = await db.Refunds.AsNoTracking().Where(r => jobIds.Contains(r.JobOrderId)).OrderByDescending(r => r.RefundId).ToListAsync();
    var inquiries = await db.Inquiries.AsNoTracking().Where(i => i.CustomerId == id).OrderByDescending(i => i.CreatedAt).ToListAsync();
    var feedbacks = await db.Feedbacks.AsNoTracking().Where(f => jobIds.Contains(f.JobOrderId)).OrderByDescending(f => f.CreatedAt).ToListAsync();
    var complaints = await db.Complaints.AsNoTracking().Where(c => c.CustomerId == id || (c.JobOrderId.HasValue && jobIds.Contains(c.JobOrderId.Value))).OrderByDescending(c => c.CreatedAt).ToListAsync();
    var insuranceClaims = await InsuranceEndpoints.GetEnrichedClaimsAsync(db, user, customerId: id);

    decimal totalBilled = jobs.Sum(j => j.TotalEstimatedCost ?? 0m);
    decimal totalPaid = payments.Where(p => !p.IsVoided).Sum(p => p.AmountPaid);
    decimal totalRefunded = refunds.Sum(r => r.Amount);
    decimal netPaid = Math.Max(0m, totalPaid - totalRefunded);
    decimal outstanding = jobs.Where(j => j.Status != "Cancelled").Sum(j => j.OutstandingBalance ?? 0m);

    return Results.Ok(new
    {
        customer = cust,
        summary = new { jobCount = jobs.Count, totalBilled, totalPaid, totalRefunded, netPaid, outstanding },
        vehicles,
        jobs = jobs.Select(j => new
        {
            j.JobOrderId,
            j.EstimateNumber,
            vehicle = j.VehicleDisplay,
            j.Status,
            j.TotalEstimatedCost,
            totalPaid = j.TotalPaid,
            outstandingBalance = j.Status == "Cancelled" ? 0m : j.OutstandingBalance,
            j.StartedAt
        }),
        payments,
        refunds,
        inquiries,
        feedbacks,
        complaints,
        insuranceClaims
    });
});

// ── Vehicles ──────────────────────────────────────────────
crm.MapGet("/vehicles", async (int? customerId, TenantCrmDbContext db) =>
{
    var query = db.Vehicles.AsNoTracking();
    if (customerId.HasValue && customerId.Value > 0)
        query = query.Where(v => v.CustomerId == customerId.Value);
    return Results.Ok(await query.ToListAsync());
});

crm.MapPost("/vehicles", async (Vehicle vehicle, TenantCrmDbContext db) =>
{
    if (vehicle.CustomerId <= 0) return Results.BadRequest(new { error = "CustomerId must be a positive integer." });
    if (string.IsNullOrWhiteSpace(vehicle.PlateNumber)) return Results.BadRequest(new { error = "PlateNumber is required." });
    vehicle.PlateNumber = vehicle.PlateNumber.Trim().ToUpperInvariant();
    if (!System.Text.RegularExpressions.Regex.IsMatch(vehicle.PlateNumber, @"^[A-Z]{2,3}-\d{3,4}$"))
        return Results.BadRequest(new { error = "Plate number must follow the format ABC-1234 or AB-1234 (2-3 letters, hyphen, 3-4 digits)." });

    vehicle.Make = (vehicle.Make ?? "").Trim();
    if (!System.Text.RegularExpressions.Regex.IsMatch(vehicle.Make, @"^[A-Za-z][A-Za-z\s.\-&]{1,39}$"))
        return Results.BadRequest(new { error = "Vehicle Make is required and must contain letters only." });

    vehicle.Model = (vehicle.Model ?? "").Trim();
    if (!System.Text.RegularExpressions.Regex.IsMatch(vehicle.Model, @"^[A-Za-z0-9][A-Za-z0-9\s.\-\/]{0,39}$"))
        return Results.BadRequest(new { error = "Vehicle Model is required and must start with a letter or digit." });

    int maxYear = DateTime.UtcNow.Year + 1;
    if (vehicle.Year.HasValue && (vehicle.Year.Value < 1950 || vehicle.Year.Value > maxYear))
        return Results.BadRequest(new { error = $"Vehicle year must be a 4-digit year between 1950 and {maxYear}." });

    vehicle.Color = (vehicle.Color ?? "").Trim();
    if (!string.IsNullOrEmpty(vehicle.Color) && !System.Text.RegularExpressions.Regex.IsMatch(vehicle.Color, @"^[A-Za-z][A-Za-z\s\-]{1,24}$"))
        return Results.BadRequest(new { error = "Vehicle color must contain letters, spaces, or '-' only." });
    string normPlate = new string(vehicle.PlateNumber.Where(char.IsLetterOrDigit).ToArray());
    var existingPlates = await db.Vehicles.AsNoTracking().Select(v => v.PlateNumber).ToListAsync();
    if (existingPlates.Any(p => new string((p ?? "").Where(char.IsLetterOrDigit).ToArray()).Equals(normPlate, StringComparison.OrdinalIgnoreCase)))
        return Results.Conflict(new { error = $"A vehicle with plate number '{vehicle.PlateNumber}' is already registered." });
    vehicle.VehicleId = 0;
    vehicle.CreatedAt = DateTime.UtcNow;
    db.Vehicles.Add(vehicle);
    try
    {
        await db.SaveChangesAsync();
        return Results.Created($"/crm/vehicles/{vehicle.VehicleId}", vehicle);
    }
    catch (DbUpdateException) { return Results.Problem("Could not save vehicle.", statusCode: 409); }
});

// â”€â”€ Inquiries â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
crm.MapGet("/inquiries", async (TenantCrmDbContext db, ClaimsPrincipal user) =>
{
    int? userBranchId = TenantPermissions.GetUserBranchId(user);
    var query = db.Inquiries.AsNoTracking();
    if (!db.IsLegacyPrototypeTenantA && userBranchId.HasValue)
        query = query.Where(i => i.BranchId == userBranchId.Value);
    return Results.Ok(await query.OrderByDescending(x => x.CreatedAt).ToListAsync());
});

crm.MapPost("/inquiries", async (Inquiry inquiry, TenantCrmDbContext db, ClaimsPrincipal user) =>
{
    // If CustomerId is supplied and valid, the customer record provides identity — skip name/contact checks.
    if (inquiry.CustomerId is null or <= 0)
    {
        if (string.IsNullOrWhiteSpace(inquiry.CustomerName)) return Results.BadRequest("CustomerName is required.");
        if (string.IsNullOrWhiteSpace(inquiry.ContactNumber)) return Results.BadRequest("ContactNumber is required.");
    }
    else
    {
        var customer = await db.Customers.FindAsync(inquiry.CustomerId.Value);
        if (customer is null || !customer.IsActive) return Results.BadRequest("CustomerId does not reference an active customer.");
        if (string.IsNullOrWhiteSpace(inquiry.CustomerName)) inquiry.CustomerName = customer.FullName;
        if (string.IsNullOrWhiteSpace(inquiry.ContactNumber)) inquiry.ContactNumber = customer.ContactNumber;
    }
    if (string.IsNullOrWhiteSpace(inquiry.MessageDetails)) return Results.BadRequest("MessageDetails is required.");
    if (string.IsNullOrWhiteSpace(inquiry.InquiryPlatform)) return Results.BadRequest("InquiryPlatform is required.");
    inquiry.InquiryId = 0; inquiry.ConvertedJobOrderId = null;
    inquiry.BranchId = TenantPermissions.ResolveOriginBranchId(user, requestedBranchId: inquiry.BranchId);
    inquiry.CreatedAt = DateTime.UtcNow;
    db.Inquiries.Add(inquiry);
    try
    {
        await db.SaveChangesAsync();
        return Results.Created($"/crm/inquiries/{inquiry.InquiryId}", inquiry);
    }
    catch (DbUpdateException) { return Results.Problem("Could not save inquiry. Check for database constraint violations.", statusCode: 409); }
});

crm.MapPatch("/inquiries/{id:int}/status", async (int id, StatusUpdate dto, TenantCrmDbContext db) =>
{
    var item = await db.Inquiries.FindAsync(id);
    if (item is null) return Results.NotFound();
    item.Status = dto.Status ?? item.Status;
    if (dto.MessageDetails != null) item.MessageDetails = dto.MessageDetails;
    try { await db.SaveChangesAsync(); return Results.Ok(item); }
    catch (DbUpdateConcurrencyException) { return Results.Conflict("Record was modified by another user."); }
    catch (DbUpdateException) { return Results.Problem("Could not update inquiry.", statusCode: 409); }
});

crm.MapPut("/inquiries/{id:int}", async (int id, Inquiry updated, TenantCrmDbContext db) =>
{
    // Same conditional validation as POST: skip name/contact checks when a valid CustomerId is supplied.
    if (updated.CustomerId is null or <= 0)
    {
        if (string.IsNullOrWhiteSpace(updated.CustomerName)) return Results.BadRequest("CustomerName is required.");
        if (string.IsNullOrWhiteSpace(updated.ContactNumber)) return Results.BadRequest("ContactNumber is required.");
    }
    else
    {
        var customer = await db.Customers.FindAsync(updated.CustomerId.Value);
        if (customer is null || !customer.IsActive) return Results.BadRequest("CustomerId does not reference an active customer.");
        if (string.IsNullOrWhiteSpace(updated.CustomerName)) updated.CustomerName = customer.FullName;
        if (string.IsNullOrWhiteSpace(updated.ContactNumber)) updated.ContactNumber = customer.ContactNumber;
    }
    var item = await db.Inquiries.FindAsync(id);
    if (item is null) return Results.NotFound();
    if (updated.RowVersion is not { Length: > 0 }) return Results.BadRequest("Reload the record before saving.");
    db.Entry(item).Property("RowVersion").OriginalValue = updated.RowVersion;
    item.CustomerId = updated.CustomerId;
    item.CustomerName = updated.CustomerName;
    item.ContactNumber = updated.ContactNumber;
    item.InquiryPlatform = updated.InquiryPlatform;
    item.VehicleDetails = updated.VehicleDetails;
    item.MessageDetails = updated.MessageDetails;
    item.Status = updated.Status;
    item.IsActive = updated.IsActive;
    try { await db.SaveChangesAsync(); return Results.Ok(item); }
    catch (DbUpdateConcurrencyException) { return Results.Conflict("Record was modified by another user."); }
    catch (DbUpdateException) { return Results.Problem("Could not update inquiry.", statusCode: 409); }
});

crm.MapDelete("/inquiries/{id:int}", async (int id, TenantCrmDbContext db) =>
{
    var item = await db.Inquiries.FindAsync(id);
    if (item is null) return Results.NotFound();
    item.IsActive = false; // soft delete / archive
    await db.SaveChangesAsync();
    return Results.Ok(item);
});

crm.MapPost("/inquiries/{id:int}/restore", async (int id, TenantCrmDbContext db) =>
{
    var item = await db.Inquiries.FindAsync(id);
    if (item is null) return Results.NotFound();
    item.IsActive = true;
    await db.SaveChangesAsync();
    return Results.Ok(item);
});

// â”€â”€ Complaints â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
crm.MapGet("/complaints", async (TenantCrmDbContext db, ClaimsPrincipal user) =>
{
    int? userBranchId = TenantPermissions.GetUserBranchId(user);
    var query = db.Complaints.AsNoTracking();
    if (!db.IsLegacyPrototypeTenantA && userBranchId.HasValue)
        query = query.Where(c => c.BranchId == userBranchId.Value);
    return Results.Ok(await query.OrderByDescending(x => x.CreatedAt).ToListAsync());
});

crm.MapPost("/complaints", async (Complaint complaint, TenantCrmDbContext db, ClaimsPrincipal user) =>
{
    if (string.IsNullOrWhiteSpace(complaint.ComplaintType)) return Results.BadRequest("ComplaintType is required.");
    if (string.IsNullOrWhiteSpace(complaint.Description)) return Results.BadRequest("Description is required.");
    if (complaint.ComplaintType.Length > 100) return Results.BadRequest("ComplaintType must be 100 characters or fewer.");
    int? jobBranchId = null;
    if (complaint.JobOrderId.HasValue && complaint.JobOrderId.Value > 0)
    {
        var job = await db.JobOrders.AsNoTracking().FirstOrDefaultAsync(j => j.JobOrderId == complaint.JobOrderId.Value);
        jobBranchId = job?.BranchId;
        if (!complaint.CustomerId.HasValue && job?.CustomerId != null) complaint.CustomerId = job.CustomerId;
    }
    if (complaint.CustomerId.HasValue)
    {
        var customer = await db.Customers.FindAsync(complaint.CustomerId.Value);
        if (customer is null || !customer.IsActive) return Results.BadRequest("CustomerId does not reference an active customer.");
    }
    complaint.ComplaintId = 0; complaint.SourceFeedback = null; complaint.SourceFeedbackId = null;
    complaint.BranchId = TenantPermissions.ResolveOriginBranchId(user, requestedBranchId: complaint.BranchId, parentBranchId: jobBranchId);
    complaint.CreatedAt = DateTime.UtcNow;
    db.Complaints.Add(complaint);
    try
    {
        await db.SaveChangesAsync();
        return Results.Created($"/crm/complaints/{complaint.ComplaintId}", complaint);
    }
    catch (DbUpdateException) { return Results.Problem("Could not save complaint. Check for database constraint violations.", statusCode: 409); }
});

crm.MapPatch("/complaints/{id:int}/status", async (int id, StatusUpdate dto, TenantCrmDbContext db) =>
{
    var item = await db.Complaints.FindAsync(id);
    if (item is null) return Results.NotFound();
    item.ResolutionStatus = dto.ResolutionStatus ?? item.ResolutionStatus;
    if (dto.ActionTaken != null) item.ActionTaken = dto.ActionTaken;
    try { await db.SaveChangesAsync(); return Results.Ok(item); }
    catch (DbUpdateConcurrencyException) { return Results.Conflict("Record was modified by another user."); }
    catch (DbUpdateException) { return Results.Problem("Could not update complaint.", statusCode: 409); }
});

crm.MapPut("/complaints/{id:int}", async (int id, Complaint updated, TenantCrmDbContext db) =>
{
    var item = await db.Complaints.FindAsync(id);
    if (item is null) return Results.NotFound();
    if (updated.CustomerId.HasValue)
    {
        var customer = await db.Customers.FindAsync(updated.CustomerId.Value);
        if (customer is null || !customer.IsActive) return Results.BadRequest("CustomerId does not reference an active customer.");
    }
    else if (updated.JobOrderId.HasValue && updated.JobOrderId.Value > 0)
    {
        var job = await db.JobOrders.AsNoTracking().FirstOrDefaultAsync(j => j.JobOrderId == updated.JobOrderId.Value);
        if (job?.CustomerId != null) updated.CustomerId = job.CustomerId;
    }
    if (updated.RowVersion is not { Length: > 0 }) return Results.BadRequest("Reload the record before saving.");
    db.Entry(item).Property("RowVersion").OriginalValue = updated.RowVersion;
    item.CustomerId = updated.CustomerId;
    item.JobOrderId = updated.JobOrderId;
    item.ComplaintType = updated.ComplaintType;
    item.Description = updated.Description;
    item.ResolutionStatus = updated.ResolutionStatus;
    item.ActionTaken = updated.ActionTaken;
    item.IsUrgent = updated.IsUrgent;
    item.UnderWarrantyService = updated.UnderWarrantyService;
    item.IsActive = updated.IsActive;
    try { await db.SaveChangesAsync(); return Results.Ok(item); }
    catch (DbUpdateConcurrencyException) { return Results.Conflict("Record was modified by another user."); }
    catch (DbUpdateException) { return Results.Problem("Could not update complaint.", statusCode: 409); }
});

crm.MapDelete("/complaints/{id:int}", async (int id, TenantCrmDbContext db) =>
{
    var item = await db.Complaints.FindAsync(id);
    if (item is null) return Results.NotFound();
    item.IsActive = false;
    await db.SaveChangesAsync();
    return Results.Ok(item);
});

crm.MapPost("/complaints/{id:int}/restore", async (int id, TenantCrmDbContext db) =>
{
    var item = await db.Complaints.FindAsync(id);
    if (item is null) return Results.NotFound();
    item.IsActive = true;
    await db.SaveChangesAsync();
    return Results.Ok(item);
});

// â”€â”€ Feedbacks â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
crm.MapGet("/feedbacks", async (TenantCrmDbContext db, ClaimsPrincipal user) =>
{
    int? userBranchId = TenantPermissions.GetUserBranchId(user);
    var query = db.Feedbacks.AsNoTracking();
    if (!db.IsLegacyPrototypeTenantA && userBranchId.HasValue)
        query = query.Where(f => f.BranchId == userBranchId.Value);
    return Results.Ok(await query.OrderByDescending(x => x.CreatedAt).ToListAsync());
});

crm.MapPost("/feedbacks", async (Feedback feedback, TenantCrmDbContext db, ClaimsPrincipal user) =>
{
    var parentJob = await db.JobOrders.AsNoTracking().FirstOrDefaultAsync(j => j.JobOrderId == feedback.JobOrderId);
    if (parentJob == null) return Results.BadRequest("Select an existing job order.");
    if (feedback.JobOrderId <= 0) return Results.BadRequest("JobOrderId must be a positive integer.");
    if (feedback.RatingScore < 1 || feedback.RatingScore > 5) return Results.BadRequest("RatingScore must be between 1 and 5.");
    feedback.FeedbackId = 0;
    feedback.BranchId = TenantPermissions.ResolveOriginBranchId(user, requestedBranchId: feedback.BranchId, parentBranchId: parentJob.BranchId);
    feedback.CreatedAt = DateTime.UtcNow;
    db.Feedbacks.Add(feedback);
    try
    {
        await db.SaveChangesAsync();
        return Results.Created($"/crm/feedbacks/{feedback.FeedbackId}", feedback);
    }
    catch (DbUpdateException) { return Results.Problem("Could not save feedback. Check for database constraint violations.", statusCode: 409); }
});

crm.MapPut("/feedbacks/{id:int}", async (int id, Feedback updated, TenantCrmDbContext db) =>
{
    var item = await db.Feedbacks.FindAsync(id);
    if (item is null) return Results.NotFound();
    item.JobOrderId = updated.JobOrderId;
    if (updated.RowVersion is not { Length: > 0 }) return Results.BadRequest("Reload the record before saving.");
    db.Entry(item).Property("RowVersion").OriginalValue = updated.RowVersion;
    item.RatingScore = updated.RatingScore;
    item.PositiveRemarks = updated.PositiveRemarks;
    item.AreasForImprovement = updated.AreasForImprovement;
    item.IsActive = updated.IsActive;
    try { await db.SaveChangesAsync(); return Results.Ok(item); }
    catch (DbUpdateConcurrencyException) { return Results.Conflict("Record was modified by another user."); }
    catch (DbUpdateException) { return Results.Problem("Could not update feedback.", statusCode: 409); }
});

crm.MapDelete("/feedbacks/{id:int}", async (int id, TenantCrmDbContext db) =>
{
    var item = await db.Feedbacks.FindAsync(id);
    if (item is null) return Results.NotFound();
    item.IsActive = false;
    await db.SaveChangesAsync();
    return Results.Ok(item);
});

crm.MapPost("/feedbacks/{id:int}/restore", async (int id, TenantCrmDbContext db) =>
{
    var item = await db.Feedbacks.FindAsync(id);
    if (item is null) return Results.NotFound();
    item.IsActive = true;
    await db.SaveChangesAsync();
    return Results.Ok(item);
});

// â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
// /companies & /company-databases  (master DB)

        crm.MapPost("/inquiries/{id:int}/convert", async (int id, ConvertInquiryRequest request, TenantCrmDbContext db) =>
        {
            var optionsBuilder = new DbContextOptionsBuilder<TenantCrmDbContext>().UseSqlServer(db.Database.GetConnectionString(),
                sql => sql.EnableRetryOnFailure(3));
            if (db.UseLegacyCatalogTables) optionsBuilder.UseLegacyCatalogTables();
            var options = optionsBuilder.Options;
            int jobId = await Task.Run(() => InquiryConversion.Convert(() => new TenantCrmDbContext(options) { AuditActor = db.AuditActor, AuditBranchId = db.AuditBranchId },
                id, request.CustomerId, request.VehicleDetails ?? ""));
            return Results.Ok(new { JobOrderId = jobId });
        });

        crm.MapGet("/branches", async (bool? includeInactive, TenantCrmDbContext db, PlatformMasterDbContext master, ClaimsPrincipal user) =>
        {
            int? userBranchId = TenantPermissions.GetUserBranchId(user);
            var query = db.Branches.AsNoTracking();
            if (includeInactive != true)
                query = query.Where(b => b.IsActive);
            if (userBranchId.HasValue)
            {
                query = query.Where(b => b.BranchId == userBranchId.Value);
            }
            var branches = await query.OrderBy(b => b.BranchId).ToListAsync();
            if (db.IsLegacyPrototypeTenantA)
                return Results.Ok(branches);

            string tenantId = user.FindFirstValue("tenant_id") ?? "";
            var staffNames = (await db.Staff.AsNoTracking().ToListAsync()).ToDictionary(s => s.UserId, s => s.DisplayName);
            var memberships = string.IsNullOrWhiteSpace(tenantId)
                ? new List<TenantMembership>()
                : await master.Memberships.AsNoTracking().Where(m => m.TenantId == tenantId && m.IsActive).ToListAsync();

            var staffByBranchCode = memberships
                .Select(m => TenantPermissions.ExtractBranchCode(m.Role))
                .Where(c => !string.IsNullOrWhiteSpace(c))
                .GroupBy(c => c!, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.Count(), StringComparer.OrdinalIgnoreCase);

            var jobAggs = (await db.JobOrders.AsNoTracking()
                .Where(j => !j.IsArchived && j.BranchId != null)
                .GroupBy(j => j.BranchId!.Value)
                .Select(g => new
                {
                    BranchId = g.Key,
                    ActiveJobs = g.Count(j => j.Status != "Released" && j.Status != "Cancelled"),
                    CompletedJobs = g.Count(j => j.Status == "Completed" || j.Status == "Released")
                })
                .ToListAsync())
                .ToDictionary(x => x.BranchId);

            var payAggs = (await (from p in db.Payments.AsNoTracking()
                                  join j in db.JobOrders.AsNoTracking() on p.JobOrderId equals j.JobOrderId
                                  where !p.IsVoided && !j.IsArchived && j.BranchId != null
                                  group p by j.BranchId!.Value into g
                                  select new { BranchId = g.Key, Gross = g.Sum(x => x.AmountPaid) })
                .ToListAsync())
                .ToDictionary(x => x.BranchId, x => x.Gross);

            var refAggs = (await (from r in db.Refunds.AsNoTracking()
                                  join j in db.JobOrders.AsNoTracking() on r.JobOrderId equals j.JobOrderId
                                  where !j.IsArchived && j.BranchId != null
                                  group r by j.BranchId!.Value into g
                                  select new { BranchId = g.Key, Refunded = g.Sum(x => x.Amount) })
                .ToListAsync())
                .ToDictionary(x => x.BranchId, x => x.Refunded);

            var projected = branches.Select(b =>
            {
                string? mgrName = !string.IsNullOrWhiteSpace(b.ManagerUserId) && staffNames.TryGetValue(b.ManagerUserId, out var mn) ? mn : null;
                staffByBranchCode.TryGetValue(b.BranchCode, out int assignedCount);
                jobAggs.TryGetValue(b.BranchId, out var jAgg);
                payAggs.TryGetValue(b.BranchId, out decimal gross);
                refAggs.TryGetValue(b.BranchId, out decimal refAmt);
                decimal netCollections = Math.Max(0m, gross - refAmt);
                return new
                {
                    b.BranchId,
                    b.BranchCode,
                    b.BranchName,
                    b.Address,
                    b.ContactNumber,
                    b.ManagerUserId,
                    managerName = mgrName,
                    assignedStaffCount = assignedCount,
                    activeJobCount = jAgg?.ActiveJobs ?? 0,
                    completedJobCount = jAgg?.CompletedJobs ?? 0,
                    netCollections,
                    b.IsActive,
                    b.CreatedAtUtc
                };
            });
            return Results.Ok(projected);
        });

        crm.MapPost("/branches", async (TenantBranch request, TenantCrmDbContext db, ClaimsPrincipal user) =>
        {
            if (db.IsLegacyPrototypeTenantA)
                return Results.BadRequest(new { error = "Multi-branch management is not available on Plan A (Tenant A)." });
            if (!TenantPermissions.Has(user, "Staff.Manage"))
                return Results.Forbid();

            string code = (request.BranchCode ?? "").Trim().ToUpperInvariant();
            string name = (request.BranchName ?? "").Trim();
            if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name))
                return Results.BadRequest(new { error = "Branch code and branch name are required." });
            if (await db.Branches.AnyAsync(b => b.BranchCode == code))
                return Results.Conflict(new { error = $"Branch code '{code}' already exists." });

            string? managerUserId = string.IsNullOrWhiteSpace(request.ManagerUserId) ? null : request.ManagerUserId.Trim();
            if (managerUserId != null && !await db.Staff.AnyAsync(s => s.UserId == managerUserId && s.IsActive))
                return Results.BadRequest(new { error = "Selected branch manager must be an active employee." });

            var branch = new TenantBranch
            {
                BranchCode = code,
                BranchName = name,
                Address = request.Address?.Trim(),
                ContactNumber = request.ContactNumber?.Trim(),
                ManagerUserId = managerUserId,
                IsActive = true,
                CreatedAtUtc = DateTime.UtcNow
            };
            db.Branches.Add(branch);
            db.AuditEntries.Add(new AuditEntry
            {
                Actor = user.FindFirstValue(ClaimTypes.Name) ?? user.FindFirstValue(ClaimTypes.NameIdentifier) ?? db.AuditActor,
                EntityType = "Branch",
                Action = "Created",
                Changes = System.Text.Json.JsonSerializer.Serialize(new { branch.BranchCode, branch.BranchName, branch.ManagerUserId }),
                OccurredAtUtc = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
            return Results.Created($"/crm/branches/{branch.BranchId}", branch);
        });

        crm.MapPut("/branches/{id:int}", async (int id, TenantBranch request, TenantCrmDbContext db, PlatformMasterDbContext master, ClaimsPrincipal user) =>
        {
            if (db.IsLegacyPrototypeTenantA)
                return Results.BadRequest(new { error = "Multi-branch management is not available on Plan A (Tenant A)." });
            if (!TenantPermissions.Has(user, "Staff.Manage"))
                return Results.Forbid();

            var branch = await db.Branches.FindAsync(id);
            if (branch == null) return Results.NotFound(new { error = $"Branch #{id} not found." });

            string name = (request.BranchName ?? "").Trim();
            if (string.IsNullOrWhiteSpace(name))
                return Results.BadRequest(new { error = "Branch name is required." });

            string? managerUserId = string.IsNullOrWhiteSpace(request.ManagerUserId) ? null : request.ManagerUserId.Trim();
            if (managerUserId != null && !await db.Staff.AnyAsync(s => s.UserId == managerUserId && s.IsActive))
                return Results.BadRequest(new { error = "Selected branch manager must be an active employee." });

            if (branch.IsActive && !request.IsActive)
            {
                int activeJobsCount = await db.JobOrders.CountAsync(j => !j.IsArchived && j.BranchId == id && j.Status != "Released" && j.Status != "Cancelled");
                if (activeJobsCount > 0)
                    return Results.Conflict(new { error = $"Cannot deactivate '{branch.BranchName}' while {activeJobsCount} active job order(s) remain open." });

                string tenantId = user.FindFirstValue("tenant_id") ?? "";
                var activeMembers = string.IsNullOrWhiteSpace(tenantId)
                    ? new List<TenantMembership>()
                    : await master.Memberships.AsNoTracking().Where(m => m.TenantId == tenantId && m.IsActive).ToListAsync();
                int assignedStaff = activeMembers.Count(m => string.Equals(TenantPermissions.ExtractBranchCode(m.Role), branch.BranchCode, StringComparison.OrdinalIgnoreCase));
                if (assignedStaff > 0)
                    return Results.Conflict(new { error = $"Cannot deactivate '{branch.BranchName}' while {assignedStaff} employee(s) are still assigned. Transfer or remove them first." });
            }

            string action = branch.IsActive && !request.IsActive ? "Deactivated" : (!branch.IsActive && request.IsActive ? "Restored" : "Updated");
            branch.BranchName = name;
            branch.Address = request.Address?.Trim();
            branch.ContactNumber = request.ContactNumber?.Trim();
            branch.ManagerUserId = managerUserId;
            branch.IsActive = request.IsActive;
            db.AuditEntries.Add(new AuditEntry
            {
                Actor = user.FindFirstValue(ClaimTypes.Name) ?? user.FindFirstValue(ClaimTypes.NameIdentifier) ?? db.AuditActor,
                EntityType = "Branch",
                Action = action,
                Changes = System.Text.Json.JsonSerializer.Serialize(new { branch.BranchName, branch.Address, branch.ContactNumber, branch.ManagerUserId, branch.IsActive }),
                OccurredAtUtc = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
            return Results.Ok(branch);
        });

        crm.MapPut("/branches/{id:int}/employees", async (int id, BranchEmployeeAssignmentRequest request, TenantCrmDbContext db, PlatformMasterDbContext master, ClaimsPrincipal user) =>
        {
            if (db.IsLegacyPrototypeTenantA)
                return Results.BadRequest(new { error = "Multi-branch management is not available on Plan A (Tenant A)." });
            if (!TenantPermissions.Has(user, "Staff.Manage"))
                return Results.Forbid();

            var branch = await db.Branches.AsNoTracking().FirstOrDefaultAsync(b => b.BranchId == id && b.IsActive);
            if (branch == null) return Results.NotFound(new { error = $"Branch #{id} not found." });

            string tenantId = user.FindFirstValue("tenant_id") ?? "";
            string uid = (request.UserId ?? "").Trim();
            if (string.IsNullOrWhiteSpace(uid))
                return Results.BadRequest(new { error = "Employee UserId is required." });

            var member = await master.Memberships.FirstOrDefaultAsync(m => m.TenantId == tenantId && m.UserId == uid);
            TenantStaff? dirStaff = member == null
                ? await db.Staff.FirstOrDefaultAsync(s => s.UserId == uid && !s.HasLoginAccount && s.IsActive)
                : null;
            if (member == null && dirStaff == null)
                return Results.NotFound(new { error = "Employee record not found for this tenant." });

            string currentRole = member?.Role ?? dirStaff!.Role;
            string baseRole = TenantPermissions.ExtractBaseRole(currentRole);
            string action = (request.Action ?? "Assign").Trim();
            string actor = user.FindFirstValue(ClaimTypes.Name) ?? user.FindFirstValue(ClaimTypes.NameIdentifier) ?? db.AuditActor;
            string newRole;
            string auditChange;

            if (string.Equals(action, "Remove", StringComparison.OrdinalIgnoreCase))
            {
                newRole = baseRole;
                auditChange = $"Removed from branch {branch.BranchCode} (role reset to {baseRole})";
            }
            else if (string.Equals(action, "Transfer", StringComparison.OrdinalIgnoreCase))
            {
                if (!request.TargetBranchId.HasValue || request.TargetBranchId.Value <= 0)
                    return Results.BadRequest(new { error = "TargetBranchId is required for transfer." });
                var target = await db.Branches.AsNoTracking().FirstOrDefaultAsync(b => b.BranchId == request.TargetBranchId.Value && b.IsActive);
                if (target == null) return Results.NotFound(new { error = "Target branch not found." });

                newRole = $"{baseRole}:{target.BranchCode}";
                auditChange = $"Transferred from branch {branch.BranchCode} to {target.BranchCode}";
            }
            else
            {
                newRole = $"{baseRole}:{branch.BranchCode}";
                auditChange = $"Assigned to branch {branch.BranchCode} ({newRole})";
            }

            if (member != null)
            {
                member.Role = newRole;
                member.UpdatedAtUtc = DateTime.UtcNow;
                var profile = await db.Staff.FirstOrDefaultAsync(s => s.UserId == uid);
                if (profile != null) profile.Role = newRole;
            }
            else if (dirStaff != null)
            {
                dirStaff.Role = newRole;
            }

            master.StaffAccessAudits.Add(new StaffAccessAudit
            {
                TenantId = tenantId,
                UserId = uid,
                Actor = actor,
                Change = auditChange,
                OccurredAtUtc = DateTime.UtcNow
            });

            await db.SaveChangesAsync();
            await master.SaveChangesAsync();
            return Results.Ok(new { userId = uid, role = newRole, branchCode = TenantPermissions.ExtractBranchCode(newRole) ?? "" });
        });

        crm.MapGet("/analytics", async (TenantCrmDbContext db) =>
        {
            var totalCustomers = await db.Customers.CountAsync(c => c.IsActive);
            var totalJobs = await db.JobOrders.CountAsync(j => !j.IsArchived);
            var completedJobs = await db.JobOrders.CountAsync(j => !j.IsArchived && (j.Status == "Completed" || j.Status == "Released"));
            var totalPaid = await db.Payments.Where(p => !p.IsVoided).SumAsync(p => (decimal?)p.AmountPaid) ?? 0m;
            var totalRefunded = await db.Refunds.SumAsync(r => (decimal?)r.Amount) ?? 0m;
            var totalRevenue = Math.Max(0m, totalPaid - totalRefunded);

            var repeatCustomers = await db.JobOrders.AsNoTracking()
                .Where(j => j.CustomerId.HasValue && (j.Status == "Completed" || j.Status == "Released"))
                .GroupBy(j => j.CustomerId!.Value)
                .CountAsync(g => g.Count() >= 2);
            double retentionRate = totalCustomers > 0 ? Math.Round((double)repeatCustomers / totalCustomers * 100.0, 1) : 0.0;

            return Results.Ok(new
            {
                TotalCustomers = totalCustomers,
                TotalJobs = totalJobs,
                CompletedJobs = completedJobs,
                TotalRevenue = totalRevenue,
                Kpis = new
                {
                    RetentionRate = retentionRate,
                    JobCompletionRate = totalJobs > 0 ? Math.Round((double)completedJobs / totalJobs * 100.0, 1) : 0.0
                },
                Graphs = new[]
                {
                    "Monthly Revenue Trend",
                    "Customer Retention Rate",
                    "Service Demand Analysis",
                    "Inquiry-to-Job Order Conversion",
                    "Customer Complaint Analysis",
                    "Customer Satisfaction Analysis"
                },
                GeneratedAtUtc = DateTime.UtcNow
            });
        });
    }
}
record ConvertInquiryRequest(int? CustomerId, string? VehicleDetails);
record StatusUpdate(string? Status, string? ResolutionStatus, string? ActionTaken = null, string? MessageDetails = null);
