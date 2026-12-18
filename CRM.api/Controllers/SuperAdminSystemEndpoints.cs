using System.Security.Claims;
using System.Text.Json;
using crm.domain.entities;
using CRM.infrastructure.data;
using CRM.infrastructure.services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace CRM.api;

public static class MasterAdminEndpoints
{
    public static void MapMasterAdminEndpoints(this WebApplication app)
    {
        var master = app.MapGroup("/master").RequireAuthorization("MasterAdmin");

        // 1. List tenants
        master.MapGet("/tenants", async (PlatformMasterDbContext db) =>
        {
            var tenants = await db.Tenants.AsNoTracking()
                .OrderBy(t => t.TenantId)
                .Select(t => new
                {
                    t.TenantId,
                    t.DisplayName,
                    t.CompanyCode,
                    t.ConnectionKey,
                    t.ServerName,
                    t.DatabaseName,
                    t.CurrentPlanId,
                    t.Status,
                    t.IsActive,
                    t.CreatedAtUtc,
                    t.UpdatedAtUtc
                })
                .ToListAsync();
            return Results.Ok(tenants);
        });

        // 2. Register new tenant
        master.MapPost("/tenants", async (RegisterTenantRequest request, PlatformMasterDbContext db, ClaimsPrincipal actor) =>
        {
            if (string.IsNullOrWhiteSpace(request.TenantId) || request.TenantId.Length > 50)
                return Results.BadRequest(new { error = "TenantId is required (up to 50 characters, URL-safe)." });
            if (string.IsNullOrWhiteSpace(request.DisplayName) || request.DisplayName.Length > 200)
                return Results.BadRequest(new { error = "DisplayName is required (up to 200 characters)." });
            if (string.IsNullOrWhiteSpace(request.ConnectionKey) || request.ConnectionKey.Length > 100)
                return Results.BadRequest(new { error = "ConnectionKey is required (up to 100 characters)." });

            string tenantId = request.TenantId.Trim().ToLowerInvariant();
            if (await db.Tenants.AnyAsync(t => t.TenantId == tenantId))
                return Results.Conflict(new { error = $"Tenant '{tenantId}' already exists." });
            if (await db.Tenants.AnyAsync(t => t.ConnectionKey == request.ConnectionKey.Trim()))
                return Results.Conflict(new { error = $"ConnectionKey '{request.ConnectionKey}' is already registered to another tenant." });

            var now = DateTime.UtcNow;
            var tenant = new TenantRegistration
            {
                TenantId = tenantId,
                DisplayName = request.DisplayName.Trim(),
                ConnectionKey = request.ConnectionKey.Trim(),
                Status = "Provisioning", // Default provisioning status
                IsActive = true,
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            };

            db.Tenants.Add(tenant);
            await db.SaveChangesAsync();

            return Results.Created($"/master/tenants/{tenant.TenantId}", tenant);
        });

        master.MapGet("/tenants/next-defaults", async (PlatformMasterDbContext db) =>
        {
            var existingIds = (await db.Tenants.AsNoTracking().Select(t => t.TenantId).ToListAsync())
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            var existingKeys = (await db.Tenants.AsNoTracking().Select(t => t.ConnectionKey).ToListAsync())
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            string letter = "d";
            for (char ch = 'd'; ch <= 'z'; ch++)
            {
                if (!existingIds.Contains($"tenant-{ch}") && !existingKeys.Contains($"Tenant{char.ToUpperInvariant(ch)}"))
                {
                    letter = ch.ToString();
                    break;
                }
            }
            string upper = letter.ToUpperInvariant();
            if (existingIds.Contains($"tenant-{letter}"))
            {
                int n = existingIds.Count + 1;
                while (existingIds.Contains($"tenant-{n}")) n++;
                letter = n.ToString();
                upper = n.ToString();
            }

            return Results.Ok(new
            {
                tenantId = $"tenant-{letter}",
                companyCode = $"REVC-{upper}",
                connectionKey = $"Tenant{upper}",
                databaseName = $"RevCare_Tenant{upper}"
            });
        });

        master.MapPost("/tenants/onboard", async (
            OnboardTenantRequest request,
            PlatformMasterDbContext db,
            UserManager<IdentityUser> users,
            IConfiguration config,
            ClaimsPrincipal actor) =>
        {
            string displayName = (request.DisplayName ?? "").Trim();
            string ownerFirst = (request.OwnerFirstName ?? "").Trim();
            string ownerLast = (request.OwnerLastName ?? "").Trim();
            string ownerUser = (request.OwnerUsername ?? "").Trim();
            string ownerPass = request.OwnerPassword ?? "";
            string planId = string.IsNullOrWhiteSpace(request.PlanId) ? "PlanA" : request.PlanId.Trim();
            string billingCycle = string.Equals(request.BillingCycle, "Annual", StringComparison.OrdinalIgnoreCase) ? "Annual" : "Monthly";

            if (string.IsNullOrWhiteSpace(displayName) || displayName.Length > 200)
                return Results.BadRequest(new { error = "Business Display Name is required (up to 200 characters)." });
            if (string.IsNullOrWhiteSpace(ownerFirst) || string.IsNullOrWhiteSpace(ownerLast))
                return Results.BadRequest(new { error = "Owner First Name and Last Name are required." });
            if (string.IsNullOrWhiteSpace(ownerUser))
                return Results.BadRequest(new { error = "Owner Username is required." });
            if (ownerPass.Length < 12)
                return Results.BadRequest(new { error = "Initial Owner Password must be at least 12 characters." });

            var plan = await db.SubscriptionPlans.AsNoTracking().SingleOrDefaultAsync(p => p.PlanId == planId && p.IsActive);
            if (plan == null)
                return Results.BadRequest(new { error = $"Active subscription plan '{planId}' not found." });

            // Compute sequential defaults if omitted
            var existingIds = (await db.Tenants.AsNoTracking().Select(t => t.TenantId).ToListAsync())
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            var existingKeys = (await db.Tenants.AsNoTracking().Select(t => t.ConnectionKey).ToListAsync())
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            string defaultLetter = "d";
            for (char ch = 'd'; ch <= 'z'; ch++)
            {
                if (!existingIds.Contains($"tenant-{ch}") && !existingKeys.Contains($"Tenant{char.ToUpperInvariant(ch)}"))
                {
                    defaultLetter = ch.ToString();
                    break;
                }
            }
            string upper = defaultLetter.ToUpperInvariant();
            string tenantId = string.IsNullOrWhiteSpace(request.TenantId)
                ? $"tenant-{defaultLetter}"
                : request.TenantId.Trim().ToLowerInvariant();
            string connKey = string.IsNullOrWhiteSpace(request.ConnectionKey)
                ? $"Tenant{upper}"
                : request.ConnectionKey.Trim();
            string companyCode = string.IsNullOrWhiteSpace(request.CompanyCode)
                ? $"REVC-{upper}"
                : request.CompanyCode.Trim().ToUpperInvariant();
            string dbName = string.IsNullOrWhiteSpace(request.DatabaseName)
                ? $"RevCare_{connKey}"
                : request.DatabaseName.Trim();

            if (tenantId.Length > 50 || tenantId.Any(c => !(char.IsLetterOrDigit(c) || c == '-' || c == '_')))
                return Results.BadRequest(new { error = "Tenant ID must be URL-safe (letters, numbers, '-' or '_', max 50 chars)." });
            if (existingIds.Contains(tenantId))
                return Results.Conflict(new { error = $"Tenant '{tenantId}' already exists." });
            if (existingKeys.Contains(connKey))
                return Results.Conflict(new { error = $"ConnectionKey '{connKey}' is already registered." });

            // Validate or create IdentityUser first so password rules fail before creating tenant rows
            var existingIdentityUser = await users.FindByNameAsync(ownerUser);
            IdentityUser ownerIdentity;
            if (existingIdentityUser != null)
            {
                ownerIdentity = existingIdentityUser;
            }
            else
            {
                ownerIdentity = new IdentityUser(ownerUser) { LockoutEnabled = true };
                var createRes = await users.CreateAsync(ownerIdentity, ownerPass);
                if (!createRes.Succeeded)
                    return Results.BadRequest(new { error = string.Join("; ", createRes.Errors.Select(e => e.Description)) });
            }

            var masterConnStr = config.GetConnectionString("PlatformMaster") ?? "";
            string serverName = @"(localdb)\MSSQLLocalDB";
            try
            {
                if (!string.IsNullOrWhiteSpace(masterConnStr))
                    serverName = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(masterConnStr).DataSource;
            }
            catch { }

            var now = DateTime.UtcNow;
            string actorName = actor.FindFirstValue(ClaimTypes.Name) ?? actor.FindFirstValue(ClaimTypes.NameIdentifier) ?? "SuperAdmin";

            var tenant = new TenantRegistration
            {
                TenantId = tenantId,
                DisplayName = displayName,
                CompanyCode = companyCode,
                ConnectionKey = connKey,
                ServerName = serverName,
                DatabaseName = dbName,
                CurrentPlanId = plan.PlanId,
                Status = "Provisioning",
                IsActive = true,
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            };
            db.Tenants.Add(tenant);

            decimal rate = billingCycle == "Annual" ? plan.AnnualPrice : plan.MonthlyPrice;
            db.Subscriptions.Add(new TenantSubscription
            {
                TenantId = tenantId,
                PlanId = plan.PlanId,
                BillingCycle = billingCycle,
                PriceAmount = rate,
                Status = "Active",
                StartDateUtc = now,
                EndDateUtc = billingCycle == "Annual" ? now.AddYears(1) : now.AddMonths(1),
                UpdatedBy = actorName,
                UpdatedAtUtc = now
            });

            if (request.RecordInitialPayment && rate > 0m)
            {
                db.SubscriptionPayments.Add(new SubscriptionPayment
                {
                    TenantId = tenantId,
                    PlanId = plan.PlanId,
                    BillingCycle = billingCycle,
                    AmountPaid = rate,
                    PaymentMethod = "Bank Transfer",
                    ReferenceNo = $"SUB-{companyCode}-{now:yyyyMM}",
                    Notes = $"Initial {billingCycle} {plan.PlanId} onboarding payment",
                    RecordedBy = actorName,
                    PaidAtUtc = now
                });
            }

            db.SubscriptionAudits.Add(new SubscriptionAuditEntry
            {
                TenantId = tenantId,
                PlanId = plan.PlanId,
                Actor = actorName,
                Action = "TenantOnboarded",
                Reason = $"Onboarded '{displayName}' on {plan.PlanId} ({billingCycle}) with initial owner '{ownerUser}'.",
                OccurredAtUtc = now
            });

            // Provision Plan Module Entitlements
            var planMods = plan.IncludedModules
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            var catalogMods = await db.Modules.AsNoTracking().Where(m => m.IsImplemented).ToListAsync();
            foreach (var mod in catalogMods)
            {
                bool enabled = planMods.Contains(mod.ModuleId);
                db.ModuleEntitlements.Add(new TenantModuleEntitlement
                {
                    TenantId = tenantId,
                    ModuleId = mod.ModuleId,
                    IsEnabled = enabled,
                    Reason = enabled ? $"Entitled per {plan.PlanId}" : $"Not included in {plan.PlanId}",
                    UpdatedBy = actorName,
                    UpdatedAtUtc = now
                });
            }

            var membership = new TenantMembership
            {
                TenantId = tenantId,
                UserId = ownerIdentity.Id,
                Role = "OwnerManager",
                FirstName = ownerFirst,
                LastName = ownerLast,
                ProfileProvisioningStatus = "Pending",
                IsActive = true,
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            };
            db.Memberships.Add(membership);
            await db.SaveChangesAsync();

            string dbStatusNote = "Provisioning (Database creation skipped)";
            if (request.AutoProvisionDatabase)
            {
                string? tenantConnStr = TenantDatabaseResolver.ResolveConnectionString(config, connKey, serverName, dbName);
                if (!string.IsNullOrWhiteSpace(tenantConnStr))
                {
                    try
                    {
                        await using var tdb = new TenantCrmDbContext(
                            new DbContextOptionsBuilder<TenantCrmDbContext>()
                                .UseSqlServer(tenantConnStr, sql => sql.EnableRetryOnFailure(2))
                                .Options);
                        await tdb.Database.MigrateAsync();

                        if (!await tdb.DatabaseIdentity.AnyAsync(x => x.Id == 1))
                            tdb.DatabaseIdentity.Add(new TenantDatabaseIdentity { Id = 1, TenantId = tenantId });
                        else
                        {
                            var idRow = await tdb.DatabaseIdentity.FirstAsync(x => x.Id == 1);
                            idRow.TenantId = tenantId;
                        }

                        if (!await tdb.Branches.AnyAsync())
                        {
                            tdb.Branches.Add(new TenantBranch
                            {
                                BranchCode = "MAIN",
                                BranchName = $"{displayName} - Main Branch",
                                IsActive = true,
                                CreatedAtUtc = now
                            });
                        }

                        if (!await tdb.Services.AnyAsync())
                        {
                            foreach (var svc in JobServices.DetailedCatalog)
                            {
                                tdb.Services.Add(new ServiceOffering
                                {
                                    Name = svc.Name,
                                    Price = svc.Price,
                                    Category = svc.Category,
                                    StandardHours = svc.StandardHours,
                                    IsActive = true
                                });
                            }
                        }

                        if (!await tdb.TermsPolicies.AnyAsync())
                        {
                            var policy = new TermsPolicy
                            {
                                Version = "v1.0",
                                Title = $"{displayName} Standard Workshop Terms & Conditions",
                                IsActive = true,
                                PublishedBy = actorName,
                                PublishedAtUtc = now
                            };
                            policy.Clauses.Add(new TermsClause { SortOrder = 1, ClauseText = $"Service Authorization: The customer authorizes {displayName} to inspect, test, and perform the agreed repair and maintenance services on the specified vehicle." });
                            policy.Clauses.Add(new TermsClause { SortOrder = 2, ClauseText = "50% Deposit Requirement: A mandatory 50% deposit of total estimated cost is required before mechanical work commences." });
                            policy.Clauses.Add(new TermsClause { SortOrder = 3, ClauseText = "Additional Work & Discovered Defects: Any additional defect discovered during disassembly requires explicit customer approval prior to execution." });
                            policy.Clauses.Add(new TermsClause { SortOrder = 4, ClauseText = "Vehicle Storage & Release: Full settlement of outstanding balances is required prior to vehicle release." });
                            policy.Clauses.Add(new TermsClause { SortOrder = 5, ClauseText = "Limitation of Liability: Workshop is not liable for loss or damage to personal items left in the vehicle." });
                            tdb.TermsPolicies.Add(policy);
                        }

                        if (!await tdb.Staff.AnyAsync(s => s.UserId == ownerIdentity.Id))
                        {
                            tdb.Staff.Add(new TenantStaff
                            {
                                UserId = ownerIdentity.Id,
                                FirstName = ownerFirst,
                                LastName = ownerLast,
                                Role = "OwnerManager",
                                IsActive = true,
                                HasLoginAccount = true
                            });
                        }

                        await tdb.SaveChangesAsync();

                        tenant.Status = "Ready";
                        tenant.UpdatedAtUtc = DateTime.UtcNow;
                        membership.ProfileProvisioningStatus = "Synced";
                        membership.ProvisioningFailureReason = null;
                        membership.UpdatedAtUtc = DateTime.UtcNow;
                        await db.SaveChangesAsync();
                        dbStatusNote = $"Ready ({dbName} migrated & seeded)";
                    }
                    catch (Exception ex)
                    {
                        membership.ProfileProvisioningStatus = "Pending";
                        membership.ProvisioningFailureReason = "Auto-provisioning failed: " + ex.Message;
                        await db.SaveChangesAsync();
                        dbStatusNote = "Provisioning (DB setup failed: " + ex.Message + ")";
                    }
                }
            }

            return Results.Created($"/master/tenants/{tenant.TenantId}", new
            {
                tenant.TenantId,
                tenant.DisplayName,
                tenant.CompanyCode,
                tenant.ConnectionKey,
                tenant.DatabaseName,
                tenant.CurrentPlanId,
                tenant.Status,
                OwnerUsername = ownerIdentity.UserName,
                OwnerDisplayName = membership.DisplayName,
                membership.ProfileProvisioningStatus,
                ProvisioningSummary = dbStatusNote
            });
        });

        // 3. Update tenant status / activation
        master.MapPut("/tenants/{tenantId}/status", async (string tenantId, UpdateTenantStatusRequest request,
            PlatformMasterDbContext db, ClaimsPrincipal actor) =>
        {
            var tenant = await db.Tenants.SingleOrDefaultAsync(t => t.TenantId == tenantId);
            if (tenant == null) return Results.NotFound();

            var allowedStatuses = new[] { "Ready", "Provisioning", "Suspended" };
            if (!string.IsNullOrWhiteSpace(request.Status) && !allowedStatuses.Contains(request.Status, StringComparer.OrdinalIgnoreCase))
                return Results.BadRequest(new { error = "Status must be 'Ready', 'Provisioning', or 'Suspended'." });

            if (!string.IsNullOrWhiteSpace(request.Status))
                tenant.Status = request.Status;

            if (request.IsActive.HasValue)
                tenant.IsActive = request.IsActive.Value;

            tenant.UpdatedAtUtc = DateTime.UtcNow;
            await db.SaveChangesAsync();

            return Results.Ok(tenant);
        });

        // 4. Tenant configuration health check (never exposing passwords)
        master.MapGet("/tenants/{tenantId}/health", async (string tenantId, PlatformMasterDbContext db,
            IConfiguration config) =>
        {
            var tenant = await db.Tenants.AsNoTracking().SingleOrDefaultAsync(t => t.TenantId == tenantId);
            if (tenant == null) return Results.NotFound();

            string connectionKey = tenant.ConnectionKey;
            bool allowDynamic = !string.Equals(tenant.Status, "Provisioning", StringComparison.OrdinalIgnoreCase);
            string? connStr = allowDynamic
                ? TenantDatabaseResolver.ResolveConnectionString(config, connectionKey, tenant.ServerName, tenant.DatabaseName)
                : config.GetConnectionString(connectionKey);
            bool isConfigured = !string.IsNullOrWhiteSpace(connStr);
            bool isReachable = false;
            bool identityMatches = false;
            string failureReason = "";

            if (isConfigured)
            {
                try
                {
                    await using var tenantDb = new TenantCrmDbContext(new DbContextOptionsBuilder<TenantCrmDbContext>()
                        .UseSqlServer(connStr, sql => sql.EnableRetryOnFailure(1)).Options);

                    if (await tenantDb.Database.CanConnectAsync())
                    {
                        isReachable = true;
                        var identity = await tenantDb.DatabaseIdentity.AsNoTracking().FirstOrDefaultAsync();
                        if (identity != null && identity.TenantId == tenantId)
                            identityMatches = true;
                        else
                            failureReason = "Database identity marker does not match tenant ID.";
                    }
                    else
                    {
                        failureReason = "Database host is unreachable or database does not exist.";
                    }
                }
                catch (Exception ex)
                {
                    failureReason = ex.Message;
                }
            }
            else
            {
                failureReason = $"Connection string key '{connectionKey}' is not configured.";
            }

            return Results.Ok(new
            {
                tenant.TenantId,
                tenant.DisplayName,
                tenant.Status,
                tenant.IsActive,
                ConnectionKey = tenant.ConnectionKey,
                IsConfigured = isConfigured,
                IsReachable = isReachable,
                IdentityMatches = identityMatches,
                Diagnostics = failureReason
            });
        });

        // 5. Provision or invite initial tenant owner
        master.MapPost("/tenants/{tenantId}/owner", async (string tenantId, ProvisionOwnerRequest request,
            PlatformMasterDbContext db, UserManager<IdentityUser> users, IConfiguration config, ClaimsPrincipal actor) =>
        {
            var tenant = await db.Tenants.SingleOrDefaultAsync(t => t.TenantId == tenantId);
            if (tenant == null) return Results.NotFound();

            if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrEmpty(request.Password))
                return Results.BadRequest(new { error = "Username and password are required." });

            var existingUser = await users.FindByNameAsync(request.Username.Trim());
            IdentityUser user;
            if (existingUser != null)
            {
                user = existingUser;
            }
            else
            {
                user = new IdentityUser(request.Username.Trim()) { LockoutEnabled = true };
                var createResult = await users.CreateAsync(user, request.Password);
                if (!createResult.Succeeded)
                    return Results.BadRequest(new { error = string.Join("; ", createResult.Errors.Select(e => e.Description)) });
            }

            var (ownerFn, ownerLn) = ResolveOwnerNames(request.FirstName, request.LastName, request.DisplayName, request.Username);
            var membership = await db.Memberships.SingleOrDefaultAsync(m => m.TenantId == tenantId && m.UserId == user.Id);
            if (membership == null)
            {
                membership = new TenantMembership
                {
                    TenantId = tenantId,
                    UserId = user.Id,
                    Role = "OwnerManager",
                    FirstName = ownerFn,
                    LastName = ownerLn,
                    ProfileProvisioningStatus = "Pending",
                    IsActive = true,
                    CreatedAtUtc = DateTime.UtcNow,
                    UpdatedAtUtc = DateTime.UtcNow
                };
                db.Memberships.Add(membership);
            }
            else
            {
                membership.Role = "OwnerManager";
                membership.IsActive = true;
                membership.FirstName = ownerFn;
                membership.LastName = ownerLn;
            }

            // Attempt to write profile into tenant database if configured and reachable
            bool allowDynamicOwner = !string.Equals(tenant.Status, "Provisioning", StringComparison.OrdinalIgnoreCase);
            string? connStr = allowDynamicOwner
                ? TenantDatabaseResolver.ResolveConnectionString(config, tenant.ConnectionKey, tenant.ServerName, tenant.DatabaseName)
                : config.GetConnectionString(tenant.ConnectionKey);
            if (!string.IsNullOrWhiteSpace(connStr))
            {
                try
                {
                    await using var tenantDb = new TenantCrmDbContext(new DbContextOptionsBuilder<TenantCrmDbContext>()
                        .UseSqlServer(connStr, sql => sql.EnableRetryOnFailure(1)).Options);
                    if (await tenantDb.Database.CanConnectAsync())
                    {
                        var staff = await tenantDb.Staff.FindAsync(user.Id);
                        if (staff == null)
                            tenantDb.Staff.Add(new TenantStaff { UserId = user.Id, FirstName = membership.FirstName, LastName = membership.LastName, Role = "OwnerManager", IsActive = true, HasLoginAccount = true });
                        else
                        {
                            staff.FirstName = membership.FirstName;
                            staff.LastName = membership.LastName;
                        }

                        await tenantDb.SaveChangesAsync();
                        membership.ProfileProvisioningStatus = "Synced";
                        membership.ProvisioningFailureReason = null;
                    }
                }
                catch (Exception ex)
                {
                    membership.ProfileProvisioningStatus = "Pending";
                    membership.ProvisioningFailureReason = "Tenant database write failed: " + ex.Message;
                }
            }
            else
            {
                membership.ProfileProvisioningStatus = "Pending";
                membership.ProvisioningFailureReason = "Tenant database connection is not configured.";
            }

            await db.SaveChangesAsync();

            return Results.Ok(new
            {
                user.Id,
                user.UserName,
                tenantId,
                Role = "OwnerManager",
                DisplayName = membership.DisplayName,
                ProfileProvisioningStatus = membership.ProfileProvisioningStatus,
                membership.ProvisioningFailureReason
            });
        });

        // 6. View module catalog
        master.MapGet("/modules", async (PlatformMasterDbContext db) =>
        {
            var modules = await db.Modules.AsNoTracking().ToListAsync();
            return Results.Ok(modules);
        });

        // 7. View tenant's effective module access
        master.MapGet("/tenants/{tenantId}/modules", async (string tenantId, PlatformMasterDbContext db) =>
        {
            var tenant = await db.Tenants.AsNoTracking().SingleOrDefaultAsync(t => t.TenantId == tenantId);
            if (tenant == null) return Results.NotFound();

            var entitlements = await (from m in db.Modules.AsNoTracking()
                                      join e in db.ModuleEntitlements.AsNoTracking().Where(x => x.TenantId == tenantId)
                                      on m.ModuleId equals e.ModuleId into ents
                                      from ent in ents.DefaultIfEmpty()
                                      select new
                                      {
                                          m.ModuleId,
                                          m.DisplayName,
                                          m.Description,
                                          m.IsImplemented,
                                          m.RequiredDependencies,
                                          IsEnabled = ent != null && ent.IsEnabled,
                                          Reason = ent != null ? ent.Reason : "",
                                          UpdatedAtUtc = ent != null ? (DateTime?)ent.UpdatedAtUtc : null,
                                          UpdatedBy = ent != null ? ent.UpdatedBy : "",
                                          RowVersion = ent != null ? ent.RowVersion : null
                                      }).ToListAsync();

            return Results.Ok(entitlements);
        });

        // 8. Enable or disable module for a tenant (with audit and dependency verification)
        master.MapPut("/tenants/{tenantId}/modules/{moduleId}", async (string tenantId, string moduleId,
            UpdateModuleEntitlementRequest request, PlatformMasterDbContext db, ClaimsPrincipal actor) =>
        {
            if (string.IsNullOrWhiteSpace(request.Reason))
                return Results.BadRequest(new { error = "A mandatory reason must be provided for module entitlement changes." });

            var tenant = await db.Tenants.SingleOrDefaultAsync(t => t.TenantId == tenantId);
            if (tenant == null) return Results.NotFound(new { error = $"Tenant '{tenantId}' not found." });

            var module = await db.Modules.SingleOrDefaultAsync(m => m.ModuleId == moduleId);
            if (module == null) return Results.NotFound(new { error = $"Module '{moduleId}' does not exist in catalog." });

            string actorName = actor.FindFirstValue(ClaimTypes.Name) ?? actor.FindFirstValue(ClaimTypes.NameIdentifier) ?? "SuperAdmin";
            var now = DateTime.UtcNow;

            if (request.IsEnabled)
            {
                // Verify module is implemented
                if (!module.IsImplemented)
                    return Results.BadRequest(new { error = $"Module '{module.DisplayName}' is not implemented yet and cannot be enabled." });

                var currentPlan = await db.SubscriptionPlans.AsNoTracking().SingleOrDefaultAsync(p => p.PlanId == tenant.CurrentPlanId);
                if (currentPlan != null && !currentPlan.AllowsBranching &&
                    moduleId is "Branching" or "BranchSpecificAccess")
                {
                    return Results.BadRequest(new { error = $"Module '{module.DisplayName}' requires an Enterprise (PlanC) subscription with branching enabled." });
                }

                // Verify dependencies
                if (!string.IsNullOrWhiteSpace(module.RequiredDependencies))
                {
                    var deps = module.RequiredDependencies.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                    var activeEnts = await db.ModuleEntitlements.AsNoTracking()
                        .Where(e => e.TenantId == tenantId && e.IsEnabled)
                        .Select(e => e.ModuleId)
                        .ToListAsync();

                    var missingDeps = deps.Where(d => !activeEnts.Contains(d)).ToList();
                    if (missingDeps.Count > 0)
                        return Results.BadRequest(new { error = $"Cannot enable '{module.DisplayName}'. Required dependencies not enabled: {string.Join(", ", missingDeps)}." });
                }
            }
            else
            {
                // Verify no dependent modules remain enabled
                var allModules = await db.Modules.AsNoTracking().ToListAsync();
                var activeEnts = await db.ModuleEntitlements.AsNoTracking()
                    .Where(e => e.TenantId == tenantId && e.IsEnabled && e.ModuleId != moduleId)
                    .Select(e => e.ModuleId)
                    .ToListAsync();

                var dependentActive = allModules
                    .Where(m => activeEnts.Contains(m.ModuleId) &&
                                m.RequiredDependencies.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Contains(moduleId))
                    .Select(m => m.DisplayName)
                    .ToList();

                if (dependentActive.Count > 0)
                {
                    return Results.Conflict(new
                    {
                        error = $"Cannot disable '{module.DisplayName}' because the following enabled modules depend on it: {string.Join(", ", dependentActive)}. Disable dependent modules first."
                    });
                }
            }

            var entitlement = await db.ModuleEntitlements.SingleOrDefaultAsync(e => e.TenantId == tenantId && e.ModuleId == moduleId);
            if (entitlement == null)
            {
                entitlement = new TenantModuleEntitlement
                {
                    TenantId = tenantId,
                    ModuleId = moduleId,
                    IsEnabled = request.IsEnabled,
                    Reason = request.Reason.Trim(),
                    UpdatedBy = actorName,
                    UpdatedAtUtc = now
                };
                db.ModuleEntitlements.Add(entitlement);
            }
            else
            {
                entitlement.IsEnabled = request.IsEnabled;
                entitlement.Reason = request.Reason.Trim();
                entitlement.UpdatedBy = actorName;
                entitlement.UpdatedAtUtc = now;
            }

            // Record immutable audit history
            db.ModuleAudits.Add(new ModuleAuditEntry
            {
                TenantId = tenantId,
                ModuleId = moduleId,
                Actor = actorName,
                Action = request.IsEnabled ? "Enabled" : "Disabled",
                Reason = request.Reason.Trim(),
                OccurredAtUtc = now
            });

            await db.SaveChangesAsync();

            return Results.Ok(new
            {
                entitlement.TenantId,
                entitlement.ModuleId,
                entitlement.IsEnabled,
                entitlement.Reason,
                entitlement.UpdatedBy,
                entitlement.UpdatedAtUtc,
                entitlement.RowVersion
            });
        });

        // 9. View module management and platform audit log
        master.MapGet("/audit", async (string? tenantId, PlatformMasterDbContext db) =>
        {
            var query = db.ModuleAudits.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(tenantId))
                query = query.Where(a => a.TenantId == tenantId);

            var audits = await query.OrderByDescending(a => a.OccurredAtUtc).Take(500).ToListAsync();
            return Results.Ok(audits);
        });

        // 10. List subscription plans
        master.MapGet("/plans", async (PlatformMasterDbContext db) =>
        {
            var plans = await db.SubscriptionPlans.AsNoTracking().OrderBy(p => p.PlanId).ToListAsync();
            return Results.Ok(plans);
        });

        // 11. Get tenant subscription
        master.MapGet("/tenants/{tenantId}/subscription", async (string tenantId, PlatformMasterDbContext db) =>
        {
            var tenant = await db.Tenants.AsNoTracking().SingleOrDefaultAsync(t => t.TenantId == tenantId);
            if (tenant == null) return Results.NotFound();

            var subscription = await db.Subscriptions.AsNoTracking()
                .Where(s => s.TenantId == tenantId && s.Status == "Active")
                .OrderByDescending(s => s.StartDateUtc)
                .FirstOrDefaultAsync();

            var plan = subscription != null ? await db.SubscriptionPlans.AsNoTracking().SingleOrDefaultAsync(p => p.PlanId == subscription.PlanId) : null;
            var audits = await db.SubscriptionAudits.AsNoTracking().Where(a => a.TenantId == tenantId).OrderByDescending(a => a.OccurredAtUtc).Take(50).ToListAsync();

            return Results.Ok(new
            {
                tenant.TenantId,
                tenant.DisplayName,
                tenant.CurrentPlanId,
                Subscription = subscription,
                Plan = plan,
                AuditHistory = audits
            });
        });

        // 12. Upgrade or change tenant subscription plan
        master.MapPut("/tenants/{tenantId}/subscription", async (string tenantId, ChangeSubscriptionRequest request, PlatformMasterDbContext db, ClaimsPrincipal actor) =>
        {
            if (string.IsNullOrWhiteSpace(request.PlanId))
                return Results.BadRequest(new { error = "PlanId is required." });
            if (string.IsNullOrWhiteSpace(request.Reason))
                return Results.BadRequest(new { error = "A mandatory reason must be provided for subscription plan changes." });

            var tenant = await db.Tenants.SingleOrDefaultAsync(t => t.TenantId == tenantId);
            if (tenant == null) return Results.NotFound(new { error = $"Tenant '{tenantId}' not found." });

            var newPlan = await db.SubscriptionPlans.SingleOrDefaultAsync(p => p.PlanId == request.PlanId);
            if (newPlan == null) return Results.NotFound(new { error = $"Subscription plan '{request.PlanId}' does not exist." });

            string actorName = actor.FindFirstValue(ClaimTypes.Name) ?? actor.FindFirstValue(ClaimTypes.NameIdentifier) ?? "SuperAdmin";
            var now = DateTime.UtcNow;

            var existingSub = await db.Subscriptions.FirstOrDefaultAsync(s => s.TenantId == tenantId && s.Status == "Active");
            string action = existingSub == null ? "Created" : "Upgraded";

            if (existingSub == null)
            {
                existingSub = new TenantSubscription
                {
                    TenantId = tenantId,
                    PlanId = request.PlanId,
                    Status = "Active",
                    BillingCycle = "Monthly",
                    PriceAmount = newPlan.MonthlyPrice,
                    StartDateUtc = now,
                    AutoRenew = true,
                    UpdatedBy = actorName,
                    UpdatedAtUtc = now
                };
                db.Subscriptions.Add(existingSub);
            }
            else
            {
                existingSub.PlanId = request.PlanId;
                existingSub.PriceAmount = newPlan.MonthlyPrice;
                existingSub.UpdatedBy = actorName;
                existingSub.UpdatedAtUtc = now;
            }

            tenant.CurrentPlanId = request.PlanId;
            tenant.UpdatedAtUtc = now;

            db.SubscriptionAudits.Add(new SubscriptionAuditEntry
            {
                TenantId = tenantId,
                PlanId = request.PlanId,
                Actor = actorName,
                Action = action,
                Reason = request.Reason.Trim(),
                OccurredAtUtc = now
            });

            // Reconcile module entitlements according to the new plan
            var modules = newPlan.IncludedModules.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            foreach (var modId in modules)
            {
                var ent = await db.ModuleEntitlements.SingleOrDefaultAsync(e => e.TenantId == tenantId && e.ModuleId == modId);
                if (ent == null)
                {
                    db.ModuleEntitlements.Add(new TenantModuleEntitlement
                    {
                        TenantId = tenantId,
                        ModuleId = modId,
                        IsEnabled = true,
                        Reason = $"Entitled per upgrade to {newPlan.PlanName}",
                        UpdatedBy = actorName,
                        UpdatedAtUtc = now
                    });
                }
                else
                {
                    ent.IsEnabled = true;
                    ent.UpdatedAtUtc = now;
                }
            }

            await db.SaveChangesAsync();

            return Results.Ok(new
            {
                tenant.TenantId,
                tenant.CurrentPlanId,
                PlanName = newPlan.PlanName,
                existingSub.Status,
                existingSub.StartDateUtc,
                existingSub.UpdatedAtUtc
            });
        });

        // 13. SuperAdmin Subscriptions & Platform Income Overview
        master.MapGet("/subscriptions/overview", async (PlatformMasterDbContext db) =>
        {
            var plansMut = await db.SubscriptionPlans.OrderBy(p => p.PlanId).ToListAsync();
            var defaultPrices = new Dictionary<string, (decimal Monthly, decimal Annual)>(StringComparer.OrdinalIgnoreCase)
            {
                ["PlanA"] = (1999m, 19990m),
                ["PlanB"] = (3999m, 39990m),
                ["PlanC"] = (6999m, 69990m)
            };
            bool planSeeded = false;
            foreach (var p in plansMut)
            {
                if (p.MonthlyPrice <= 0m && defaultPrices.TryGetValue(p.PlanId, out var dp))
                {
                    p.MonthlyPrice = dp.Monthly;
                    p.AnnualPrice = dp.Annual;
                    planSeeded = true;
                }
            }
            if (planSeeded) await db.SaveChangesAsync();

            var planPriceMap = plansMut.ToDictionary(p => p.PlanId, p => p.MonthlyPrice, StringComparer.OrdinalIgnoreCase);
            var subsMut = await db.Subscriptions.ToListAsync();
            bool subSeeded = false;
            foreach (var s in subsMut)
            {
                if (s.PriceAmount <= 0m && planPriceMap.TryGetValue(s.PlanId, out decimal price))
                {
                    s.PriceAmount = price;
                    subSeeded = true;
                }
            }
            if (subSeeded) await db.SaveChangesAsync();

            if (!await db.SubscriptionPayments.AnyAsync())
            {
                foreach (var s in subsMut.Where(x => x.Status == "Active"))
                {
                    decimal amt = s.PriceAmount > 0m ? s.PriceAmount : planPriceMap.GetValueOrDefault(s.PlanId, 1999m);
                    db.SubscriptionPayments.Add(new SubscriptionPayment
                    {
                        TenantId = s.TenantId,
                        PlanId = s.PlanId,
                        BillingCycle = s.BillingCycle,
                        AmountPaid = amt,
                        PaymentMethod = "Bank Transfer",
                        ReferenceNo = $"SUB-{s.TenantId.ToUpperInvariant()}-001",
                        PaidAtUtc = s.StartDateUtc,
                        RecordedBy = "SystemProvisioning",
                        Notes = $"Initial {s.PlanId} subscription billing"
                    });
                }
                await db.SaveChangesAsync();
            }

            var tenants = await db.Tenants.AsNoTracking().OrderBy(t => t.TenantId).ToListAsync();
            var plans = plansMut;
            var subs = subsMut.OrderByDescending(s => s.StartDateUtc).ToList();

            var tenantPaymentAggs = await db.SubscriptionPayments.AsNoTracking()
                .GroupBy(p => p.TenantId)
                .Select(g => new { TenantId = g.Key, TotalPaid = g.Sum(x => x.AmountPaid), LastPaidAtUtc = g.Max(x => x.PaidAtUtc) })
                .ToDictionaryAsync(x => x.TenantId, StringComparer.OrdinalIgnoreCase);

            var planPaymentAggs = await db.SubscriptionPayments.AsNoTracking()
                .GroupBy(p => p.PlanId)
                .Select(g => new { PlanId = g.Key, CollectedTotal = g.Sum(x => x.AmountPaid) })
                .ToDictionaryAsync(x => x.PlanId, x => x.CollectedTotal, StringComparer.OrdinalIgnoreCase);

            var recentRawPayments = await db.SubscriptionPayments.AsNoTracking()
                .OrderByDescending(p => p.PaidAtUtc)
                .Take(50)
                .ToListAsync();

            var planById = plans.ToDictionary(p => p.PlanId, StringComparer.OrdinalIgnoreCase);
            var subByTenant = subs
                .GroupBy(s => s.TenantId, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(
                    g => g.Key,
                    g => g.FirstOrDefault(s => s.Status == "Active") ?? g.First(),
                    StringComparer.OrdinalIgnoreCase);

            var subscribers = tenants.Select(t =>
            {
                subByTenant.TryGetValue(t.TenantId, out var sub);
                string planId = sub?.PlanId ?? t.CurrentPlanId;
                planById.TryGetValue(planId, out var plan);
                decimal monthlyRate = sub != null && sub.PriceAmount > 0m
                    ? (string.Equals(sub.BillingCycle, "Annual", StringComparison.OrdinalIgnoreCase) ? Math.Round(sub.PriceAmount / 12m, 2) : sub.PriceAmount)
                    : (plan?.MonthlyPrice ?? 0m);
                tenantPaymentAggs.TryGetValue(t.TenantId, out var payAgg);

                return new
                {
                    t.TenantId,
                    t.DisplayName,
                    t.CompanyCode,
                    tenantStatus = t.Status,
                    planId,
                    planName = plan?.PlanName ?? planId,
                    subscriptionStatus = sub?.Status ?? (t.IsActive ? "Active" : "Suspended"),
                    billingCycle = sub?.BillingCycle ?? "Monthly",
                    monthlyRate,
                    annualRate = plan?.AnnualPrice ?? (monthlyRate * 10m),
                    autoRenew = sub?.AutoRenew ?? true,
                    startDateUtc = sub?.StartDateUtc ?? t.CreatedAtUtc,
                    endDateUtc = sub?.EndDateUtc,
                    totalPaid = payAgg?.TotalPaid ?? 0m,
                    lastPaidAtUtc = payAgg?.LastPaidAtUtc
                };
            }).ToList();

            var activePaid = subscribers.Where(s => s.subscriptionStatus == "Active" && s.tenantStatus != "Suspended").ToList();
            decimal mrr = activePaid.Sum(s => s.monthlyRate);
            decimal arr = mrr * 12m;
            decimal totalCollectedIncome = planPaymentAggs.Values.Sum();

            var activeByPlan = activePaid
                .GroupBy(s => s.planId, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.ToList(), StringComparer.OrdinalIgnoreCase);

            var planBreakdown = plans.Select(p =>
            {
                activeByPlan.TryGetValue(p.PlanId, out var matched);
                planPaymentAggs.TryGetValue(p.PlanId, out decimal collected);
                return new
                {
                    p.PlanId,
                    p.PlanName,
                    p.MonthlyPrice,
                    p.AnnualPrice,
                    subscriberCount = matched?.Count ?? 0,
                    monthlyRevenue = matched?.Sum(x => x.monthlyRate) ?? 0m,
                    collectedTotal = collected
                };
            }).ToList();

            var tenantNameMap = tenants.ToDictionary(t => t.TenantId, t => t.DisplayName, StringComparer.OrdinalIgnoreCase);
            var recentPayments = recentRawPayments.Select(p => new
            {
                p.Id,
                p.TenantId,
                tenantName = tenantNameMap.TryGetValue(p.TenantId, out var dn) ? dn : p.TenantId,
                p.PlanId,
                p.BillingCycle,
                p.AmountPaid,
                p.PaymentMethod,
                p.ReferenceNo,
                p.PaidAtUtc,
                p.RecordedBy,
                p.Notes
            }).ToList();

            return Results.Ok(new
            {
                kpis = new
                {
                    mrr,
                    arr,
                    totalCollectedIncome,
                    activeSubscribers = activePaid.Count,
                    totalTenants = tenants.Count
                },
                planBreakdown,
                subscribers,
                payments = recentPayments
            });
        });

        // 14. Record a SuperAdmin subscription payment / renewal
        master.MapPost("/tenants/{tenantId}/subscription-payments", async (
            string tenantId,
            RecordSubscriptionPaymentRequest request,
            PlatformMasterDbContext db,
            ClaimsPrincipal actor) =>
        {
            var tenant = await db.Tenants.SingleOrDefaultAsync(t => t.TenantId == tenantId);
            if (tenant == null) return Results.NotFound(new { error = $"Tenant '{tenantId}' not found." });
            if (request.AmountPaid <= 0m) return Results.BadRequest(new { error = "AmountPaid must be greater than zero." });

            string planId = string.IsNullOrWhiteSpace(request.PlanId) ? tenant.CurrentPlanId : request.PlanId.Trim();
            string cycle = string.Equals(request.BillingCycle, "Annual", StringComparison.OrdinalIgnoreCase) ? "Annual" : "Monthly";
            string method = string.IsNullOrWhiteSpace(request.PaymentMethod) ? "Bank Transfer" : request.PaymentMethod.Trim();
            string actorName = actor.FindFirstValue(ClaimTypes.Name) ?? actor.FindFirstValue(ClaimTypes.NameIdentifier) ?? "SuperAdmin";
            var now = DateTime.UtcNow;

            var payment = new SubscriptionPayment
            {
                TenantId = tenantId,
                PlanId = planId,
                BillingCycle = cycle,
                AmountPaid = request.AmountPaid,
                PaymentMethod = method,
                ReferenceNo = string.IsNullOrWhiteSpace(request.ReferenceNo) ? $"SUB-{tenantId.ToUpperInvariant()}-{now:yyyyMMddHHmm}" : request.ReferenceNo.Trim(),
                PaidAtUtc = now,
                RecordedBy = actorName,
                Notes = request.Notes?.Trim() ?? ""
            };
            db.SubscriptionPayments.Add(payment);

            var sub = await db.Subscriptions.FirstOrDefaultAsync(s => s.TenantId == tenantId && s.Status == "Active");
            if (sub != null)
            {
                DateTime baseEnd = sub.EndDateUtc.HasValue && sub.EndDateUtc.Value > now ? sub.EndDateUtc.Value : now;
                sub.EndDateUtc = cycle == "Annual" ? baseEnd.AddYears(1) : baseEnd.AddMonths(1);
                sub.BillingCycle = cycle;
                sub.PriceAmount = request.AmountPaid;
                sub.UpdatedBy = actorName;
                sub.UpdatedAtUtc = now;
            }

            db.SubscriptionAudits.Add(new SubscriptionAuditEntry
            {
                TenantId = tenantId,
                PlanId = planId,
                Actor = actorName,
                Action = "PaymentRecorded",
                Reason = $"Recorded {cycle} payment ₱{request.AmountPaid:N2} via {method} ({payment.ReferenceNo})",
                OccurredAtUtc = now
            });

            await db.SaveChangesAsync();
            return Results.Created("/master/subscriptions/overview", payment);
        });

        // 15. Update Subscription Plan pricing (Monthly / Annual + optional sync to active subscribers)
        master.MapPut("/plans/{planId}/pricing", async (
            string planId,
            UpdatePlanPricingRequest request,
            PlatformMasterDbContext db,
            ClaimsPrincipal actor) =>
        {
            if (request.MonthlyPrice <= 0m)
                return Results.BadRequest(new { error = "MonthlyPrice must be greater than zero." });
            if (string.IsNullOrWhiteSpace(request.Reason))
                return Results.BadRequest(new { error = "A reason is required to change plan pricing." });

            var plan = await db.SubscriptionPlans.SingleOrDefaultAsync(p => p.PlanId == planId);
            if (plan == null)
                return Results.NotFound(new { error = $"Subscription plan '{planId}' not found." });

            decimal oldMonthly = plan.MonthlyPrice;
            decimal newMonthly = decimal.Round(request.MonthlyPrice, 2);
            decimal newAnnual = request.AnnualPrice is > 0m
                ? decimal.Round(request.AnnualPrice.Value, 2)
                : decimal.Round(newMonthly * 10m, 2);

            plan.MonthlyPrice = newMonthly;
            plan.AnnualPrice = newAnnual;

            int updatedSubs = 0;
            if (request.SyncActiveSubscribers)
            {
                var activeSubs = await db.Subscriptions
                    .Where(s => s.PlanId == plan.PlanId && s.Status == "Active")
                    .ToListAsync();
                foreach (var s in activeSubs)
                {
                    s.PriceAmount = string.Equals(s.BillingCycle, "Annual", StringComparison.OrdinalIgnoreCase)
                        ? newAnnual
                        : newMonthly;
                    s.UpdatedBy = actor.FindFirstValue(ClaimTypes.Name) ?? "SuperAdmin";
                    s.UpdatedAtUtc = DateTime.UtcNow;
                    updatedSubs++;
                }
            }

            string actorName = actor.FindFirstValue(ClaimTypes.Name) ?? actor.FindFirstValue(ClaimTypes.NameIdentifier) ?? "SuperAdmin";
            db.SubscriptionAudits.Add(new SubscriptionAuditEntry
            {
                TenantId = "_platform",
                PlanId = plan.PlanId,
                Actor = actorName,
                Action = "PlanPriceUpdated",
                Reason = $"Updated {plan.PlanId} MonthlyPrice ₱{oldMonthly:N2} → ₱{newMonthly:N2} (Annual ₱{newAnnual:N2}, synced {updatedSubs} subscriber(s)): {request.Reason.Trim()}",
                OccurredAtUtc = DateTime.UtcNow
            });

            await db.SaveChangesAsync();
            return Results.Ok(new
            {
                plan.PlanId,
                plan.PlanName,
                plan.MonthlyPrice,
                plan.AnnualPrice,
                syncedSubscribers = updatedSubs
            });
        });

        // Platform / SaaS Terms & Conditions (stored versioned in SystemSettings)
        const string PlatformTermsSettingKey = "Platform.TermsPolicies";

        static List<PlatformTermsPolicyDto> DefaultPlatformTerms() =>
        [
            new PlatformTermsPolicyDto(
                Version: "v1.0",
                Title: "RevCare SaaS Platform Terms of Service & Subscription Agreement",
                IsActive: true,
                PublishedAtUtc: DateTime.UtcNow,
                PublishedBy: "System Default",
                Clauses:
                [
                    "Subscription & Billing Cycles: Tenants subscribe to Plan A, Plan B, or Plan C on a Monthly or Annual billing cycle. Renewal fees are due on or before the stated renewal date in Philippine Pesos (PHP).",
                    "Multi-Tenant Data Isolation & Privacy: Each tenant operates on a dedicated, isolated SQL database. RevCare processes customer and workshop records in compliance with the Philippine Data Privacy Act of 2012 (RA 10173).",
                    "Service Availability & Cloud Backups: Platform administrators maintain scheduled cloud backup synchronization and database health monitoring to safeguard operational continuity across all active tenants.",
                    "Plan Upgrades, Modules & Feature Entitlements: Access to Business Intelligence, Retention & Loyalty, and Multi-Branch Management is governed by the tenant's active subscription plan and SuperAdmin module entitlements.",
                    "Suspension & Termination Policy: Accounts with overdue subscription balances or policy violations may be suspended by the Platform SuperAdmin without deleting historical financial or audit records.",
                    "Acceptable Use & Audit Accountability: Tenant owners are responsible for managing staff credentials, role assignments, and Bay PINs. All critical administrative and financial actions are permanently audit-logged."
                ])
        ];

        static async Task<List<PlatformTermsPolicyDto>> LoadPlatformTermsAsync(PlatformMasterDbContext db)
        {
            var setting = await db.SystemSettings.FirstOrDefaultAsync(s => s.SettingKey == PlatformTermsSettingKey);
            if (setting != null && !string.IsNullOrWhiteSpace(setting.SettingValue))
            {
                try
                {
                    var parsed = JsonSerializer.Deserialize<List<PlatformTermsPolicyDto>>(setting.SettingValue);
                    if (parsed is { Count: > 0 })
                        return parsed;
                }
                catch { }
            }

            var defaults = DefaultPlatformTerms();
            var json = JsonSerializer.Serialize(defaults);
            if (setting == null)
            {
                db.SystemSettings.Add(new PlatformSystemSetting
                {
                    SettingKey = PlatformTermsSettingKey,
                    SettingValue = json,
                    Description = "Versioned SaaS Platform Terms & Conditions policies.",
                    UpdatedBy = "System",
                    UpdatedAtUtc = DateTime.UtcNow
                });
            }
            else
            {
                setting.SettingValue = json;
                setting.UpdatedAtUtc = DateTime.UtcNow;
            }
            await db.SaveChangesAsync();
            return defaults;
        }

        master.MapGet("/platform-terms", async (PlatformMasterDbContext db) =>
        {
            var policies = await LoadPlatformTermsAsync(db);
            return Results.Ok(policies.OrderByDescending(p => p.IsActive).ThenByDescending(p => p.PublishedAtUtc));
        });

        master.MapPost("/platform-terms", async (SavePlatformTermsRequest request, PlatformMasterDbContext db, ClaimsPrincipal actor) =>
        {
            string version = (request.Version ?? "").Trim();
            string title = (request.Title ?? "").Trim();
            var clauses = (request.Clauses ?? [])
                .Select(c => (c ?? "").Trim())
                .Where(c => !string.IsNullOrWhiteSpace(c))
                .ToList();

            if (string.IsNullOrWhiteSpace(version) || version.Length > 40)
                return Results.BadRequest(new { error = "Enter a valid version label (up to 40 characters, e.g., v1.1)." });
            if (string.IsNullOrWhiteSpace(title) || title.Length > 200)
                return Results.BadRequest(new { error = "Enter a policy title (up to 200 characters)." });
            if (clauses.Count == 0)
                return Results.BadRequest(new { error = "Enter at least one policy clause." });

            var policies = await LoadPlatformTermsAsync(db);
            if (policies.Any(p => string.Equals(p.Version, version, StringComparison.OrdinalIgnoreCase)))
                return Results.Conflict(new { error = $"Platform terms version '{version}' already exists. Use a new version number." });

            string actorName = actor.FindFirstValue(ClaimTypes.Name) ?? actor.FindFirstValue(ClaimTypes.NameIdentifier) ?? "SuperAdmin";
            if (request.Activate)
                policies = policies.Select(p => p with { IsActive = false }).ToList();

            var created = new PlatformTermsPolicyDto(
                Version: version,
                Title: title,
                IsActive: request.Activate,
                PublishedAtUtc: DateTime.UtcNow,
                PublishedBy: actorName,
                Clauses: clauses);
            policies.Add(created);

            var setting = await db.SystemSettings.FirstAsync(s => s.SettingKey == PlatformTermsSettingKey);
            setting.SettingValue = JsonSerializer.Serialize(policies);
            setting.UpdatedBy = actorName;
            setting.UpdatedAtUtc = DateTime.UtcNow;

            db.SubscriptionAudits.Add(new SubscriptionAuditEntry
            {
                TenantId = "_platform",
                PlanId = "_terms",
                Actor = actorName,
                Action = "PlatformTermsPublished",
                Reason = $"Published Platform Terms {version} — {title} ({clauses.Count} clauses, active={request.Activate})",
                OccurredAtUtc = DateTime.UtcNow
            });

            await db.SaveChangesAsync();
            return Results.Created($"/master/platform-terms/{Uri.EscapeDataString(version)}", created);
        });

        master.MapPost("/platform-terms/{version}/activate", async (string version, PlatformMasterDbContext db, ClaimsPrincipal actor) =>
        {
            var policies = await LoadPlatformTermsAsync(db);
            var target = policies.FirstOrDefault(p => string.Equals(p.Version, version.Trim(), StringComparison.OrdinalIgnoreCase));
            if (target == null)
                return Results.NotFound(new { error = $"Platform terms version '{version}' not found." });

            string actorName = actor.FindFirstValue(ClaimTypes.Name) ?? actor.FindFirstValue(ClaimTypes.NameIdentifier) ?? "SuperAdmin";
            policies = policies
                .Select(p => p with { IsActive = string.Equals(p.Version, target.Version, StringComparison.OrdinalIgnoreCase) })
                .ToList();

            var setting = await db.SystemSettings.FirstAsync(s => s.SettingKey == PlatformTermsSettingKey);
            setting.SettingValue = JsonSerializer.Serialize(policies);
            setting.UpdatedBy = actorName;
            setting.UpdatedAtUtc = DateTime.UtcNow;

            db.SubscriptionAudits.Add(new SubscriptionAuditEntry
            {
                TenantId = "_platform",
                PlanId = "_terms",
                Actor = actorName,
                Action = "PlatformTermsActivated",
                Reason = $"Activated Platform Terms {target.Version} — {target.Title}",
                OccurredAtUtc = DateTime.UtcNow
            });

            await db.SaveChangesAsync();
            return Results.Ok(new { message = $"Platform Terms {target.Version} is now active." });
        });
    }

    private static (string FirstName, string LastName) ResolveOwnerNames(
        string? firstName,
        string? lastName,
        string? displayName,
        string fallbackUsername)
    {
        string fn = (firstName ?? "").Trim();
        string ln = (lastName ?? "").Trim();
        if (fn.Length > 0 || ln.Length > 0)
            return (fn, ln);

        string dn = (displayName ?? "").Trim();
        if (dn.Length > 0)
        {
            int sp = dn.IndexOf(' ');
            return sp > 0 ? (dn[..sp].Trim(), dn[(sp + 1)..].Trim()) : (dn, "");
        }

        return (fallbackUsername.Trim(), "");
    }

    private sealed record PlatformTermsPolicyDto(
        string Version,
        string Title,
        bool IsActive,
        DateTime PublishedAtUtc,
        string PublishedBy,
        List<string> Clauses);
}
