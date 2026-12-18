using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace CRM.infrastructure.data;

// MasterCrmDbContext remains the legacy desktop context until its explicit cutover.
public sealed class PlatformMasterDbContext(DbContextOptions<PlatformMasterDbContext> options) : IdentityDbContext(options)
{
    public DbSet<TenantRegistration> Tenants => Set<TenantRegistration>();
    public DbSet<TenantMembership> Memberships => Set<TenantMembership>();
    public DbSet<StaffAccessAudit> StaffAccessAudits => Set<StaffAccessAudit>();
    public DbSet<ModuleDefinition> Modules => Set<ModuleDefinition>();
    public DbSet<TenantModuleEntitlement> ModuleEntitlements => Set<TenantModuleEntitlement>();
    public DbSet<ModuleAuditEntry> ModuleAudits => Set<ModuleAuditEntry>();
    public DbSet<SubscriptionPlan> SubscriptionPlans => Set<SubscriptionPlan>();
    public DbSet<TenantSubscription> Subscriptions => Set<TenantSubscription>();
    public DbSet<SubscriptionAuditEntry> SubscriptionAudits => Set<SubscriptionAuditEntry>();
    public DbSet<SubscriptionPayment> SubscriptionPayments => Set<SubscriptionPayment>();
    public DbSet<FeatureDefinition> Features => Set<FeatureDefinition>();
    public DbSet<TenantFeatureEntitlement> FeatureEntitlements => Set<TenantFeatureEntitlement>();
    public DbSet<PlatformSystemSetting> SystemSettings => Set<PlatformSystemSetting>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<TenantRegistration>(e =>
        {
            e.HasKey(x => x.TenantId);
            e.Property(x => x.TenantId).HasMaxLength(50);
            e.Property(x => x.DisplayName).HasMaxLength(200).IsRequired();
            e.Property(x => x.CompanyCode).HasMaxLength(50).IsRequired().HasDefaultValue("");
            e.Property(x => x.ConnectionKey).HasMaxLength(100).IsRequired();
            e.Property(x => x.ServerName).HasMaxLength(200).IsRequired().HasDefaultValue(@"(localdb)\MSSQLLocalDB");
            e.Property(x => x.DatabaseName).HasMaxLength(200).IsRequired().HasDefaultValue("");
            e.Property(x => x.CurrentPlanId).HasMaxLength(50).IsRequired().HasDefaultValue("PlanA");
            e.Property(x => x.Status).HasMaxLength(50).IsRequired().HasDefaultValue("Provisioning");
            e.Property(x => x.IsActive).HasDefaultValue(true);
            e.Property(x => x.CreatedAtUtc).IsRequired();
            e.Property(x => x.UpdatedAtUtc).IsRequired();
            e.HasIndex(x => x.ConnectionKey).IsUnique();
        });

        builder.Entity<TenantMembership>(e =>
        {
            e.HasKey(x => new { x.TenantId, x.UserId });
            e.Property(x => x.TenantId).HasMaxLength(50);
            e.Property(x => x.UserId).HasMaxLength(450);
            e.Property(x => x.Role).HasMaxLength(50).IsRequired();
            e.Property(x => x.FirstName).HasMaxLength(80).IsRequired().HasDefaultValue("");
            e.Property(x => x.LastName).HasMaxLength(80).IsRequired().HasDefaultValue("");
            e.Ignore(x => x.DisplayName);
            e.Property(x => x.ProfileProvisioningStatus).HasMaxLength(50).IsRequired().HasDefaultValue("Synced");
            e.Property(x => x.ProvisioningFailureReason).HasMaxLength(500);
            e.Property(x => x.IsActive).HasDefaultValue(true);
            e.Property(x => x.CreatedAtUtc).IsRequired();
            e.Property(x => x.UpdatedAtUtc).IsRequired();
            e.Property(x => x.RowVersion).IsRowVersion();
            e.HasOne<TenantRegistration>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<IdentityUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<ModuleDefinition>(e =>
        {
            e.HasKey(x => x.ModuleId);
            e.Property(x => x.ModuleId).HasMaxLength(50);
            e.Property(x => x.DisplayName).HasMaxLength(100).IsRequired();
            e.Property(x => x.Description).HasMaxLength(500).IsRequired();
            e.Property(x => x.RequiredDependencies).HasMaxLength(200).IsRequired().HasDefaultValue("");
        });

        builder.Entity<TenantModuleEntitlement>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.TenantId).HasMaxLength(50).IsRequired();
            e.Property(x => x.ModuleId).HasMaxLength(50).IsRequired();
            e.Property(x => x.Reason).HasMaxLength(500).IsRequired().HasDefaultValue("");
            e.Property(x => x.UpdatedBy).HasMaxLength(100).IsRequired().HasDefaultValue("");
            e.Property(x => x.UpdatedAtUtc).IsRequired();
            e.Property(x => x.RowVersion).IsRowVersion();
            e.HasIndex(x => new { x.TenantId, x.ModuleId }).IsUnique();
            e.HasOne<TenantRegistration>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<ModuleDefinition>().WithMany().HasForeignKey(x => x.ModuleId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<ModuleAuditEntry>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.TenantId).HasMaxLength(50).IsRequired();
            e.Property(x => x.ModuleId).HasMaxLength(50).IsRequired();
            e.Property(x => x.Actor).HasMaxLength(100).IsRequired();
            e.Property(x => x.Action).HasMaxLength(50).IsRequired();
            e.Property(x => x.Reason).HasMaxLength(500).IsRequired().HasDefaultValue("");
            e.Property(x => x.OccurredAtUtc).IsRequired();
            e.HasIndex(x => new { x.TenantId, x.OccurredAtUtc });
        });

        builder.Entity<SubscriptionPayment>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.TenantId).HasMaxLength(50).IsRequired();
            e.Property(x => x.PlanId).HasMaxLength(50).IsRequired();
            e.Property(x => x.BillingCycle).HasMaxLength(20).IsRequired().HasDefaultValue("Monthly");
            e.Property(x => x.AmountPaid).HasPrecision(18, 2).IsRequired();
            e.Property(x => x.PaymentMethod).HasMaxLength(40).IsRequired().HasDefaultValue("Bank Transfer");
            e.Property(x => x.ReferenceNo).HasMaxLength(80).IsRequired().HasDefaultValue("");
            e.Property(x => x.PaidAtUtc).IsRequired();
            e.Property(x => x.RecordedBy).HasMaxLength(100).IsRequired().HasDefaultValue("SuperAdmin");
            e.Property(x => x.Notes).HasMaxLength(400).IsRequired().HasDefaultValue("");
            e.HasOne<TenantRegistration>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<SubscriptionPlan>().WithMany().HasForeignKey(x => x.PlanId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.TenantId, x.PaidAtUtc });
        });

        builder.Entity<SubscriptionPlan>(e =>
        {
            e.HasKey(x => x.PlanId);
            e.Property(x => x.PlanId).HasMaxLength(50);
            e.Property(x => x.PlanName).HasMaxLength(100).IsRequired();
            e.Property(x => x.Description).HasMaxLength(500).IsRequired();
            e.Property(x => x.IncludedModules).HasMaxLength(500).IsRequired().HasDefaultValue("");
            e.Property(x => x.AllowsBI).HasDefaultValue(false);
            e.Property(x => x.AllowsBranching).HasDefaultValue(false);
            e.Property(x => x.MaxBranches).HasDefaultValue(1);
            e.Property(x => x.MonthlyPrice).HasPrecision(18, 2).HasDefaultValue(0m);
            e.Property(x => x.AnnualPrice).HasPrecision(18, 2).HasDefaultValue(0m);
            e.Property(x => x.IsActive).HasDefaultValue(true);
            e.Property(x => x.CreatedAtUtc).IsRequired();
        });

        builder.Entity<TenantSubscription>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.TenantId).HasMaxLength(50).IsRequired();
            e.Property(x => x.PlanId).HasMaxLength(50).IsRequired();
            e.Property(x => x.Status).HasMaxLength(50).IsRequired().HasDefaultValue("Active");
            e.Property(x => x.BillingCycle).HasMaxLength(20).IsRequired().HasDefaultValue("Monthly");
            e.Property(x => x.PriceAmount).HasPrecision(18, 2).HasDefaultValue(0m);
            e.Property(x => x.AutoRenew).HasDefaultValue(true);
            e.Property(x => x.UpdatedBy).HasMaxLength(100).IsRequired().HasDefaultValue("");
            e.Property(x => x.StartDateUtc).IsRequired();
            e.Property(x => x.UpdatedAtUtc).IsRequired();
            e.Property(x => x.RowVersion).IsRowVersion();
            e.HasOne<TenantRegistration>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<SubscriptionPlan>().WithMany().HasForeignKey(x => x.PlanId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.TenantId, x.Status });
        });

        builder.Entity<SubscriptionAuditEntry>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.TenantId).HasMaxLength(50).IsRequired();
            e.Property(x => x.PlanId).HasMaxLength(50).IsRequired();
            e.Property(x => x.Actor).HasMaxLength(100).IsRequired();
            e.Property(x => x.Action).HasMaxLength(50).IsRequired();
            e.Property(x => x.Reason).HasMaxLength(500).IsRequired().HasDefaultValue("");
            e.Property(x => x.OccurredAtUtc).IsRequired();
            e.HasIndex(x => new { x.TenantId, x.OccurredAtUtc });
        });

        builder.Entity<SubscriptionPayment>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.TenantId).HasMaxLength(50).IsRequired();
            e.Property(x => x.PlanId).HasMaxLength(50).IsRequired();
            e.Property(x => x.BillingCycle).HasMaxLength(20).IsRequired().HasDefaultValue("Monthly");
            e.Property(x => x.AmountPaid).HasPrecision(18, 2).IsRequired();
            e.Property(x => x.PaymentMethod).HasMaxLength(40).IsRequired().HasDefaultValue("Bank Transfer");
            e.Property(x => x.ReferenceNo).HasMaxLength(80).IsRequired().HasDefaultValue("");
            e.Property(x => x.PaidAtUtc).IsRequired();
            e.Property(x => x.RecordedBy).HasMaxLength(100).IsRequired().HasDefaultValue("SuperAdmin");
            e.Property(x => x.Notes).HasMaxLength(400).IsRequired().HasDefaultValue("");
            e.HasOne<TenantRegistration>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<SubscriptionPlan>().WithMany().HasForeignKey(x => x.PlanId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.TenantId, x.PaidAtUtc });
        });

        builder.Entity<FeatureDefinition>(e =>
        {
            e.HasKey(x => x.FeatureKey);
            e.Property(x => x.FeatureKey).HasMaxLength(80);
            e.Property(x => x.ModuleId).HasMaxLength(50).IsRequired();
            e.Property(x => x.DisplayName).HasMaxLength(120).IsRequired();
            e.Property(x => x.Description).HasMaxLength(400).IsRequired().HasDefaultValue("");
            e.HasOne<ModuleDefinition>().WithMany().HasForeignKey(x => x.ModuleId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<TenantFeatureEntitlement>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.TenantId).HasMaxLength(50).IsRequired();
            e.Property(x => x.FeatureKey).HasMaxLength(80).IsRequired();
            e.Property(x => x.Reason).HasMaxLength(500).IsRequired().HasDefaultValue("");
            e.Property(x => x.UpdatedBy).HasMaxLength(100).IsRequired().HasDefaultValue("");
            e.Property(x => x.UpdatedAtUtc).IsRequired();
            e.Property(x => x.RowVersion).IsRowVersion();
            e.HasIndex(x => new { x.TenantId, x.FeatureKey }).IsUnique();
            e.HasOne<TenantRegistration>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<FeatureDefinition>().WithMany().HasForeignKey(x => x.FeatureKey).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<PlatformSystemSetting>(e =>
        {
            e.HasKey(x => x.SettingKey);
            e.Property(x => x.SettingKey).HasMaxLength(80);
            e.Property(x => x.SettingValue).IsRequired().HasDefaultValue("");
            e.Property(x => x.Description).HasMaxLength(400).IsRequired().HasDefaultValue("");
            e.Property(x => x.UpdatedBy).HasMaxLength(100).IsRequired().HasDefaultValue("");
            e.Property(x => x.UpdatedAtUtc).IsRequired();
        });
    }
}
