using System.Data;
using crm.domain.entities;
using CRM.infrastructure.data;
using Microsoft.EntityFrameworkCore;

namespace CRM.infrastructure.services;

public static class InquiryConversion
{
    public static int Convert(Func<DbContext> factory, int inquiryId, int? customerId, string vehicle)
    {
        using var db = factory();
        return db.Database.CreateExecutionStrategy().Execute(() =>
        {
            using var tx = db.Database.BeginTransaction(IsolationLevel.Serializable);
            var inquiry = db.Set<Inquiry>().FromSqlInterpolated($"SELECT * FROM Inquiries WITH (UPDLOCK,HOLDLOCK) WHERE InquiryId = {inquiryId}").Single();
            if (inquiry.ConvertedJobOrderId is int existing) return existing;
            if (!inquiry.IsActive) throw new InvalidOperationException("Reactivate the inquiry before converting it.");
            customerId ??= inquiry.CustomerId;
            if (customerId == null)
            {
                if (string.IsNullOrWhiteSpace(inquiry.CustomerName) || string.IsNullOrWhiteSpace(inquiry.ContactNumber))
                    throw new InvalidOperationException("Select a registered customer or complete the inquiry's customer name and contact number.");
                string inqName = inquiry.CustomerName.Trim();
                string inqContact = inquiry.ContactNumber.Trim();
                bool matchExists = db.Set<Customer>().AsNoTracking()
                    .AsEnumerable()
                    .Any(c => string.Equals(c.FullName, inqName, StringComparison.OrdinalIgnoreCase)
                           || string.Equals(c.ContactNumber, inqContact, StringComparison.OrdinalIgnoreCase));
                if (matchExists)
                    throw new InvalidOperationException("A possible customer match exists. Select that customer explicitly before converting.");
                var customer = new Customer { FullName = inquiry.CustomerName.Trim(), ContactNumber = inquiry.ContactNumber.Trim(), BranchId = inquiry.BranchId ?? 1 };
                db.Set<Customer>().Add(customer); db.SaveChanges();
                customerId = customer.CustomerId;
            }
            if (string.IsNullOrWhiteSpace(vehicle)) vehicle = inquiry.VehicleDetails;
            if (string.IsNullOrWhiteSpace(vehicle)) throw new InvalidOperationException("Enter vehicle details before converting.");
            var job = new JobOrder { CustomerId = customerId, VehicleId = inquiry.VehicleId, BranchId = inquiry.BranchId ?? 1, EstimateId = "Inquiry #" + inquiryId,
                VehicleDetails = vehicle.Trim(), InquiryNotes = inquiry.MessageDetails, StartedAt = default, CreatedAt = DateTime.UtcNow };
            db.Set<JobOrder>().Add(job); db.SaveChanges();
            inquiry.CustomerId = customerId;
            inquiry.ConvertedJobOrderId = job.JobOrderId;
            inquiry.Status = "Converted";
            db.SaveChanges(); tx.Commit();
            return job.JobOrderId;
        });
    }
}
