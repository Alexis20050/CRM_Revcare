#nullable enable
using System.Text.Json;
using crm.domain.entities;
using CRM.infrastructure.data;
using CRM.infrastructure.services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CRM.api;

internal static class TenantBSeeder
{
    public static async Task ProvisionTenantBAsync(IServiceProvider services, IConfiguration configuration)
    {
        var masterConnection = configuration.GetConnectionString("PlatformMaster")
            ?? throw new InvalidOperationException("Configure PlatformMaster.");
        var tenantBConn = configuration.GetConnectionString("TenantB")
            ?? throw new InvalidOperationException("Configure TenantB.");

        using var scope = services.CreateScope();
        var master = scope.ServiceProvider.GetRequiredService<PlatformMasterDbContext>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();

        await using var db = new TenantCrmDbContext(
            new DbContextOptionsBuilder<TenantCrmDbContext>()
                .UseSqlServer(tenantBConn, sql => sql.EnableRetryOnFailure(3))
                .Options);
        await db.Database.MigrateAsync();

        var now = DateTime.UtcNow;
        string staffPassword = configuration["Bootstrap:StaffPassword"] ?? "LocalDev!Staff2026";

        // 1. Update owner_b display name to Marco Alvarez and ensure TenantStaff role/active flags
        var ownerUser = await users.FindByNameAsync("owner_b");
        if (ownerUser != null)
        {
            if (Environment.GetCommandLineArgs().Contains("--reset-owner-b", StringComparer.OrdinalIgnoreCase))
            {
                await users.SetLockoutEndDateAsync(ownerUser, null);
                await users.ResetAccessFailedCountAsync(ownerUser);
                string ownerBPass = configuration["Bootstrap:OwnerBPassword"] ?? "LocalDev!OwnerB2026";
                await users.RemovePasswordAsync(ownerUser);
                var addPassRes = await users.AddPasswordAsync(ownerUser, ownerBPass);
                if (!addPassRes.Succeeded)
                    throw new InvalidOperationException("Failed to set owner_b password: " + string.Join("; ", addPassRes.Errors.Select(e => e.Description)));
            }
            var ownerMem = await master.Memberships.SingleOrDefaultAsync(m => m.UserId == ownerUser.Id && m.TenantId == "tenant-b");
            if (ownerMem != null && (string.IsNullOrWhiteSpace(ownerMem.DisplayName) || ownerMem.DisplayName == "owner_b"))
            {
                ownerMem.DisplayName = "Marco Alvarez";
                ownerMem.UpdatedAtUtc = now;
            }
            var ownerProfile = await db.Staff.FindAsync(ownerUser.Id);
            if (ownerProfile != null)
            {
                ownerProfile.DisplayName = "Marco Alvarez";
                ownerProfile.Role = "OwnerManager";
                ownerProfile.IsActive = true;
                ownerProfile.HasLoginAccount = true;
            }
        }

        // 2. Provision isolated Tenant B login staff + Bay PINs
        var loginRoster = new (string Username, string DisplayName, string Role, string? Pin)[]
        {
            ("b_advisor", "Bianca Navarro", "ServiceAdvisor", null),
            ("b_lead", "Carlo Evangelista", "LeadMechanic", "1111"),
            ("b_mech", "Derrick Soriano", "AutomotiveMechanic", "2222"),
            ("b_detailer", "Nathaniel Cruz", "DetailingTechnician", "3333")
        };

        foreach (var (username, displayName, role, pin) in loginRoster)
        {
            var identityUser = await users.FindByNameAsync(username);
            if (identityUser == null)
            {
                identityUser = new IdentityUser(username) { LockoutEnabled = true };
                var createRes = await users.CreateAsync(identityUser, staffPassword);
                if (!createRes.Succeeded)
                    throw new InvalidOperationException($"Failed to create '{username}': {string.Join("; ", createRes.Errors.Select(e => e.Description))}");
            }

            if (!await master.Memberships.AnyAsync(m => m.UserId == identityUser.Id && m.TenantId == "tenant-b"))
            {
                master.Memberships.Add(new TenantMembership
                {
                    UserId = identityUser.Id,
                    TenantId = "tenant-b",
                    Role = role,
                    DisplayName = displayName,
                    ProfileProvisioningStatus = "Synced",
                    IsActive = true,
                    CreatedAtUtc = now,
                    UpdatedAtUtc = now
                });
            }

            var staffProfile = await db.Staff.FindAsync(identityUser.Id);
            if (staffProfile == null)
            {
                db.Staff.Add(new TenantStaff
                {
                    UserId = identityUser.Id,
                    DisplayName = displayName,
                    Role = role,
                    IsActive = true,
                    HasLoginAccount = true,
                    PinHash = !string.IsNullOrWhiteSpace(pin) ? BayPinHelper.HashPin(identityUser.Id, pin) : null
                });
            }
            else if (string.IsNullOrWhiteSpace(staffProfile.PinHash) && !string.IsNullOrWhiteSpace(pin))
            {
                staffProfile.Role = role;
                staffProfile.IsActive = true;
                staffProfile.HasLoginAccount = true;
                staffProfile.PinHash = BayPinHelper.HashPin(identityUser.Id, pin);
            }
        }

        // 3. Provision shared-bay directory technicians for Tenant B
        var directoryRoster = new (string DisplayName, string Role, string Pin)[]
        {
            ("Kenneth Ramos", "AutomotiveMechanic", "4444"),
            ("Adrian Gomez", "DetailingTechnician", "5555")
        };

        var existingDirStaffB = (await db.Staff.AsNoTracking().Where(s => !s.HasLoginAccount).ToListAsync())
            .Select(s => s.DisplayName)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var (displayName, role, pin) in directoryRoster)
        {
            if (!existingDirStaffB.Contains(displayName))
            {
                string dirId = Guid.NewGuid().ToString();
                db.Staff.Add(new TenantStaff
                {
                    UserId = dirId,
                    DisplayName = displayName,
                    Role = role,
                    IsActive = true,
                    HasLoginAccount = false,
                    PinHash = BayPinHelper.HashPin(dirId, pin)
                });
            }
        }

        await master.SaveChangesAsync();
        await db.SaveChangesAsync();

        // 4. Ensure full 20-service catalog in RevCare_TenantB
        foreach (var svc in JobServices.DetailedCatalog)
        {
            var existingSvc = await db.Services.FirstOrDefaultAsync(s => s.Name == svc.Name);
            if (existingSvc == null)
            {
                db.Services.Add(new ServiceOffering
                {
                    Name = svc.Name,
                    Price = svc.Price,
                    Category = svc.Category,
                    StandardHours = svc.StandardHours,
                    IsActive = true
                });
            }
        }
        await db.SaveChangesAsync();

        // 5. Idempotent realistic multi-month operational & CRM seed (>= 200 per needed module)
        int existingInsuranceCount = await db.AuditEntries.AsNoTracking()
            .CountAsync(a => a.EntityType == "InsuranceClaim" && a.Action == "Created");

        bool alreadySeeded200 = await db.Customers.CountAsync() >= 200
            && await db.Inquiries.CountAsync() >= 200
            && await db.Estimates.CountAsync() >= 200
            && await db.JobOrders.CountAsync() >= 200
            && await db.Payments.CountAsync() >= 200
            && await db.Complaints.CountAsync() >= 200
            && await db.Feedbacks.CountAsync() >= 200
            && await db.BusinessActions.CountAsync() >= 200
            && await db.RetentionOutreaches.CountAsync() >= 200
            && await db.Appointments.CountAsync() >= 200
            && await db.PromotionRedemptions.AnyAsync()
            && existingInsuranceCount >= 200;
        await BackfillMissingBranchOriginAsync(db);
        if (alreadySeeded200)
            return;

        db.AuditActor = "Marco Alvarez";
        db.StaffValidator = uid =>
        {
            var s = db.Staff.AsNoTracking().FirstOrDefault(x => x.UserId == uid);
            return s == null ? (false, false, "") : (true, s.IsActive, s.Role);
        };

        await SeedOperationalAndBiDataAsync(db, now);
    }

    private static async Task SeedOperationalAndBiDataAsync(TenantCrmDbContext db, DateTime now)
    {
        var allStaffB = await db.Staff.ToListAsync();
        var mechStaff = allStaffB.First(s => s.DisplayName == "Derrick Soriano");
        var dirMech = allStaffB.First(s => s.DisplayName == "Kenneth Ramos");
        var detStaff = allStaffB.First(s => s.DisplayName == "Nathaniel Cruz");
        var dirDet = allStaffB.First(s => s.DisplayName == "Adrian Gomez");
        var leadStaff = allStaffB.First(s => s.DisplayName == "Carlo Evangelista");

        // 1. Top up Customers & Vehicles to at least 210 (guaranteeing unique FullNames)
        var firstNames = new[] { "Gabriel", "Camille", "Rafael", "Patricia", "Jericho", "Samantha", "Lorenzo", "Angela", "Miguel", "Katrina", "Dominic", "Clarissa", "Tristan", "Beatrice", "Enzo", "Nicole", "Paolo", "Hannah", "Victor", "Isabella", "Mateo", "Sofia", "Daniel", "Bianca", "Lucas", "Andrea", "Marco", "Julia", "Alyssa", "Christian", "Danielle", "Patrick", "Vanessa", "Kevin", "Stephanie", "Brandon" };
        var lastNames = new[] { "Mendoza", "Villanueva", "Bautista", "Lim", "Tan", "Ong", "Reyes", "Castillo", "Aquino", "Sy", "Velasco", "Chua", "Ocampo", "Flores", "Mercado", "David", "Sarmiento", "Panganiban", "Soriano", "Navarro", "Evangelista", "Cruz", "Gomez", "Ramos", "Santos", "Torres", "Salazar", "Alvarez", "Garcia", "Fernandez", "Dizon", "Pascual", "De Leon", "Aguilar", "Bustos", "Manalo" };
        var makes = new[] { ("Toyota", "Vios 1.3 XLE"), ("Honda", "Civic RS"), ("Mitsubishi", "Montero Sport"), ("Mazda", "CX-5 AWD"), ("Ford", "Ranger Wildtrak"), ("Hyundai", "Tucson CRDi"), ("Nissan", "Terra VL"), ("Toyota", "Fortuner LTD"), ("Suzuki", "Jimny GLX"), ("Honda", "BR-V VX"), ("Kia", "Seltos SX"), ("Toyota", "Innova Zenix") };
        var colors = new[] { "Pearl White", "Graphite Gray", "Midnight Black", "Silver Metallic", "Deep Blue" };

        var customers = await db.Customers.OrderBy(c => c.CustomerId).ToListAsync();
        var vehicles = await db.Vehicles.OrderBy(v => v.VehicleId).ToListAsync();
        var usedCustomerNames = new HashSet<string>(customers.Select(c => c.FullName), StringComparer.OrdinalIgnoreCase);

        int existingCustCount = customers.Count;
        int nameCursor = existingCustCount;
        for (int i = existingCustCount; i < 210; i++)
        {
            int daysAgo = 3 + ((i * 7) % 172);
            string firstName, lastName, fullName;
            int attempts = 0;
            do
            {
                int fnIdx = (nameCursor + attempts) % firstNames.Length;
                int lnIdx = ((nameCursor + attempts) * 5 + 1 + ((nameCursor + attempts) / firstNames.Length)) % lastNames.Length;
                firstName = firstNames[fnIdx];
                lastName = lastNames[lnIdx];
                fullName = $"{firstName} {lastName}";
                attempts++;
            }
            while (!usedCustomerNames.Add(fullName) && attempts < firstNames.Length * lastNames.Length);
            nameCursor += attempts;
            var c = new Customer
            {
                FirstName = firstName,
                LastName = lastName,
                FullName = fullName,
                ContactNumber = $"0917-{(200 + (i % 700)):D3}-{(1000 + ((i * 7) % 8999)):D4}",
                Email = $"cust{i + 1}@tenantb.example.com",
                IsActive = true,
                CreatedAt = now.AddDays(-daysAgo - 5)
            };
            db.Customers.Add(c);
            await db.SaveChangesAsync();
            customers.Add(c);

            var (mk, md) = makes[i % makes.Length];
            var v = new Vehicle
            {
                CustomerId = c.CustomerId,
                PlateNumber = $"NB{(char)('A' + (i % 26))}{i / 26}-{(1000 + ((i * 13) % 8999)):D4}",
                Make = mk,
                Model = md,
                Year = 2020 + (i % 6),
                Color = colors[i % colors.Length],
                CreatedAt = c.CreatedAt
            };
            db.Vehicles.Add(v);
            await db.SaveChangesAsync();
            vehicles.Add(v);
        }

        var vehByCustomer = vehicles.Where(v => v.CustomerId.HasValue).GroupBy(v => v.CustomerId!.Value).ToDictionary(g => g.Key, g => g.First());
        var services = await db.Services.AsNoTracking().ToListAsync();
        var methods = new[] { "Cash", "Card", "GCash" };

        // 2. Top up JobOrders, JobTasks, Payments, and Refunds to at least 260 Jobs / 210+ Payments (ensuring >= 205 Completed/Released for Feedbacks)
        var allJobs = await db.JobOrders.OrderBy(j => j.JobOrderId).ToListAsync();
        int jobsNeeded = Math.Max(0, 260 - allJobs.Count);
        var newlyCreatedJobs = new List<JobOrder>();

        for (int idx = 0; idx < jobsNeeded; idx++)
        {
            int custIdx = idx % Math.Min(customers.Count, 175); // Repeat visits across 175 customers for realistic retention!
            var cust = customers[custIdx];
            var veh = vehByCustomer[cust.CustomerId];
            int daysAgo = 1 + ((idx * 11) % 175);
            DateTime created = now.AddDays(-daysAgo);

            var svc1 = services[(idx * 3) % services.Count];
            var svc2 = services[(idx * 5 + 2) % services.Count];
            var pickedSvcs = idx % 3 == 0 ? new List<ServiceOffering> { svc1, svc2 } : new List<ServiceOffering> { svc1 };
            decimal estCost = Math.Max(1500m, pickedSvcs.Sum(s => s.Price));

            string targetStatus = (idx % 12) switch
            {
                0 or 1 or 2 or 3 or 4 or 5 or 6 => "Released",
                7 or 8 => "Completed",
                9 => "In Progress",
                10 => "In Queue",
                _ => idx % 24 == 11 ? "Cancelled" : "Released"
            };

            bool hasMech = pickedSvcs.Any(s => MechanicEligibilityService.ClassifyServiceName(s.Name) == WorkshopJobCategory.Mechanical);
            bool hasDet = pickedSvcs.Any(s => MechanicEligibilityService.ClassifyServiceName(s.Name) == WorkshopJobCategory.Detailing);
            var leadOrMech = hasMech && hasDet ? leadStaff : hasDet ? detStaff : mechStaff;

            var job = new JobOrder
            {
                CustomerId = cust.CustomerId,
                VehicleId = veh.VehicleId,
                BranchId = 1,
                VehicleDetails = $"{veh.PlateNumber} - {veh.Make} {veh.Model}",
                Status = "In Queue",
                TotalEstimatedCost = estCost,
                AssignedMechanicUserId = leadOrMech.UserId,
                AssignedMechanic = hasMech && hasDet ? $"{leadStaff.DisplayName} (Lead) + Team" : leadOrMech.DisplayName,
                InquiryNotes = $"Tenant B service intake #{idx + 1} for {veh.Make} {veh.Model}",
                CreatedAt = created,
                StartedAt = DateTime.MinValue
            };
            db.JobOrders.Add(job);
            await db.SaveChangesAsync();
            allJobs.Add(job);
            newlyCreatedJobs.Add(job);

            var createdTasks = new List<(JobTask Task, ServiceOffering Service, TenantStaff Assignee)>();
            foreach (var svc in pickedSvcs)
            {
                bool isDet = MechanicEligibilityService.ClassifyServiceName(svc.Name) == WorkshopJobCategory.Detailing;
                var assignee = isDet
                    ? (idx % 2 == 0 ? detStaff : dirDet)
                    : (idx % 2 == 0 ? mechStaff : dirMech);

                var jt = new JobTask
                {
                    JobOrderId = job.JobOrderId,
                    ServiceId = svc.Name,
                    ServiceNameSnapshot = svc.Name,
                    CategorySnapshot = isDet ? "Detailing" : "Mechanical",
                    AgreedPrice = svc.Price,
                    Status = "Pending",
                    Remarks = "Scheduled"
                };
                db.JobTasks.Add(jt);
                await db.SaveChangesAsync();

                db.TaskAssignments.Add(new TaskAssignment { JobTaskId = jt.JobTaskId, UserId = assignee.UserId });
                createdTasks.Add((jt, svc, assignee));
            }
            await db.SaveChangesAsync();

            if (targetStatus is "Released" or "Completed" or "In Progress" or "Cancelled")
            {
                decimal payAmt = targetStatus == "Released" ? estCost : decimal.Round(estCost * 0.5m, 2);
                string payMethod = methods[idx % methods.Length];
                var payment = new Payment
                {
                    JobOrderId = job.JobOrderId,
                    BranchId = 1,
                    AmountPaid = payAmt,
                    PaymentMethod = payMethod,
                    PaymentType = targetStatus == "Released" ? "Full Payment" : "Downpayment",
                    PaymentPurpose = targetStatus == "Released" ? "FinalSettlement" : "Deposit",
                    PayerType = "Customer",
                    SubmissionId = Guid.NewGuid(),
                    CreatedAt = created.AddHours(1)
                };
                db.Payments.Add(payment);
                await db.SaveChangesAsync();

                if (targetStatus == "Cancelled")
                {
                    var cancelReq = new JobCancellationRequest
                    {
                        JobOrderId = job.JobOrderId,
                        ReasonCategory = "Customer requested cancellation",
                        ReasonExplanation = "Schedule conflict",
                        Status = "Approved",
                        RequestedBy = "Bianca Navarro",
                        RequestedAtUtc = created.AddHours(3),
                        TotalPaidAtRequest = payAmt,
                        IncurredCharges = 0m,
                        ProposedRefund = payAmt,
                        ApprovedRefund = payAmt,
                        ReviewJustification = "Approved refund before bay start",
                        ReviewedBy = "Marco Alvarez",
                        ReviewedAtUtc = created.AddHours(4)
                    };
                    db.JobCancellationRequests.Add(cancelReq);
                    await db.SaveChangesAsync();

                    db.Refunds.Add(new Refund
                    {
                        JobOrderId = job.JobOrderId,
                        PaymentId = payment.PaymentId,
                        CancellationRequestId = cancelReq.RequestId,
                        Amount = payAmt,
                        RefundMethod = payMethod,
                        RecipientName = cust.FullName,
                        Reason = "Full refund on cancelled job",
                        AuthorizedBy = "Marco Alvarez",
                        SubmissionId = Guid.NewGuid(),
                        RefundDateUtc = created.AddHours(5),
                        CreatedAtUtc = created.AddHours(5)
                    });
                    await db.SaveChangesAsync();
                }
            }

            if (targetStatus == "Cancelled")
            {
                job.Status = "Cancelled";
                job.CancelledAtUtc = created.AddHours(5);
                job.CancellationReason = "Schedule conflict";
                job.CancelledBy = "Bianca Navarro";
                foreach (var item in createdTasks) item.Task.Status = "Cancelled";
                await db.SaveChangesAsync();
            }
            else if (targetStatus is "In Progress" or "Completed" or "Released")
            {
                DateTime started = created.AddHours(2);
                DateTime completed = created.AddHours(5 + (idx % 5));
                job.Status = "In Progress";
                job.StartedAt = started;
                foreach (var item in createdTasks)
                {
                    item.Task.Status = "Ongoing";
                    item.Task.Remarks = "In bay";
                    bool isDet = MechanicEligibilityService.ClassifyServiceName(item.Service.Name) == WorkshopJobCategory.Detailing;
                    db.TaskWork.Add(new TaskWork
                    {
                        JobTaskId = item.Task.JobTaskId,
                        ServiceNameAtApproval = item.Service.Name,
                        ReferencePriceAtApproval = item.Service.Price,
                        StartedAtUtc = started,
                        SubmittedBy = $"{item.Assignee.DisplayName} (via {(isDet ? "b_detailer" : "b_mech")})"
                    });
                }
                await db.SaveChangesAsync();

                if (targetStatus is "Completed" or "Released")
                {
                    foreach (var item in createdTasks)
                    {
                        item.Task.Status = "Done";
                        item.Task.Remarks = $"Completed by {item.Assignee.DisplayName}";
                        var tw = await db.TaskWork.FindAsync(item.Task.JobTaskId);
                        if (tw != null) tw.FinishedAtUtc = completed;
                    }
                    await db.SaveChangesAsync();

                    job.Status = "Completed";
                    job.CompletedAt = completed;
                    await db.SaveChangesAsync();

                    if (targetStatus == "Released")
                    {
                        job.Status = "Released";
                        await db.SaveChangesAsync();
                    }
                }
            }
        }

        // 3. Top up Linked Inquiries & Estimates to at least 55 each (with realistic non-redundant messages)
        var inquiryTopics = new[]
        {
            "20,000 km preventive maintenance and synthetic oil change",
            "Weak cabin cooling in heavy traffic; requesting AC recharge and leak check",
            "Front brake pad squeal and rotor inspection quote",
            "Full exterior detailing and 2-year ceramic coating package",
            "Check engine light diagnostics and throttle body cleaning",
            "Suspension knocking over speed bumps; underchassis check",
            "40,000 km PMS with transmission fluid and spark plug replacement",
            "Scratch and dent touch-up on rear quarter panel for insurance estimate"
        };

        var existingInquiries = await db.Inquiries.OrderBy(i => i.InquiryId).ToListAsync();
        var seenConvertedJobs = new HashSet<int>();
        for (int idx = 0; idx < existingInquiries.Count; idx++)
        {
            var ex = existingInquiries[idx];
            if (ex.ConvertedJobOrderId.HasValue && !seenConvertedJobs.Add(ex.ConvertedJobOrderId.Value))
            {
                ex.ConvertedJobOrderId = null;
                if (ex.Status == "Converted") ex.Status = "Responded";
            }
            if (ex.MessageDetails.StartsWith("Service inquiry #", StringComparison.OrdinalIgnoreCase))
            {
                ex.MessageDetails = $"{inquiryTopics[idx % inquiryTopics.Length]} ({ex.VehicleDetails})";
            }
        }
        await db.SaveChangesAsync();

        int existingInqCount = existingInquiries.Count;
        int existingEstCount = await db.Estimates.CountAsync();
        var unlinkedJobs = allJobs.Where(j => !seenConvertedJobs.Contains(j.JobOrderId)).ToList();
        var platforms = new[] { "Walk-in", "Facebook", "Call", "Referral" };

        for (int i = existingInqCount; i < 210; i++)
        {
            var cust = customers[i % customers.Count];
            var veh = vehByCustomer[cust.CustomerId];
            bool canConvert = (i % 5 != 4) && unlinkedJobs.Count > 0;
            JobOrder? linkedJob = canConvert ? unlinkedJobs[0] : null;
            if (linkedJob != null)
            {
                unlinkedJobs.RemoveAt(0);
                seenConvertedJobs.Add(linkedJob.JobOrderId);
            }

            bool hasEstimate = linkedJob != null || (i % 4 != 3);
            bool approved = linkedJob != null || (i % 3 == 0);
            DateTime inqDate = linkedJob != null ? linkedJob.CreatedAt.AddDays(-1) : now.AddDays(-((i * 3) % 160) - 1);
            string vehLabel = $"{veh.PlateNumber} - {veh.Make} {veh.Model}";

            var inq = new Inquiry
            {
                CustomerId = cust.CustomerId,
                VehicleId = veh.VehicleId,
                CustomerName = cust.FullName,
                ContactNumber = cust.ContactNumber,
                InquiryPlatform = platforms[i % platforms.Length],
                VehicleDetails = vehLabel,
                MessageDetails = $"{inquiryTopics[i % inquiryTopics.Length]} ({veh.Make} {veh.Model})",
                Status = linkedJob != null ? "Converted" : (hasEstimate ? "Responded" : "Unanswered"),
                ConvertedJobOrderId = linkedJob?.JobOrderId,
                IsActive = true,
                CreatedAt = inqDate
            };
            db.Inquiries.Add(inq);
            await db.SaveChangesAsync();

            if (hasEstimate || existingEstCount < 205)
            {
                existingEstCount++;
                var est = new Estimate
                {
                    EstimateNumber = $"EST-B-{existingEstCount + 100:D5}",
                    CustomerId = cust.CustomerId,
                    VehicleId = veh.VehicleId,
                    InquiryId = inq.InquiryId,
                    Status = linkedJob != null ? "Converted" : (approved ? "Approved" : "Draft"),
                    TotalAmount = linkedJob?.TotalEstimatedCost ?? (2500m + (i % 6) * 750m),
                    ApprovedAt = approved ? inqDate.AddHours(6) : null,
                    Notes = $"Estimate for {inquiryTopics[i % inquiryTopics.Length]}",
                    CreatedAt = inqDate.AddHours(2)
                };
                db.Estimates.Add(est);
                await db.SaveChangesAsync();
                db.EstimateLines.Add(new EstimateLine
                {
                    EstimateId = est.EstimateId,
                    Description = inquiryTopics[i % inquiryTopics.Length],
                    Quantity = 1m,
                    UnitPrice = est.TotalAmount,
                    LineTotal = est.TotalAmount
                });
                await db.SaveChangesAsync();
                if (linkedJob != null && !linkedJob.ApprovedEstimateId.HasValue)
                {
                    linkedJob.ApprovedEstimateId = est.EstimateId;
                    await db.SaveChangesAsync();
                }
            }
        }

        // 4. Deduplicate & Top up Feedbacks to at least 52 (1-to-1 per Completed/Released job)
        var allFeedbacks = await db.Feedbacks.OrderBy(f => f.FeedbackId).ToListAsync();
        var existingFbJobIds = new HashSet<int>();
        var pos5 = new[]
        {
            "Thorough diagnostics and the advisor sent clear photo updates before work started.",
            "Car drives noticeably smoother after the PMS; released right on the promised time.",
            "Clean bay work and zero surprise charges on the final receipt.",
            "Detailing finish looks showroom-fresh and interior odor is completely gone."
        };
        var pos4 = new[]
        {
            "Good repair quality overall and polite staff at the reception counter.",
            "Solid workmanship on the brakes; waiting area was comfortable."
        };
        var lowNotes = new[]
        {
            "Send SMS progress updates earlier when parts delivery is delayed.",
            "Reduce queue wait time during Saturday morning vehicle release.",
            "Provide a clearer itemized breakdown before requesting final settlement."
        };

        for (int idx = 0; idx < allFeedbacks.Count; idx++)
        {
            var fb = allFeedbacks[idx];
            if (!existingFbJobIds.Add(fb.JobOrderId))
            {
                db.Feedbacks.Remove(fb);
                continue;
            }
            if (fb.PositiveRemarks is "Prompt service and transparent update." or "Vehicle returned.")
            {
                fb.PositiveRemarks = fb.RatingScore >= 5 ? pos5[idx % pos5.Length] : (fb.RatingScore == 4 ? pos4[idx % pos4.Length] : "Service completed and vehicle released.");
                if (fb.RatingScore <= 3) fb.AreasForImprovement = lowNotes[idx % lowNotes.Length];
            }
        }
        await db.SaveChangesAsync();

        var eligibleFbJobs = allJobs.Where(j => j.Status is "Completed" or "Released" && !existingFbJobIds.Contains(j.JobOrderId)).ToList();
        int fbCount = existingFbJobIds.Count;
        var ratingPattern = new[] { 5, 5, 4, 5, 4, 5, 3, 4, 2, 5, 4, 1, 5, 4 };
        int fbIdx = 0;
        while (fbCount < 205 && fbIdx < eligibleFbJobs.Count)
        {
            var j = eligibleFbJobs[fbIdx];
            int score = ratingPattern[fbIdx % ratingPattern.Length];
            db.Feedbacks.Add(new Feedback
            {
                JobOrderId = j.JobOrderId,
                RatingScore = score,
                PositiveRemarks = score >= 5 ? pos5[fbIdx % pos5.Length] : (score == 4 ? pos4[fbIdx % pos4.Length] : "Service completed and vehicle released."),
                AreasForImprovement = score <= 3 ? lowNotes[fbIdx % lowNotes.Length] : "",
                IsActive = true,
                CreatedAt = (j.CompletedAt ?? j.CreatedAt).AddHours(3)
            });
            fbCount++;
            fbIdx++;
        }
        await db.SaveChangesAsync();

        // 5. Deduplicate & Top up Complaints to at least 52 across all 6 categories
        var complaintCats = new[] { "Service delays", "Service quality", "Communication", "Pricing concerns", "Warranty concerns", "Other" };
        var catDescriptions = new Dictionary<string, string[]>
        {
            ["Service delays"] = ["Vehicle release ran 3 hours past promised afternoon slot.", "Parts procurement delay extended bay stay by one day."],
            ["Service quality"] = ["Faint brake squeal persisted after initial pad replacement.", "Water spots remained on rear glass after exterior wash."],
            ["Communication"] = ["Customer was not notified before additional labor was added.", "Missed callback regarding revised estimate approval."],
            ["Pricing concerns"] = ["Customer questioned shop supplies fee on final invoice.", "Discrepancy between phone quote and printed estimate total."],
            ["Warranty concerns"] = ["Check engine warning returned within 14 days of sensor service.", "AC cooling dropped again two weeks after compressor seal repair."],
            ["Other"] = ["Parking slot congestion during peak morning drop-off.", "Requested digital copy of inspection checklist was not attached."]
        };
        var catResolutions = new Dictionary<string, string>
        {
            ["Service delays"] = "Advisor waived express bay fee and prioritized release.",
            ["Service quality"] = "Lead mechanic re-inspected and corrected issue under rework guarantee.",
            ["Communication"] = "Owner apologized and enforced mandatory SMS/call confirmation.",
            ["Pricing concerns"] = "Reviewed itemized estimate and applied goodwill adjustment.",
            ["Warranty concerns"] = "Honored 30-day workmanship warranty with complimentary parts recheck.",
            ["Other"] = "Logged corrective note and sent updated digital packet to customer."
        };

        var existingComplaints = await db.Complaints.OrderBy(c => c.ComplaintId).ToListAsync();
        var seenComplaintPairs = new HashSet<(int? JobId, string Type)>();
        for (int idx = 0; idx < existingComplaints.Count; idx++)
        {
            var c = existingComplaints[idx];
            if (!seenComplaintPairs.Add((c.JobOrderId, c.ComplaintType)))
            {
                db.Complaints.Remove(c);
                continue;
            }
            if (c.Description.Contains(" reported on job #", StringComparison.OrdinalIgnoreCase) && catDescriptions.TryGetValue(c.ComplaintType, out var descs))
            {
                c.Description = $"{descs[idx % descs.Length]} (Job #{c.JobOrderId})";
                c.ActionTaken = c.ResolutionStatus == "Resolved"
                    ? catResolutions.GetValueOrDefault(c.ComplaintType, "Resolved with customer.")
                    : "Assigned to service advisor for same-day follow-up.";
            }
        }
        await db.SaveChangesAsync();

        int compCount = seenComplaintPairs.Count;
        for (int i = compCount; i < 205; i++)
        {
            var j = allJobs[(i * 3) % allJobs.Count];
            string cat = complaintCats[i % complaintCats.Length];
            if (!seenComplaintPairs.Add((j.JobOrderId, cat)))
            {
                j = allJobs.FirstOrDefault(x => !seenComplaintPairs.Contains((x.JobOrderId, cat))) ?? j;
                seenComplaintPairs.Add((j.JobOrderId, cat));
            }
            bool resolved = i % 3 != 0;
            var descs = catDescriptions[cat];
            db.Complaints.Add(new Complaint
            {
                CustomerId = j.CustomerId,
                JobOrderId = j.JobOrderId,
                ComplaintType = cat,
                Description = $"{descs[i % descs.Length]} (Job #{j.JobOrderId})",
                ResolutionStatus = resolved ? "Resolved" : (i % 2 == 0 ? "Open" : "Investigating"),
                ActionTaken = resolved ? catResolutions[cat] : "Assigned to service advisor for same-day follow-up.",
                IsUrgent = !resolved && i % 6 == 0,
                IsActive = true,
                CreatedAt = j.CreatedAt.AddHours(6)
            });
        }
        await db.SaveChangesAsync();

        // 6. Top up BusinessActions to at least 50
        int actCount = await db.BusinessActions.CountAsync();
        var actionPairs = new[]
        {
            ("Declining revenue", "Create targeted promotion", "Improve revenue during low-demand periods"),
            ("Low customer retention", "Create customer follow-up", "Encourage repeat service visits"),
            ("High service demand", "Create service bundle", "Capitalize on popular services"),
            ("Low inquiry conversion", "Create inquiry follow-up", "Recover potential customers"),
            ("Recurring complaints", "Create complaint resolution action", "Reduce repeated customer concerns"),
            ("Low satisfaction", "Create customer recovery action", "Improve satisfaction and prevent customer loss")
        };
        var staffPool = new[] { "Bianca Navarro", "Carlo Evangelista", "Marco Alvarez" };
        for (int i = actCount; i < 200; i++)
        {
            var pair = actionPairs[i % actionPairs.Length];
            string st = (i % 3) switch { 0 => "Completed", 1 => "In Progress", _ => "Planned" };
            DateTime created = now.AddDays(-(i % 90) - 1);
            db.BusinessActions.Add(new BusinessAction
            {
                BranchId = 1,
                SourceFinding = pair.Item1,
                SystemAction = pair.Item2,
                TargetGroup = $"Cohort #{i + 1} ({pair.Item1})",
                Reason = $"{pair.Item3} (BI review #{i + 1}).",
                ResponsibleStaff = staffPool[i % staffPool.Length],
                Status = st,
                ActualOutcome = st == "Completed" ? "Completed with positive customer response." : "",
                CreatedBy = "Marco Alvarez",
                CreatedAtUtc = created,
                CompletedAtUtc = st == "Completed" ? created.AddDays(2) : null
            });
        }
        await db.SaveChangesAsync();

        // 7. Top up RetentionOutreaches to at least 200 & ensure 5 PromotionCampaigns
        int outreachCount = await db.RetentionOutreaches.CountAsync();
        var segments = new[] { "90-Day Return Eligible", "Due for Follow-Up", "Low CSAT Recovery", "VIP Repeat", "Unconverted Inquiry" };
        var channels = new[] { "Call", "SMS", "Email", "In-Person" };
        var outcomes = new[] { "Pending", "Booked", "Declined", "No Response" };
        for (int i = outreachCount; i < 200; i++)
        {
            var cust = customers[i % customers.Count];
            string seg = segments[i % segments.Length];
            string problem = seg switch
            {
                "90-Day Return Eligible" => "No completed service visit recorded in the last 90+ days.",
                "Due for Follow-Up" => "Scheduled preventive maintenance follow-up is now due.",
                "Low CSAT Recovery" => "Recent feedback rating was 3 stars or below; service recovery needed.",
                "VIP Repeat" => "Frequent repeat customer eligible for VIP loyalty reward.",
                _ => "Customer inquiry has not yet converted to a booked job order."
            };
            string solution = seg switch
            {
                "Low CSAT Recovery" => "Offered complimentary multi-point re-inspection and 15% recovery discount (WINBACK-15).",
                "VIP Repeat" => "Extended priority bay scheduling and loyalty perk for next PMS.",
                "Unconverted Inquiry" => "Shared revised itemized estimate and offered express booking slot.",
                _ => $"Sent {channels[i % channels.Length]} reminder with 10% PMS comeback offer (PMS-COMEBACK10)."
            };
            db.RetentionOutreaches.Add(new RetentionOutreach
            {
                CustomerId = cust.CustomerId,
                Segment = seg,
                Channel = channels[i % channels.Length],
                Problem = problem,
                OfferOrNote = solution,
                Reason = $"BI-triggered outreach #{i + 1} for {seg}",
                Solution = solution,
                Outcome = outcomes[i % outcomes.Length],
                LinkedPromotionCode = i % 2 == 0 ? "PMS-COMEBACK10" : null,
                ResponsibleStaff = "Bianca Navarro",
                CreatedBy = "Bianca Navarro",
                CreatedAtUtc = now.AddDays(-(i % 120) - 1)
            });
        }

        var extraPromos = new (string Code, string Name, string Type, decimal Val, string Scope, string Reason)[]
        {
            ("PMS-COMEBACK10", "90-Day PMS Return 10% Off", "Percent", 10m, "Mechanical", "Encourage 90-day PMS return visits"),
            ("DETAIL-SAVE300", "Detailing Refresh ₱300 Off", "FixedPeso", 300m, "Detailing", "Cross-sell detailing to mechanical customers"),
            ("WINBACK-15", "Service Recovery 15% Off", "Percent", 15m, "All", "Win back low-CSAT and dormant customers"),
            ("AC-SUMMER500", "AC Cleaning Bundle ₱500 Off", "FixedPeso", 500m, "Mechanical", "Capitalize on high AC service demand"),
            ("VIP-GOLD20", "VIP Repeat 20% Off", "Percent", 20m, "All", "Reward multi-visit loyal customers")
        };
        foreach (var p in extraPromos)
        {
            if (!await db.PromotionCampaigns.AnyAsync(x => x.Code == p.Code))
            {
                db.PromotionCampaigns.Add(new PromotionCampaign
                {
                    Code = p.Code,
                    Name = p.Name,
                    DiscountType = p.Type,
                    DiscountValue = p.Val,
                    Scope = p.Scope,
                    TargetReason = p.Reason,
                    ValidFromUtc = now.AddDays(-20),
                    ValidToUtc = now.AddDays(60),
                    MaxUses = 100,
                    TimesUsed = 0,
                    IsActive = true,
                    CreatedBy = "Marco Alvarez",
                    CreatedAtUtc = now.AddDays(-20)
                });
            }
        }
        await db.SaveChangesAsync();

        // Seed real PromotionRedemptions linked to completed JobOrders and reconcile TimesUsed
        var seededPromosB = await db.PromotionCampaigns.ToListAsync();
        var completedJobsB = await db.JobOrders.AsNoTracking()
            .Where(j => j.CustomerId.HasValue && (j.Status == "Completed" || j.Status == "Released"))
            .OrderByDescending(j => j.CreatedAt)
            .Take(25)
            .ToListAsync();
        if (completedJobsB.Count > 0 && seededPromosB.Count > 0)
        {
            var existingPairs = (await db.PromotionRedemptions.AsNoTracking()
                .Select(r => new { r.PromotionCampaignId, r.JobOrderId })
                .ToListAsync())
                .Select(x => (x.PromotionCampaignId, x.JobOrderId))
                .ToHashSet();

            int jobCursor = 0;
            foreach (var promo in seededPromosB.Where(p => p.IsActive))
            {
                int currentRedemptions = await db.PromotionRedemptions.CountAsync(r => r.PromotionCampaignId == promo.PromotionCampaignId);
                for (int k = currentRedemptions; k < 3 && jobCursor < completedJobsB.Count; k++)
                {
                    var j = completedJobsB[jobCursor++];
                    if (existingPairs.Contains((promo.PromotionCampaignId, j.JobOrderId))) continue;
                    decimal baseAmt = j.TotalEstimatedCost is > 0 ? j.TotalEstimatedCost.Value : 2500m;
                    decimal disc = promo.DiscountType == "Percent"
                        ? Math.Round(baseAmt * (promo.DiscountValue / 100m), 2)
                        : Math.Min(baseAmt, promo.DiscountValue);
                    db.PromotionRedemptions.Add(new PromotionRedemption
                    {
                        PromotionCampaignId = promo.PromotionCampaignId,
                        JobOrderId = j.JobOrderId,
                        CustomerId = j.CustomerId!.Value,
                        DiscountAmount = disc,
                        AppliedBy = k % 2 == 0 ? "Bianca Navarro" : "Marco Alvarez",
                        AppliedAtUtc = j.CreatedAt.AddHours(2)
                    });
                    existingPairs.Add((promo.PromotionCampaignId, j.JobOrderId));
                }
            }
            await db.SaveChangesAsync();

            foreach (var promo in seededPromosB)
            {
                int exactCount = await db.PromotionRedemptions.CountAsync(r => r.PromotionCampaignId == promo.PromotionCampaignId);
                if (promo.TimesUsed != exactCount) promo.TimesUsed = exactCount;
            }
            await db.SaveChangesAsync();
        }

        // 8. Top up Appointments to at least 200
        int apptCount = await db.Appointments.CountAsync();
        var apptStatuses = new[] { "Scheduled", "Confirmed", "Checked-In", "Completed", "Cancelled" };
        for (int i = apptCount; i < 200; i++)
        {
            var cust = customers[i % customers.Count];
            var veh = vehByCustomer.GetValueOrDefault(cust.CustomerId) ?? vehicles[i % vehicles.Count];
            var svc = services[i % services.Count];
            var start = now.AddDays((i % 21) - 7).Date.AddHours(8 + (i % 8));
            string st = apptStatuses[i % apptStatuses.Length];
            int? convertedJobId = (st is "Completed" or "Checked-In")
                ? allJobs.FirstOrDefault(j => j.CustomerId == cust.CustomerId && j.VehicleId == veh.VehicleId && j.Status != "Cancelled")?.JobOrderId
                : null;
            db.Appointments.Add(new Appointment
            {
                CustomerId = cust.CustomerId,
                VehicleId = veh.VehicleId,
                ConvertedJobOrderId = convertedJobId,
                CustomerNameSnapshot = cust.FullName,
                VehicleDetailsSnapshot = $"{veh.PlateNumber} - {veh.Make} {veh.Model}".Trim(' ', '-'),
                ServiceSummary = svc.Name,
                ScheduledStartUtc = start,
                ScheduledEndUtc = start.AddHours(1),
                AssignedAdvisor = "Bianca Navarro",
                Status = st,
                Notes = $"Seeded appointment #{i + 1} for {svc.Name}",
                IsActive = true,
                CreatedAtUtc = now.AddDays(-(i % 30))
            });
        }

        if (!await db.AssignmentHistory.AnyAsync())
        {
            var sampleAssignments = await db.TaskAssignments.AsNoTracking().OrderBy(t => t.JobTaskId).Take(50).ToListAsync();
            foreach (var ta in sampleAssignments)
            {
                db.AssignmentHistory.Add(new AssignmentHistory
                {
                    JobTaskId = ta.JobTaskId,
                    UserId = ta.UserId,
                    Actor = "Marco Alvarez",
                    Reason = "Initial bay technician assignment",
                    ChangedAt = now.AddDays(-7)
                });
            }
            await db.SaveChangesAsync();
        }

        // 9. Top up Insurance Claims to 50 (connected 1-to-1 to non-cancelled JobOrders)
        var existingClaimEntries = await db.AuditEntries.AsNoTracking()
            .Where(a => a.EntityType == "InsuranceClaim" && a.Action == "Created")
            .ToListAsync();
        var existingClaims = InsuranceEndpoints.ConsolidateClaims(existingClaimEntries);
        var claimedJobIds = existingClaims.Select(c => c.JobOrderId).ToHashSet();
        var claimedRefs = existingClaims.Select(c => c.ClaimReference).ToHashSet(StringComparer.OrdinalIgnoreCase);

        var eligibleInsJobs = allJobs
            .Where(j => j.Status != "Cancelled" && !claimedJobIds.Contains(j.JobOrderId))
            .ToList();
        var insurers = new[] { "Standard Insurance", "Malayan Insurance", "BPI/MS Insurance", "AXA Philippines", "Prudential Guarantee", "Stronghold Insurance" };
        int insSeq = existingClaims.Count + 1;

        var paidByJob = await db.Payments.AsNoTracking()
            .Where(p => !p.IsVoided)
            .GroupBy(p => p.JobOrderId)
            .Select(g => new { JobOrderId = g.Key, Total = g.Sum(x => x.AmountPaid) })
            .ToDictionaryAsync(x => x.JobOrderId, x => x.Total);

        foreach (var j in eligibleInsJobs)
        {
            if (existingClaims.Count >= 200) break;
            string claimRef = $"CLM-B-2026-{insSeq:D3}";
            while (claimedRefs.Contains(claimRef)) { insSeq++; claimRef = $"CLM-B-2026-{insSeq:D3}"; }
            claimedRefs.Add(claimRef);
            insSeq++;

            decimal estCost = Math.Max(3500m, j.TotalEstimatedCost ?? 5000m);
            decimal deductible = 1000m + (insSeq % 3) * 500m;
            string provider = insurers[insSeq % insurers.Length];
            DateTime filedAt = j.CreatedAt.AddHours(2);

            var createdClaim = new InsuranceClaimRecord(
                ClaimReference: claimRef,
                ProviderName: provider,
                JobOrderId: j.JobOrderId,
                CustomerId: j.CustomerId ?? 0,
                VehicleId: j.VehicleId ?? 0,
                EstimateId: j.ApprovedEstimateId,
                Status: "Pending",
                RequestedCoverage: estCost,
                ApprovedCoverage: 0m,
                CustomerResponsibility: deductible,
                InsurerResponsibility: 0m,
                ActualReceivedPayments: 0m,
                Notes: $"Collision/comprehensive claim with {provider} for Job #{j.JobOrderId}",
                ApprovalReference: null,
                ReviewedBy: null,
                ReviewedAtUtc: null,
                CreatedAtUtc: filedAt);

            db.AuditEntries.Add(new AuditEntry
            {
                OccurredAtUtc = filedAt,
                Actor = "Bianca Navarro",
                EntityType = "InsuranceClaim",
                Action = "Created",
                Changes = JsonSerializer.Serialize(createdClaim)
            });

            int mode = insSeq % 10;
            if (mode >= 3 && mode <= 8)
            {
                decimal approvedAmt = Math.Round(estCost * 0.85m, 2);
                decimal insurerShare = Math.Max(0m, approvedAmt - deductible);
                var approvedClaim = createdClaim with
                {
                    Status = "Approved",
                    ApprovedCoverage = approvedAmt,
                    InsurerResponsibility = insurerShare,
                    ApprovalReference = $"LOA-{insSeq + 5000}",
                    ReviewedBy = "Marco Alvarez",
                    ReviewedAtUtc = filedAt.AddDays(1),
                    Notes = $"{createdClaim.Notes} | Approval: LOA issued by {provider}"
                };
                db.AuditEntries.Add(new AuditEntry
                {
                    OccurredAtUtc = filedAt.AddDays(1),
                    Actor = "Marco Alvarez",
                    EntityType = "InsuranceClaim",
                    Action = "Approved",
                    Changes = JsonSerializer.Serialize(approvedClaim)
                });

                if (mode >= 5)
                {
                    decimal alreadyPaid = paidByJob.GetValueOrDefault(j.JobOrderId, 0m);
                    decimal outstanding = Math.Max(0m, (j.TotalEstimatedCost ?? 0m) - alreadyPaid);
                    decimal desiredPay = mode >= 7 ? approvedAmt : Math.Round(approvedAmt * 0.5m, 2);
                    decimal payAmt = Math.Min(desiredPay, outstanding);
                    if (payAmt >= 1m)
                    {
                        paidByJob[j.JobOrderId] = alreadyPaid + payAmt;
                        db.Payments.Add(new Payment
                        {
                            JobOrderId = j.JobOrderId,
                            BranchId = 1,
                            AmountPaid = payAmt,
                            PaymentMethod = "Bank Transfer",
                            PaymentType = payAmt >= outstanding ? "Full Payment" : "Partial Payment",
                            PaymentPurpose = "InsurancePayout",
                            PayerType = "Insurance",
                            SubmissionId = Guid.NewGuid(),
                            CreatedAt = filedAt.AddDays(2)
                        });
                    }
                }
            }
            else if (mode == 9)
            {
                var declinedClaim = createdClaim with
                {
                    Status = "Declined",
                    ReviewedBy = "Marco Alvarez",
                    ReviewedAtUtc = filedAt.AddDays(1),
                    Notes = $"{createdClaim.Notes} | Declined: Policy deductible exceeded repair estimate"
                };
                db.AuditEntries.Add(new AuditEntry
                {
                    OccurredAtUtc = filedAt.AddDays(1),
                    Actor = "Marco Alvarez",
                    EntityType = "InsuranceClaim",
                    Action = "Declined",
                    Changes = JsonSerializer.Serialize(declinedClaim)
                });
            }

            existingClaims.Add(createdClaim);
        }

        await db.SaveChangesAsync();
        await BackfillMissingBranchOriginAsync(db);
    }

    private static async Task BackfillMissingBranchOriginAsync(TenantCrmDbContext db)
    {
        if (db.IsLegacyPrototypeTenantA) return;
        const string sql = @"
            UPDATE Customers SET BranchId = 1 WHERE BranchId IS NULL;
            UPDATE Inquiries SET BranchId = 1 WHERE BranchId IS NULL;
            UPDATE Appointments SET BranchId = 1 WHERE BranchId IS NULL;
            UPDATE Estimates SET BranchId = 1 WHERE BranchId IS NULL;
            UPDATE Complaints SET BranchId = 1 WHERE BranchId IS NULL;
            UPDATE Feedbacks SET BranchId = 1 WHERE BranchId IS NULL;
            UPDATE Refunds SET BranchId = 1 WHERE BranchId IS NULL;
            UPDATE JobCancellationRequests SET BranchId = 1 WHERE BranchId IS NULL;
            UPDATE RetentionOutreaches SET BranchId = 1 WHERE BranchId IS NULL;
            UPDATE PromotionRedemptions SET BranchId = 1 WHERE BranchId IS NULL;
            UPDATE LoyaltyTransactions SET BranchId = 1 WHERE BranchId IS NULL;
            UPDATE InsuranceClaims SET BranchId = 1 WHERE BranchId IS NULL;
            UPDATE AuditEntries SET BranchId = 1 WHERE BranchId IS NULL;";
        await db.Database.ExecuteSqlRawAsync(sql);
    }
}
