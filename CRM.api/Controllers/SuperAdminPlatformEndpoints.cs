#nullable enable
using System.Security.Claims;
using CRM.infrastructure.data;
using CRM.infrastructure.services;
using Microsoft.EntityFrameworkCore;

namespace CRM.api;

public static class MasterAdminReportAndControlEndpoints
{
    public static void MapMasterAdminReportAndControlEndpoints(this WebApplication app)
    {
        var master = app.MapGroup("/master").RequireAuthorization("MasterAdmin");

        // 1. View tenant's granular button/feature entitlements
        master.MapGet("/tenants/{tenantId}/features", async (string tenantId, PlatformMasterDbContext db) =>
        {
            var tenant = await db.Tenants.AsNoTracking().SingleOrDefaultAsync(t => t.TenantId == tenantId);
            if (tenant == null) return Results.NotFound();

            var modEnts = await db.ModuleEntitlements.AsNoTracking()
                .Where(e => e.TenantId == tenantId && e.IsEnabled)
                .Select(e => e.ModuleId)
                .ToListAsync();
            var enabledModSet = modEnts.ToHashSet(StringComparer.OrdinalIgnoreCase);

            var featDefs = await db.Features.AsNoTracking().OrderBy(f => f.ModuleId).ThenBy(f => f.FeatureKey).ToListAsync();
            var featEnts = await db.FeatureEntitlements.AsNoTracking()
                .Where(f => f.TenantId == tenantId)
                .ToDictionaryAsync(f => f.FeatureKey, StringComparer.OrdinalIgnoreCase);

            var result = featDefs.Select(f =>
            {
                bool hasRow = featEnts.TryGetValue(f.FeatureKey, out var ent);
                bool modEnabled = enabledModSet.Contains(f.ModuleId);
                return new
                {
                    f.FeatureKey,
                    f.ModuleId,
                    f.DisplayName,
                    f.Description,
                    ModuleEnabled = modEnabled,
                    IsEnabled = hasRow ? ent!.IsEnabled : true,
                    Reason = hasRow ? ent!.Reason : "Default (enabled with module)",
                    UpdatedBy = hasRow ? ent!.UpdatedBy : "System",
                    UpdatedAtUtc = hasRow ? (DateTime?)ent!.UpdatedAtUtc : null
                };
            }).ToList();

            return Results.Ok(result);
        });

        // 2. Toggle a specific button/feature for a tenant (with mandatory reason & audit)
        master.MapPut("/tenants/{tenantId}/features/{featureKey}", async (
            string tenantId,
            string featureKey,
            UpdateFeatureEntitlementRequest request,
            PlatformMasterDbContext db,
            ClaimsPrincipal actor) =>
        {
            if (string.IsNullOrWhiteSpace(request.Reason))
                return Results.BadRequest(new { error = "A mandatory reason must be provided for button/feature access changes." });

            var tenant = await db.Tenants.SingleOrDefaultAsync(t => t.TenantId == tenantId);
            if (tenant == null) return Results.NotFound(new { error = $"Tenant '{tenantId}' not found." });

            var feature = await db.Features.SingleOrDefaultAsync(f => f.FeatureKey == featureKey);
            if (feature == null) return Results.NotFound(new { error = $"Feature '{featureKey}' does not exist." });

            string actorName = actor.FindFirstValue(ClaimTypes.Name) ?? actor.FindFirstValue(ClaimTypes.NameIdentifier) ?? "SuperAdmin";
            var now = DateTime.UtcNow;

            var ent = await db.FeatureEntitlements.SingleOrDefaultAsync(e => e.TenantId == tenantId && e.FeatureKey == featureKey);
            if (ent == null)
            {
                ent = new TenantFeatureEntitlement
                {
                    TenantId = tenantId,
                    FeatureKey = featureKey,
                    IsEnabled = request.IsEnabled,
                    Reason = request.Reason.Trim(),
                    UpdatedBy = actorName,
                    UpdatedAtUtc = now
                };
                db.FeatureEntitlements.Add(ent);
            }
            else
            {
                ent.IsEnabled = request.IsEnabled;
                ent.Reason = request.Reason.Trim();
                ent.UpdatedBy = actorName;
                ent.UpdatedAtUtc = now;
            }

            db.ModuleAudits.Add(new ModuleAuditEntry
            {
                TenantId = tenantId,
                ModuleId = featureKey,
                Actor = actorName,
                Action = request.IsEnabled ? "FeatureEnabled" : "FeatureDisabled",
                Reason = request.Reason.Trim(),
                OccurredAtUtc = now
            });

            await db.SaveChangesAsync();

            return Results.Ok(new
            {
                ent.TenantId,
                ent.FeatureKey,
                ent.IsEnabled,
                ent.Reason,
                ent.UpdatedBy,
                ent.UpdatedAtUtc
            });
        });

        // 3. Platform-Wide ("As a Whole") SuperAdmin Report
        master.MapGet("/reports/summary", async (
            int? days,
            DateTime? fromUtc,
            DateTime? toUtc,
            PlatformMasterDbContext db,
            ITenantDbContextFactory tenantDbFactory) =>
        {
            var (startUtc, endUtc, isAllTime) = ResolveWindow(days, fromUtc, toUtc);
            string rangeLabel = FormatRangeLabel(days, fromUtc, toUtc, startUtc, endUtc, isAllTime);
            var tenants = await db.Tenants.AsNoTracking().OrderBy(t => t.TenantId).ToListAsync();
            var modules = await db.Modules.AsNoTracking().OrderBy(m => m.ModuleId).ToListAsync();
            var allModEnts = await db.ModuleEntitlements.AsNoTracking().ToListAsync();
            var allFeatEnts = await db.FeatureEntitlements.AsNoTracking().ToListAsync();
            var allMembers = await db.Memberships.AsNoTracking().ToListAsync();
            var recentAudits = await db.ModuleAudits.AsNoTracking()
                .OrderByDescending(a => a.OccurredAtUtc)
                .Take(25)
                .ToListAsync();

            var tenantRows = new List<TenantTelemetrySummary>();
            foreach (var t in tenants)
            {
                var summary = await CollectTenantTelemetryAsync(t, allModEnts, allFeatEnts, allMembers, tenantDbFactory, startUtc, endUtc, isAllTime);
                tenantRows.Add(summary);
            }

            var planBreakdown = tenants
                .GroupBy(t => t.CurrentPlanId)
                .Select(g => new { planId = g.Key, count = g.Count() })
                .OrderBy(x => x.planId)
                .ToList();

            var moduleAdoption = modules.Select(m =>
            {
                int enabledCount = allModEnts.Count(e => e.ModuleId == m.ModuleId && e.IsEnabled);
                return new
                {
                    m.ModuleId,
                    m.DisplayName,
                    m.IsImplemented,
                    enabledTenants = enabledCount,
                    totalTenants = tenants.Count,
                    adoptionPct = tenants.Count > 0 ? Math.Round((double)enabledCount / tenants.Count * 100.0, 1) : 0.0
                };
            }).ToList();

            var ratedTenants = tenantRows.Where(r => r.DbReachable && r.FeedbackCount > 0).ToList();
            double platformCsat = ratedTenants.Count > 0 ? Math.Round(ratedTenants.Average(r => r.CsatPct), 1) : 0.0;

            return Results.Ok(new
            {
                generatedAtUtc = DateTime.UtcNow,
                rangeLabel,
                window = new { isAllTime, startUtc, endUtc },
                platformTotals = new
                {
                    totalTenants = tenants.Count,
                    readyTenants = tenants.Count(t => t.Status == "Ready" && t.IsActive),
                    provisioningTenants = tenants.Count(t => t.Status == "Provisioning"),
                    suspendedTenants = tenants.Count(t => t.Status == "Suspended" || !t.IsActive),
                    reachableDatabases = tenantRows.Count(r => r.DbReachable),
                    totalActiveStaff = tenantRows.Sum(r => r.ActiveStaffCount),
                    totalCustomers = tenantRows.Sum(r => r.CustomerCount),
                    totalJobOrders = tenantRows.Sum(r => r.JobOrderCount),
                    totalCompletedJobs = tenantRows.Sum(r => r.CompletedJobCount),
                    totalNetCollections = tenantRows.Sum(r => r.NetCollections),
                    totalRefunds = tenantRows.Sum(r => r.RefundsIssued),
                    averageCsatPct = platformCsat,
                    totalOpenComplaints = tenantRows.Sum(r => r.OpenComplaints),
                    totalBiActions = tenantRows.Sum(r => r.BiActionsCount)
                },
                planBreakdown,
                moduleAdoption,
                tenantSummaries = tenantRows,
                recentAudits
            });
        });

        // 4. Per-Tenant SuperAdmin Report
        master.MapGet("/reports/tenants/{tenantId}", async (
            string tenantId,
            int? days,
            DateTime? fromUtc,
            DateTime? toUtc,
            PlatformMasterDbContext db,
            ITenantDbContextFactory tenantDbFactory) =>
        {
            var tenant = await db.Tenants.AsNoTracking().SingleOrDefaultAsync(t => t.TenantId == tenantId);
            if (tenant == null) return Results.NotFound(new { error = $"Tenant '{tenantId}' not found." });

            var (startUtc, endUtc, isAllTime) = ResolveWindow(days, fromUtc, toUtc);
            string rangeLabel = FormatRangeLabel(days, fromUtc, toUtc, startUtc, endUtc, isAllTime);
            var modDefs = await db.Modules.AsNoTracking().OrderBy(m => m.ModuleId).ToListAsync();
            var modEnts = await db.ModuleEntitlements.AsNoTracking().Where(e => e.TenantId == tenantId).ToListAsync();
            var featDefs = await db.Features.AsNoTracking().OrderBy(f => f.ModuleId).ThenBy(f => f.FeatureKey).ToListAsync();
            var featEnts = await db.FeatureEntitlements.AsNoTracking().Where(f => f.TenantId == tenantId).ToListAsync();
            var members = await db.Memberships.AsNoTracking().Where(m => m.TenantId == tenantId).ToListAsync();
            var audits = await db.ModuleAudits.AsNoTracking()
                .Where(a => a.TenantId == tenantId)
                .OrderByDescending(a => a.OccurredAtUtc)
                .Take(30)
                .ToListAsync();
            var subAudits = await db.SubscriptionAudits.AsNoTracking()
                .Where(a => a.TenantId == tenantId)
                .OrderByDescending(a => a.OccurredAtUtc)
                .Take(15)
                .ToListAsync();

            var telemetry = await CollectTenantTelemetryAsync(tenant, modEnts, featEnts, members, tenantDbFactory, startUtc, endUtc, isAllTime);

            var roleBreakdown = members
                .Where(m => m.IsActive)
                .GroupBy(m => TenantPermissions.ExtractBaseRole(m.Role))
                .Select(g => new { role = g.Key, count = g.Count() })
                .OrderByDescending(x => x.count)
                .ToList();

            var moduleStatus = modDefs.Select(m =>
            {
                var ent = modEnts.FirstOrDefault(e => e.ModuleId == m.ModuleId);
                return new
                {
                    m.ModuleId,
                    m.DisplayName,
                    m.IsImplemented,
                    isEnabled = ent?.IsEnabled ?? false,
                    reason = ent?.Reason ?? "",
                    updatedBy = ent?.UpdatedBy ?? "",
                    updatedAtUtc = ent?.UpdatedAtUtc
                };
            }).ToList();

            var enabledModSet = modEnts.Where(e => e.IsEnabled).Select(e => e.ModuleId).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var featureStatus = featDefs.Select(f =>
            {
                var ent = featEnts.FirstOrDefault(e => e.FeatureKey == f.FeatureKey);
                return new
                {
                    f.FeatureKey,
                    f.ModuleId,
                    f.DisplayName,
                    moduleEnabled = enabledModSet.Contains(f.ModuleId),
                    isEnabled = ent?.IsEnabled ?? true,
                    reason = ent?.Reason ?? "Default",
                    updatedBy = ent?.UpdatedBy ?? "System",
                    updatedAtUtc = ent?.UpdatedAtUtc
                };
            }).ToList();

            return Results.Ok(new
            {
                generatedAtUtc = DateTime.UtcNow,
                rangeLabel,
                window = new { isAllTime, startUtc, endUtc },
                tenant = new
                {
                    tenant.TenantId,
                    tenant.DisplayName,
                    tenant.CompanyCode,
                    tenant.ConnectionKey,
                    tenant.ServerName,
                    tenant.DatabaseName,
                    tenant.CurrentPlanId,
                    tenant.Status,
                    tenant.IsActive,
                    tenant.CreatedAtUtc,
                    tenant.UpdatedAtUtc
                },
                telemetry,
                roleBreakdown,
                moduleStatus,
                featureStatus,
                recentAudits = audits,
                subscriptionAudits = subAudits
            });
        });

        // 5. System Configuration
        master.MapGet("/system/config", async (PlatformMasterDbContext db, CloudBackupSyncService backupSync) =>
        {
            var settings = await db.SystemSettings.AsNoTracking().OrderBy(s => s.SettingKey).ToListAsync();
            return Results.Ok(new
            {
                backupConfigured = backupSync.IsConfiguredAndLocalMaster(),
                settings
            });
        });

        master.MapPut("/system/config", async (UpdateSystemSettingsRequest request, PlatformMasterDbContext db, ClaimsPrincipal actor) =>
        {
            if (request.Settings == null || request.Settings.Count == 0)
                return Results.BadRequest(new { error = "At least one setting entry is required." });

            string actorName = actor.FindFirstValue(ClaimTypes.Name) ?? actor.FindFirstValue(ClaimTypes.NameIdentifier) ?? "SuperAdmin";
            var now = DateTime.UtcNow;

            foreach (var item in request.Settings)
            {
                if (string.IsNullOrWhiteSpace(item.SettingKey)) continue;
                var existing = await db.SystemSettings.FindAsync(item.SettingKey);
                if (existing == null)
                {
                    db.SystemSettings.Add(new PlatformSystemSetting
                    {
                        SettingKey = item.SettingKey.Trim(),
                        SettingValue = item.SettingValue?.Trim() ?? "",
                        Description = item.Description?.Trim() ?? "",
                        UpdatedBy = actorName,
                        UpdatedAtUtc = now
                    });
                }
                else
                {
                    existing.SettingValue = item.SettingValue?.Trim() ?? "";
                    existing.UpdatedBy = actorName;
                    existing.UpdatedAtUtc = now;
                }
            }

            db.ModuleAudits.Add(new ModuleAuditEntry
            {
                TenantId = "platform",
                ModuleId = "SystemConfig",
                Actor = actorName,
                Action = "ConfigUpdated",
                Reason = $"Updated {request.Settings.Count} platform setting(s)",
                OccurredAtUtc = now
            });

            await db.SaveChangesAsync();
            return Results.Ok(await db.SystemSettings.AsNoTracking().OrderBy(s => s.SettingKey).ToListAsync());
        });

        // 6. Backup & Sync Management
        master.MapGet("/backup/status", (CloudBackupSyncService backupSync) =>
        {
            return Results.Ok(new
            {
                isConfiguredAndLocalMaster = backupSync.IsConfiguredAndLocalMaster(),
                environment = Environment.GetEnvironmentVariable("REVCARE_ENVIRONMENT") ?? "LOCAL"
            });
        });

        master.MapPost("/backup/sync", async (CloudBackupSyncService backupSync, PlatformMasterDbContext db, ClaimsPrincipal actor, CancellationToken ct) =>
        {
            if (!backupSync.IsConfiguredAndLocalMaster())
                return Results.BadRequest(new { error = "Cloud backup sync is only available when running against local PlatformMaster with CloudBackup connection strings configured." });

            var summary = await backupSync.SyncMasterAndTenantAAsync(ct);
            string actorName = actor.FindFirstValue(ClaimTypes.Name) ?? "SuperAdmin";
            db.ModuleAudits.Add(new ModuleAuditEntry
            {
                TenantId = "platform",
                ModuleId = "CloudBackup",
                Actor = actorName,
                Action = "BackupSynced",
                Reason = string.Join("; ", summary),
                OccurredAtUtc = DateTime.UtcNow
            });
            await db.SaveChangesAsync(ct);
            return Results.Ok(new { synced = summary, syncedAtUtc = DateTime.UtcNow });
        });

        master.MapGet("/backup/history", async (PlatformMasterDbContext db) =>
        {
            var rows = await db.ModuleAudits.AsNoTracking()
                .Where(a => a.ModuleId == "CloudBackup" && a.Action == "BackupSynced")
                .OrderByDescending(a => a.OccurredAtUtc)
                .Take(25)
                .Select(a => new
                {
                    a.Id,
                    a.Actor,
                    a.Action,
                    a.Reason,
                    a.OccurredAtUtc
                })
                .ToListAsync();
            return Results.Ok(rows);
        });

        // 7. Sync tenant module entitlements back to its current subscription plan defaults
        master.MapPost("/tenants/{tenantId}/sync-plan-defaults", async (
            string tenantId,
            PlatformMasterDbContext db,
            ClaimsPrincipal actor) =>
        {
            var tenant = await db.Tenants.SingleOrDefaultAsync(t => t.TenantId == tenantId);
            if (tenant == null) return Results.NotFound(new { error = $"Tenant '{tenantId}' not found." });

            var plan = await db.SubscriptionPlans.AsNoTracking().SingleOrDefaultAsync(p => p.PlanId == tenant.CurrentPlanId);
            if (plan == null) return Results.NotFound(new { error = $"Subscription plan '{tenant.CurrentPlanId}' not found." });

            var includedSet = plan.IncludedModules
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            string actorName = actor.FindFirstValue(ClaimTypes.Name) ?? "SuperAdmin";
            var now = DateTime.UtcNow;
            string reason = $"Synced module entitlements to {plan.PlanName} ({plan.PlanId}) defaults";

            var allModules = await db.Modules.AsNoTracking().ToListAsync();
            var existingEnts = await db.ModuleEntitlements.Where(e => e.TenantId == tenantId).ToListAsync();
            foreach (var mod in allModules)
            {
                bool shouldEnable = includedSet.Contains(mod.ModuleId);
                var ent = existingEnts.FirstOrDefault(e => e.ModuleId == mod.ModuleId);
                if (ent == null)
                {
                    db.ModuleEntitlements.Add(new TenantModuleEntitlement
                    {
                        TenantId = tenantId,
                        ModuleId = mod.ModuleId,
                        IsEnabled = shouldEnable,
                        Reason = reason,
                        UpdatedBy = actorName,
                        UpdatedAtUtc = now
                    });
                }
                else
                {
                    ent.IsEnabled = shouldEnable;
                    ent.Reason = reason;
                    ent.UpdatedBy = actorName;
                    ent.UpdatedAtUtc = now;
                }
            }

            db.ModuleAudits.Add(new ModuleAuditEntry
            {
                TenantId = tenantId,
                ModuleId = plan.PlanId,
                Actor = actorName,
                Action = "SyncedToPlanDefaults",
                Reason = reason,
                OccurredAtUtc = now
            });

            await db.SaveChangesAsync();
            return Results.Ok(new { tenantId, planId = plan.PlanId, enabledModules = includedSet.Count });
        });
    }

    private static string FormatRangeLabel(int? days, DateTime? fromUtc, DateTime? toUtc, DateTime startUtc, DateTime endUtc, bool isAllTime)
    {
        if (isAllTime) return "All Time";
        if (fromUtc.HasValue && toUtc.HasValue)
            return $"{startUtc.ToLocalTime():MMM dd, yyyy} - {endUtc.ToLocalTime():MMM dd, yyyy}";
        int span = days is > 0 and <= 3650 ? days.Value : 30;
        return $"Last {span} Days";
    }

    private static (DateTime StartUtc, DateTime EndUtc, bool IsAllTime) ResolveWindow(int? days, DateTime? fromUtc, DateTime? toUtc)
    {
        var now = DateTime.UtcNow;
        if (fromUtc.HasValue && toUtc.HasValue)
            return (fromUtc.Value.ToUniversalTime(), toUtc.Value.ToUniversalTime(), false);
        if (days == 0)
            return (DateTime.MinValue, now, true);
        int span = days is > 0 and <= 3650 ? days.Value : 30;
        return (now.AddDays(-span), now, false);
    }

    private static async Task<TenantTelemetrySummary> CollectTenantTelemetryAsync(
        TenantRegistration tenant,
        List<TenantModuleEntitlement> allModEnts,
        List<TenantFeatureEntitlement> allFeatEnts,
        List<TenantMembership> allMembers,
        ITenantDbContextFactory factory,
        DateTime startUtc,
        DateTime endUtc,
        bool isAllTime)
    {
        int enabledModulesCount = allModEnts.Count(e => e.TenantId == tenant.TenantId && e.IsEnabled);
        int disabledFeaturesCount = allFeatEnts.Count(f => f.TenantId == tenant.TenantId && !f.IsEnabled);
        int activeStaffCount = allMembers.Count(m => m.TenantId == tenant.TenantId && m.IsActive);

        bool dbReachable = false;
        string dbDiag = "";
        int customersCount = 0;
        int jobsCount = 0;
        int completedJobsCount = 0;
        int inquiriesCount = 0;
        int convertedInquiries = 0;
        decimal netCollections = 0m;
        decimal refundsIssued = 0m;
        int feedbackCount = 0;
        double csatPct = 0.0;
        int openComplaints = 0;
        int biActionsCount = 0;
        DateTime? lastActivityUtc = null;

        try
        {
            await using var tdb = await factory.CreateAsync(tenant.TenantId);
            if (await tdb.Database.CanConnectAsync())
            {
                dbReachable = true;
                var customers = await tdb.Customers.AsNoTracking().Where(c => c.IsActive).ToListAsync();
                customersCount = customers.Count;

                var jobs = await tdb.JobOrders.AsNoTracking().Where(j => !j.IsArchived).ToListAsync();
                var rangeJobs = isAllTime ? jobs : jobs.Where(j => j.CreatedAt >= startUtc && j.CreatedAt <= endUtc).ToList();
                jobsCount = rangeJobs.Count;
                completedJobsCount = rangeJobs.Count(j => j.Status is "Completed" or "Released");

                var inqs = await tdb.Inquiries.AsNoTracking().Where(i => i.IsActive).ToListAsync();
                var rangeInqs = isAllTime ? inqs : inqs.Where(i => i.CreatedAt >= startUtc && i.CreatedAt <= endUtc).ToList();
                inquiriesCount = rangeInqs.Count;
                convertedInquiries = rangeInqs.Count(i => i.ConvertedJobOrderId.HasValue);

                var pays = await tdb.Payments.AsNoTracking().Where(p => !p.IsVoided).ToListAsync();
                var rangePays = isAllTime ? pays : pays.Where(p => p.CreatedAt >= startUtc && p.CreatedAt <= endUtc).ToList();
                var refs = await tdb.Refunds.AsNoTracking().ToListAsync();
                var rangeRefs = isAllTime ? refs : refs.Where(r => r.RefundDateUtc >= startUtc && r.RefundDateUtc <= endUtc).ToList();

                refundsIssued = rangeRefs.Sum(r => r.Amount);
                netCollections = Math.Max(0m, rangePays.Sum(p => p.AmountPaid) - refundsIssued);

                var fbs = await tdb.Feedbacks.AsNoTracking().Where(f => f.IsActive).ToListAsync();
                var rangeFbs = isAllTime ? fbs : fbs.Where(f => f.CreatedAt >= startUtc && f.CreatedAt <= endUtc).ToList();
                feedbackCount = rangeFbs.Count;
                csatPct = feedbackCount > 0 ? Math.Round((double)rangeFbs.Count(f => f.RatingScore >= 4) / feedbackCount * 100.0, 1) : 0.0;

                openComplaints = await tdb.Complaints.AsNoTracking().CountAsync(c => c.IsActive && c.ResolutionStatus != "Resolved");

                if (!tdb.IsLegacyPrototypeTenantA)
                {
                    biActionsCount = await tdb.BusinessActions.AsNoTracking().CountAsync();
                }
                else
                {
                    biActionsCount = 0;
                }

                lastActivityUtc = await tdb.AuditEntries.AsNoTracking()
                    .OrderByDescending(a => a.OccurredAtUtc)
                    .Select(a => (DateTime?)a.OccurredAtUtc)
                    .FirstOrDefaultAsync();
            }
            else
            {
                dbDiag = "Database unreachable or not provisioned";
            }
        }
        catch (Exception ex)
        {
            dbDiag = ex.Message;
        }

        double convPct = inquiriesCount > 0 ? Math.Round((double)convertedInquiries / inquiriesCount * 100.0, 1) : 0.0;
        double compPct = jobsCount > 0 ? Math.Round((double)completedJobsCount / jobsCount * 100.0, 1) : 0.0;

        return new TenantTelemetrySummary(
            tenant.TenantId,
            tenant.DisplayName,
            tenant.CurrentPlanId,
            tenant.Status,
            tenant.IsActive,
            dbReachable,
            dbDiag,
            enabledModulesCount,
            disabledFeaturesCount,
            activeStaffCount,
            customersCount,
            jobsCount,
            completedJobsCount,
            compPct,
            inquiriesCount,
            convPct,
            netCollections,
            refundsIssued,
            feedbackCount,
            csatPct,
            openComplaints,
            biActionsCount,
            lastActivityUtc);
    }
}
