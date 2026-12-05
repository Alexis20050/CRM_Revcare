#nullable enable
using System.Text.Json;
using crm.domain.entities;
using CRM.infrastructure.data;
using CRM.infrastructure.services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CRM.api;

internal static class TenantCSeeder
{
    public static async Task ProvisionTenantCAsync(IServiceProvider services, IConfiguration configuration)
    {
        using var scope = services.CreateScope();
        var master = scope.ServiceProvider.GetRequiredService<PlatformMasterDbContext>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();

        string? tenantCConn = configuration.GetConnectionString("TenantC");
        if (string.IsNullOrWhiteSpace(tenantCConn))
            throw new InvalidOperationException("ConnectionStrings:TenantC is not configured.");

        var opts = new DbContextOptionsBuilder<TenantCrmDbContext>()
            .UseSqlServer(tenantCConn, sql => sql.EnableRetryOnFailure())
            .Options;
        await using var db = new TenantCrmDbContext(opts);

        await db.Database.MigrateAsync();

        var identity = await db.DatabaseIdentity.SingleOrDefaultAsync();
        if (identity == null)
        {
            db.DatabaseIdentity.Add(new TenantDatabaseIdentity
            {
                TenantId = "tenant-c"
            });
            await db.SaveChangesAsync();
        }

        var now = DateTime.UtcNow;
        string staffPassword = configuration["Bootstrap:StaffPassword"] ?? "LocalDev!Staff2026";

        // 1. Update owner_c display name to Gabriel Castillo (consolidated enterprise owner)
        var ownerUser = await users.FindByNameAsync("owner_c");
        if (ownerUser != null)
        {
            var ownerMem = await master.Memberships.SingleOrDefaultAsync(m => m.UserId == ownerUser.Id && m.TenantId == "tenant-c");
            if (ownerMem != null && (string.IsNullOrWhiteSpace(ownerMem.DisplayName) || ownerMem.DisplayName == "owner_c"))
            {
                ownerMem.DisplayName = "Gabriel Castillo";
                ownerMem.UpdatedAtUtc = now;
            }
            var ownerProfile = await db.Staff.FindAsync(ownerUser.Id);
            if (ownerProfile != null)
            {
                ownerProfile.DisplayName = "Gabriel Castillo";
                ownerProfile.Role = "OwnerManager";
                ownerProfile.IsActive = true;
                ownerProfile.HasLoginAccount = true;
            }
        }

        // 2. Provision branch-scoped login staff across MAIN, NORTH, and SOUTH + Bay PINs
        var loginRoster = new (string Username, string DisplayName, string BaseRole, string BranchCode, string? Pin)[]
        {
            ("c_main_advisor", "Elena Soriano", "ServiceAdvisor", "MAIN", null),
            ("c_main_lead", "Victor Mendoza", "LeadMechanic", "MAIN", "1111"),
            ("c_main_mech", "Rafael Bautista", "AutomotiveMechanic", "MAIN", "2222"),
            ("c_main_detailer", "Jericho Villanueva", "DetailingTechnician", "MAIN", "3333"),

            ("c_north_advisor", "Camille Navarro", "ServiceAdvisor", "NORTH", null),
            ("c_north_mech", "Dominic Reyes", "AutomotiveMechanic", "NORTH", "4444"),
            ("c_north_detailer", "Tristan Aquino", "DetailingTechnician", "NORTH", "5555"),

            ("c_south_advisor", "Beatrice Lim", "ServiceAdvisor", "SOUTH", null),
            ("c_south_mech", "Lorenzo Ramos", "AutomotiveMechanic", "SOUTH", "6666"),
            ("c_south_detailer", "Enzo Tan", "DetailingTechnician", "SOUTH", "7777")
        };

        foreach (var (username, displayName, baseRole, branchCode, pin) in loginRoster)
        {
            string scopedRole = $"{baseRole}:{branchCode}";
            var identityUser = await users.FindByNameAsync(username);
            if (identityUser == null)
            {
                identityUser = new IdentityUser(username) { LockoutEnabled = true };
                var createRes = await users.CreateAsync(identityUser, staffPassword);
                if (!createRes.Succeeded)
                    throw new InvalidOperationException($"Failed to create '{username}': {string.Join("; ", createRes.Errors.Select(e => e.Description))}");
            }

            var existingMem = await master.Memberships.SingleOrDefaultAsync(m => m.UserId == identityUser.Id && m.TenantId == "tenant-c");
            if (existingMem == null)
            {
                master.Memberships.Add(new TenantMembership
                {
                    UserId = identityUser.Id,
                    TenantId = "tenant-c",
                    Role = scopedRole,
                    DisplayName = displayName,
                    ProfileProvisioningStatus = "Synced",
                    IsActive = true,
                    CreatedAtUtc = now,
                    UpdatedAtUtc = now
                });
            }
            else if (existingMem.Role != scopedRole)
            {
                existingMem.Role = scopedRole;
                existingMem.UpdatedAtUtc = now;
            }

            var staffProfile = await db.Staff.FindAsync(identityUser.Id);
            if (staffProfile == null)
            {
                db.Staff.Add(new TenantStaff
                {
                    UserId = identityUser.Id,
                    DisplayName = displayName,
                    Role = baseRole,
                    IsActive = true,
                    HasLoginAccount = true,
                    PinHash = !string.IsNullOrWhiteSpace(pin) ? BayPinHelper.HashPin(identityUser.Id, pin) : null
                });
            }
            else
            {
                staffProfile.Role = baseRole;
                staffProfile.IsActive = true;
                staffProfile.HasLoginAccount = true;
                if (string.IsNullOrWhiteSpace(staffProfile.PinHash) && !string.IsNullOrWhiteSpace(pin))
                    staffProfile.PinHash = BayPinHelper.HashPin(identityUser.Id, pin);
            }
        }

        // 3. Provision shared-bay directory technicians across MAIN, NORTH, and SOUTH
        var directoryRoster = new (string DisplayName, string BaseRole, string Pin)[]
        {
            ("Mateo Velasco", "AutomotiveMechanic", "8181"),
            ("Paolo Ocampo", "AutomotiveMechanic", "8282"),
            ("Miguel Salazar", "DetailingTechnician", "8383")
        };

        foreach (var (displayName, baseRole, pin) in directoryRoster)
        {
            var existingDir = await db.Staff.FirstOrDefaultAsync(s => s.DisplayName == displayName && !s.HasLoginAccount);
            if (existingDir == null)
            {
                string dirId = Guid.NewGuid().ToString();
                db.Staff.Add(new TenantStaff
                {
                    UserId = dirId,
                    DisplayName = displayName,
                    Role = baseRole,
                    IsActive = true,
                    HasLoginAccount = false,
                    PinHash = BayPinHelper.HashPin(dirId, pin)
                });
            }
            else
            {
                existingDir.Role = baseRole;
            }
        }

        await master.SaveChangesAsync();
        await db.SaveChangesAsync();

        // 4. Ensure full 20-service catalog in RevCare_TenantC
        foreach (var svc in JobServices.DetailedCatalog)
        {
            if (!await db.Services.AnyAsync(s => s.Name == svc.Name))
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

        // 5. Idempotent multi-branch operational, BI, and Action data
        bool alreadySeeded = await db.Customers.CountAsync() >= 200
            && await db.Inquiries.CountAsync() >= 200
            && await db.Estimates.CountAsync() >= 200
            && await db.JobOrders.CountAsync() >= 200
            && await db.Payments.CountAsync() >= 200
            && await db.BusinessActions.CountAsync() >= 200
            && await db.RetentionOutreaches.CountAsync() >= 200
            && await db.Appointments.CountAsync() >= 200;
        if (alreadySeeded)
            return;

        db.AuditActor = "Gabriel Castillo";
        db.StaffValidator = uid =>
        {
            var s = db.Staff.AsNoTracking().FirstOrDefault(x => x.UserId == uid);
            return s == null ? (false, false, "") : (true, s.IsActive, TenantPermissions.ExtractBaseRole(s.Role));
        };

        await SeedMultiBranchDataAsync(db, now);
    }

    private static async Task SeedMultiBranchDataAsync(TenantCrmDbContext db, DateTime now)
    {
        var branches = await db.Branches.AsNoTracking().OrderBy(b => b.BranchId).ToListAsync();
        var branchIds = branches.Select(b => b.BranchId).ToArray();
        if (branchIds.Length == 0) branchIds = [1];

        var mainLead = await db.Staff.FirstAsync(s => s.DisplayName == "Victor Mendoza");
        var branchMech = new Dictionary<int, TenantStaff>
        {
            [1] = await db.Staff.FirstAsync(s => s.DisplayName == "Rafael Bautista"),
            [2] = await db.Staff.FirstAsync(s => s.DisplayName == "Dominic Reyes"),
            [3] = await db.Staff.FirstAsync(s => s.DisplayName == "Lorenzo Ramos")
        };
        var branchDet = new Dictionary<int, TenantStaff>
        {
            [1] = await db.Staff.FirstAsync(s => s.DisplayName == "Jericho Villanueva"),
            [2] = await db.Staff.FirstAsync(s => s.DisplayName == "Tristan Aquino"),
            [3] = await db.Staff.FirstAsync(s => s.DisplayName == "Enzo Tan")
        };
        var branchAdvisorName = new Dictionary<int, string>
        {
            [1] = "Elena Soriano",
            [2] = "Camille Navarro",
            [3] = "Beatrice Lim"
        };

        // 1. Seed 210 unique Customers + Vehicles
        var firstNames = new[] { "Adrian", "Alyssa", "Andrea", "Angela", "Beatrice", "Bianca", "Brandon", "Camille", "Carlo", "Christian", "Clarissa", "Daniel", "Danielle", "Dominic", "Enzo", "Gabriel", "Hannah", "Isabella", "Jericho", "Jerome", "Julia", "Katrina", "Kevin", "Kimberly", "Lorenzo", "Lucas", "Marco", "Mateo", "Miguel", "Nicole", "Paolo", "Patricia", "Patrick", "Rafael", "Raymond", "Sofia" };
        var lastNames = new[] { "Aguilar", "Alvarez", "Aquino", "Bautista", "Bustos", "Castillo", "Chua", "Cruz", "David", "De Leon", "Dizon", "Evangelista", "Fernandez", "Flores", "Garcia", "Gomez", "Lim", "Manalo", "Mendoza", "Mercado", "Navarro", "Ocampo", "Ong", "Panganiban", "Pascual", "Ramos", "Reyes", "Salazar", "Santos", "Sarmiento", "Soriano", "Sy", "Tan", "Torres", "Velasco", "Villanueva" };
        var makes = new[] { ("Toyota", "Vios 1.3 XLE"), ("Honda", "Civic RS"), ("Mitsubishi", "Montero Sport"), ("Mazda", "CX-5 AWD"), ("Ford", "Ranger Wildtrak"), ("Hyundai", "Tucson CRDi"), ("Nissan", "Terra VL"), ("Toyota", "Fortuner LTD"), ("Suzuki", "Jimny GLX"), ("Honda", "BR-V VX"), ("Kia", "Seltos SX"), ("Toyota", "Innova Zenix") };
        var colors = new[] { "Pearl White", "Graphite Gray", "Midnight Black", "Silver Metallic", "Deep Blue" };

        var customers = await db.Customers.OrderBy(c => c.CustomerId).ToListAsync();
        var vehicles = await db.Vehicles.OrderBy(v => v.VehicleId).ToListAsync();
        var usedNames = new HashSet<string>(customers.Select(c => c.FullName), StringComparer.OrdinalIgnoreCase);

        int nameCursor = customers.Count;
        for (int i = customers.Count; i < 210; i++)
        {
            int daysAgo = 3 + ((i * 7) % 172);
            string fullName;
            int attempts = 0;
            do
            {
                int fnIdx = (nameCursor + attempts) % firstNames.Length;
                int lnIdx = ((nameCursor + attempts) * 5 + 3 + ((nameCursor + attempts) / firstNames.Length)) % lastNames.Length;
                fullName = $"{firstNames[fnIdx]} {lastNames[lnIdx]}";
                attempts++;
            }
            while (!usedNames.Add(fullName) && attempts < firstNames.Length * lastNames.Length);
            nameCursor += attempts;

            var c = new Customer
            {
                FullName = fullName,
                ContactNumber = $"0918-{(300 + (i % 650)):D3}-{(1000 + ((i * 11) % 8999)):D4}",
                Email = $"cust{i + 1}@tenantc.example.com",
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
                PlateNumber = $"NC{(char)('A' + (i % 26))}{i / 26}-{(1000 + ((i * 17) % 8999)):D4}",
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

        // 2. Seed 260 multi-branch JobOrders, JobTasks, Payments, and Refunds
        var allJobs = await db.JobOrders.OrderBy(j => j.JobOrderId).ToListAsync();
        int jobsNeeded = Math.Max(0, 260 - allJobs.Count);
        for (int idx = 0; idx < jobsNeeded; idx++)
        {
            int branchId = branchIds[idx % branchIds.Length];
            int custIdx = idx % Math.Min(customers.Count, 180);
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
            var mech = branchMech.GetValueOrDefault(branchId, branchMech[1]);
            var det = branchDet.GetValueOrDefault(branchId, branchDet[1]);
            var assigneeHeader = hasMech && hasDet && branchId == 1 ? mainLead : hasDet ? det : mech;

            var job = new JobOrder
            {
                CustomerId = cust.CustomerId,
                VehicleId = veh.VehicleId,
                BranchId = branchId,
                VehicleDetails = $"{veh.PlateNumber} - {veh.Make} {veh.Model}",
                Status = "In Queue",
                TotalEstimatedCost = estCost,
                AssignedMechanicUserId = assigneeHeader.UserId,
                AssignedMechanic = assigneeHeader.DisplayName,
                InquiryNotes = $"Tenant C Branch #{branchId} intake #{idx + 1} for {veh.Make} {veh.Model}",
                CreatedAt = created,
                StartedAt = DateTime.MinValue
            };
            db.JobOrders.Add(job);
            await db.SaveChangesAsync();
            allJobs.Add(job);

            var createdTasks = new List<(JobTask Task, TenantStaff Assignee)>();
            foreach (var svc in pickedSvcs)
            {
                bool isDet = MechanicEligibilityService.ClassifyServiceName(svc.Name) == WorkshopJobCategory.Detailing;
                var taskAssignee = isDet ? det : mech;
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

                db.TaskAssignments.Add(new TaskAssignment { JobTaskId = jt.JobTaskId, UserId = taskAssignee.UserId });
                createdTasks.Add((jt, taskAssignee));
            }
            await db.SaveChangesAsync();

            if (targetStatus is "Released" or "Completed" or "In Progress" or "Cancelled")
            {
                decimal payAmt = targetStatus == "Released" ? estCost : decimal.Round(estCost * 0.5m, 2);
                var payment = new Payment
                {
                    JobOrderId = job.JobOrderId,
                    BranchId = branchId,
                    AmountPaid = payAmt,
                    PaymentMethod = methods[idx % methods.Length],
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
                        RequestedAtUtc = created.AddHours(2),
                        RequestedBy = branchAdvisorName.GetValueOrDefault(branchId, "Elena Soriano"),
                        ReasonCategory = "Customer Request",
                        ReasonExplanation = "Customer postponed branch visit.",
                        Status = "Completed",
                        TotalPaidAtRequest = payAmt,
                        IncurredCharges = 0m,
                        ProposedRefund = payAmt,
                        ApprovedRefund = payAmt,
                        ReviewJustification = "Approved full deposit refund.",
                        ReviewedBy = "Gabriel Castillo",
                        ReviewedAtUtc = created.AddHours(3),
                        CompletedAtUtc = created.AddHours(3)
                    };
                    db.JobCancellationRequests.Add(cancelReq);
                    await db.SaveChangesAsync();

                    db.Refunds.Add(new Refund
                    {
                        CancellationRequestId = cancelReq.RequestId,
                        JobOrderId = job.JobOrderId,
                        PaymentId = payment.PaymentId,
                        Amount = payAmt,
                        RefundMethod = "GCash",
                        RefundDateUtc = created.AddHours(3),
                        RecipientName = cust.FullName,
                        Reason = "Customer cancellation approved",
                        AuthorizedBy = "Gabriel Castillo",
                        SubmissionId = Guid.NewGuid(),
                        CreatedAtUtc = created.AddHours(3)
                    });
                    job.Status = "Cancelled";
                    job.CancellationReason = "Customer postponed branch visit.";
                    job.CancelledBy = "Gabriel Castillo";
                    job.CancelledAtUtc = created.AddHours(3);
                }
                else
                {
                    DateTime started = created.AddHours(2);
                    DateTime completed = created.AddHours(5 + (idx % 5));
                    job.StartedAt = started;
                    job.Status = "In Progress";

                    foreach (var (jt, taskAssignee) in createdTasks)
                    {
                        jt.Status = "Ongoing";
                        jt.Remarks = "In bay";
                        db.TaskWork.Add(new TaskWork
                        {
                            JobTaskId = jt.JobTaskId,
                            ServiceNameAtApproval = jt.ServiceNameSnapshot ?? "",
                            ReferencePriceAtApproval = jt.AgreedPrice,
                            StartedAtUtc = started,
                            SubmittedBy = taskAssignee.DisplayName
                        });
                    }
                    await db.SaveChangesAsync();

                    if (targetStatus is "Completed" or "Released")
                    {
                        foreach (var (jt, taskAssignee) in createdTasks)
                        {
                            jt.Status = "Done";
                            jt.Remarks = $"Completed by {taskAssignee.DisplayName}";
                            var tw = await db.TaskWork.FindAsync(jt.JobTaskId);
                            if (tw != null) tw.FinishedAtUtc = completed;
                        }
                        await db.SaveChangesAsync();

                        job.CompletedAt = created.AddHours(6);
                        job.Status = "Completed";
                        await db.SaveChangesAsync();

                        if (targetStatus == "Released")
                        {
                            job.Status = "Released";
                            await db.SaveChangesAsync();
                        }
                    }
                }
                await db.SaveChangesAsync();
            }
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
                    Actor = "Gabriel Castillo",
                    Reason = "Initial branch bay technician assignment",
                    ChangedAt = now.AddDays(-7)
                });
            }
            await db.SaveChangesAsync();
        }

        // 3. Seed 210 Inquiries + 205+ Estimates & EstimateLines
        var inquiryTopics = new[]
        {
            "Requesting PMS quotation and available bay schedule",
            "Inquiry on brake pad replacement and rotor inspection",
            "Interested in AC cleaning and Freon recharge package",
            "Asking about ceramic coating and interior detailing turnaround",
            "Follow-up on wheel alignment and suspension check"
        };
        var platforms = new[] { "Walk-in", "Facebook", "Call", "Referral" };
        var linkedJobIds = await db.Inquiries.Where(i => i.ConvertedJobOrderId.HasValue).Select(i => i.ConvertedJobOrderId!.Value).ToHashSetAsync();
        var unlinkedJobs = allJobs.Where(j => !linkedJobIds.Contains(j.JobOrderId)).ToList();
        int existingInqCount = await db.Inquiries.CountAsync();
        int existingEstCount = await db.Estimates.CountAsync();

        for (int i = existingInqCount; i < 210; i++)
        {
            var cust = customers[i % customers.Count];
            var veh = vehByCustomer[cust.CustomerId];
            JobOrder? linkedJob = (i % 5 != 4) && unlinkedJobs.Count > 0 ? unlinkedJobs[0] : null;
            if (linkedJob != null) unlinkedJobs.RemoveAt(0);

            bool hasEstimate = linkedJob != null || (i % 4 != 3);
            bool approved = linkedJob != null || (i % 3 == 0);
            DateTime inqDate = linkedJob != null ? linkedJob.CreatedAt.AddDays(-1) : now.AddDays(-((i * 3) % 160) - 1);

            var inq = new Inquiry
            {
                CustomerId = cust.CustomerId,
                VehicleId = veh.VehicleId,
                CustomerName = cust.FullName,
                ContactNumber = cust.ContactNumber,
                InquiryPlatform = platforms[i % platforms.Length],
                VehicleDetails = $"{veh.PlateNumber} - {veh.Make} {veh.Model}",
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
                    EstimateNumber = $"EST-C-{existingEstCount + 100:D5}",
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

        // 4. Seed 205+ Feedbacks & Complaints
        var doneJobs = allJobs.Where(j => j.Status is "Completed" or "Released").ToList();
        var existingFbJobs = await db.Feedbacks.Select(f => f.JobOrderId).ToHashSetAsync();
        int fbCount = existingFbJobs.Count;
        foreach (var j in doneJobs)
        {
            if (fbCount >= 205) break;
            if (!existingFbJobs.Add(j.JobOrderId)) continue;
            int rating = (fbCount % 10) switch { 0 => 2, 1 => 3, 2 or 3 or 4 => 4, _ => 5 };
            db.Feedbacks.Add(new Feedback
            {
                JobOrderId = j.JobOrderId,
                RatingScore = rating,
                PositiveRemarks = rating >= 4 ? "Fast multi-branch service and transparent updates." : "Courteous branch reception team.",
                AreasForImprovement = rating <= 3 ? "Provide earlier ETA updates during peak hours." : "",
                IsActive = true,
                CreatedAt = (j.CompletedAt ?? j.CreatedAt).AddHours(12)
            });
            fbCount++;
        }

        var compCats = new[] { "Service Delay", "Billing Inquiry", "Repair Quality", "Parts Availability" };
        int compCount = await db.Complaints.CountAsync();
        for (int i = compCount; i < 205 && allJobs.Count > 0; i++)
        {
            var j = allJobs[i % allJobs.Count];
            bool resolved = i % 3 != 0;
            string cat = compCats[i % compCats.Length];
            db.Complaints.Add(new Complaint
            {
                CustomerId = j.CustomerId,
                JobOrderId = j.JobOrderId,
                ComplaintType = cat,
                Description = $"Branch #{j.BranchId ?? 1} {cat} concern logged for Job #{j.JobOrderId}.",
                ResolutionStatus = resolved ? "Resolved" : (i % 2 == 0 ? "Open" : "Investigating"),
                ActionTaken = resolved ? "Resolved with branch supervisor verification." : "Assigned to branch advisor for follow-up.",
                IsUrgent = !resolved && i % 6 == 0,
                IsActive = true,
                CreatedAt = j.CreatedAt.AddHours(6)
            });
        }
        await db.SaveChangesAsync();

        // 5. Seed 200 multi-branch BusinessActions (Actions pillar)
        int actCount = await db.BusinessActions.CountAsync();
        var actionPairs = new[]
        {
            ("Declining revenue", "Create targeted promotion", "Boost branch utilization during mid-week"),
            ("Low customer retention", "Create customer follow-up", "Re-engage 90-day dormant customers"),
            ("High service demand", "Create service bundle", "Optimize multi-branch bay throughput"),
            ("Low inquiry conversion", "Create inquiry follow-up", "Convert pending branch quotations"),
            ("Recurring complaints", "Create complaint resolution action", "Standardize QA across branches")
        };
        for (int i = actCount; i < 200; i++)
        {
            int branchId = branchIds[i % branchIds.Length];
            var pair = actionPairs[i % actionPairs.Length];
            string st = (i % 3) switch { 0 => "Completed", 1 => "In Progress", _ => "Planned" };
            DateTime created = now.AddDays(-(i % 90) - 1);
            db.BusinessActions.Add(new BusinessAction
            {
                BranchId = branchId,
                SourceFinding = pair.Item1,
                SystemAction = pair.Item2,
                TargetGroup = $"Branch #{branchId} Cohort #{i + 1}",
                Reason = $"{pair.Item3} (Branch #{branchId} BI review).",
                ResponsibleStaff = branchAdvisorName.GetValueOrDefault(branchId, "Gabriel Castillo"),
                Status = st,
                ActualOutcome = st == "Completed" ? "Completed with measurable branch lift." : "",
                CreatedBy = "Gabriel Castillo",
                CreatedAtUtc = created,
                CompletedAtUtc = st == "Completed" ? created.AddDays(2) : null
            });
        }

        // 6. Seed 5 PromotionCampaigns & 200 RetentionOutreaches
        var promos = new (string Code, string Name, string Type, decimal Val, string Scope, string Reason)[]
        {
            ("PMS-COMEBACK10", "90-Day PMS Return 10% Off", "Percent", 10m, "Mechanical", "Encourage 90-day PMS return visits"),
            ("DETAIL-SAVE300", "Detailing Refresh ₱300 Off", "FixedPeso", 300m, "Detailing", "Cross-sell detailing across branches"),
            ("WINBACK-15", "Service Recovery 15% Off", "Percent", 15m, "All", "Win back low-CSAT customers"),
            ("AC-SUMMER500", "AC Cleaning Bundle ₱500 Off", "FixedPeso", 500m, "Mechanical", "High AC service demand across branches"),
            ("VIP-GOLD20", "VIP Repeat 20% Off", "Percent", 20m, "All", "Reward multi-visit loyal customers")
        };
        foreach (var p in promos)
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
                    MaxUses = 250,
                    IsActive = true,
                    CreatedBy = "Gabriel Castillo",
                    CreatedAtUtc = now.AddDays(-20)
                });
            }
        }

        var segments = new[] { "90-Day Return Eligible", "Due for Follow-Up", "Low CSAT Recovery", "VIP Repeat", "Unconverted Inquiry" };
        var channels = new[] { "Call", "SMS", "Email", "In-Person" };
        var outcomes = new[] { "Pending", "Booked", "Declined", "No Response" };
        int outreachCount = await db.RetentionOutreaches.CountAsync();
        for (int i = outreachCount; i < 200; i++)
        {
            var cust = customers[i % customers.Count];
            int branchId = branchIds[i % branchIds.Length];
            string seg = segments[i % segments.Length];
            db.RetentionOutreaches.Add(new RetentionOutreach
            {
                CustomerId = cust.CustomerId,
                Segment = seg,
                Channel = channels[i % channels.Length],
                Problem = $"Follow-up triggered for {seg}.",
                OfferOrNote = "Offered branch priority slot and loyalty discount.",
                Reason = $"Multi-branch retention outreach #{i + 1}",
                Solution = "Offered branch priority slot and loyalty discount (PMS-COMEBACK10).",
                Outcome = outcomes[i % outcomes.Length],
                LinkedPromotionCode = i % 2 == 0 ? "PMS-COMEBACK10" : null,
                ResponsibleStaff = branchAdvisorName.GetValueOrDefault(branchId, "Elena Soriano"),
                CreatedBy = branchAdvisorName.GetValueOrDefault(branchId, "Elena Soriano"),
                CreatedAtUtc = now.AddDays(-(i % 120) - 1)
            });
        }

        // 7. Seed 200 multi-branch Appointments (linked to JobOrders when Completed/Checked-In)
        int apptCount = await db.Appointments.CountAsync();
        var apptStatuses = new[] { "Scheduled", "Confirmed", "Checked-In", "Completed", "Cancelled" };
        for (int i = apptCount; i < 200; i++)
        {
            int branchId = branchIds[i % branchIds.Length];
            var cust = customers[i % customers.Count];
            var veh = vehByCustomer[cust.CustomerId];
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
                AssignedAdvisor = branchAdvisorName.GetValueOrDefault(branchId, "Elena Soriano"),
                Status = st,
                Notes = $"Branch #{branchId} appointment #{i + 1} for {svc.Name}",
                IsActive = true,
                CreatedAtUtc = now.AddDays(-(i % 30))
            });
        }

        // 8. Seed 50 Insurance Claims
        var existingClaimEntries = await db.AuditEntries.AsNoTracking()
            .Where(a => a.EntityType == "InsuranceClaim" && a.Action == "Created")
            .ToListAsync();
        var existingClaims = InsuranceEndpoints.ConsolidateClaims(existingClaimEntries);
        var claimedJobIds = existingClaims.Select(c => c.JobOrderId).ToHashSet();
        var insurers = new[] { "Standard Insurance", "Malayan Insurance", "BPI/MS Insurance", "AXA Philippines", "Prudential Guarantee" };
        int insSeq = existingClaims.Count + 1;

        foreach (var j in allJobs.Where(x => x.Status != "Cancelled" && !claimedJobIds.Contains(x.JobOrderId)))
        {
            if (existingClaims.Count >= 50) break;
            string claimRef = $"CLM-C-2026-{insSeq:D3}";
            insSeq++;
            decimal estCost = Math.Max(3500m, j.TotalEstimatedCost ?? 5000m);
            var createdClaim = new InsuranceClaimRecord(
                ClaimReference: claimRef,
                ProviderName: insurers[insSeq % insurers.Length],
                JobOrderId: j.JobOrderId,
                CustomerId: j.CustomerId ?? 0,
                VehicleId: j.VehicleId ?? 0,
                EstimateId: j.ApprovedEstimateId,
                Status: insSeq % 3 == 0 ? "Pending" : "Approved",
                RequestedCoverage: estCost,
                ApprovedCoverage: insSeq % 3 == 0 ? 0m : Math.Round(estCost * 0.85m, 2),
                CustomerResponsibility: 1000m,
                InsurerResponsibility: insSeq % 3 == 0 ? 0m : Math.Max(0m, Math.Round(estCost * 0.85m, 2) - 1000m),
                ActualReceivedPayments: 0m,
                Notes: $"Branch #{j.BranchId ?? 1} insurance claim for Job #{j.JobOrderId}",
                ApprovalReference: insSeq % 3 == 0 ? null : $"LOA-C-{insSeq + 5000}",
                ReviewedBy: insSeq % 3 == 0 ? null : "Gabriel Castillo",
                ReviewedAtUtc: insSeq % 3 == 0 ? null : j.CreatedAt.AddDays(1),
                CreatedAtUtc: j.CreatedAt.AddHours(2));

            db.AuditEntries.Add(new AuditEntry
            {
                OccurredAtUtc = j.CreatedAt.AddHours(2),
                Actor = branchAdvisorName.GetValueOrDefault(j.BranchId ?? 1, "Elena Soriano"),
                EntityType = "InsuranceClaim",
                Action = "Created",
                Changes = JsonSerializer.Serialize(createdClaim)
            });
            existingClaims.Add(createdClaim);
        }

        await db.SaveChangesAsync();
    }
}
