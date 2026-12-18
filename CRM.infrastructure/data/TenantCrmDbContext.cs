using crm.domain.entities;
using Microsoft.EntityFrameworkCore;
namespace CRM.infrastructure.data;

public partial class TenantCrmDbContext : DbContext
{
    public string AuditActor { get; set; } = "Unattributed application";
    public int? AuditBranchId { get; set; }
    public bool IsReviewOperation { get; set; }
    public Func<string, (bool Exists, bool IsActive, string Role)?>? StaffValidator { get; set; }
    public DbSet<TaskWork> TaskWork => Set<TaskWork>();
    public DbSet<TaskReview> TaskReviews => Set<TaskReview>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<JobOrder> JobOrders => Set<JobOrder>();
    public DbSet<JobTask> JobTasks => Set<JobTask>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Inquiry> Inquiries => Set<Inquiry>();
    public DbSet<Complaint> Complaints => Set<Complaint>();
    public DbSet<Feedback> Feedbacks => Set<Feedback>();
    public DbSet<AuditEntry> AuditEntries => Set<AuditEntry>();
    public DbSet<TenantDatabaseIdentity> DatabaseIdentity => Set<TenantDatabaseIdentity>();
    public DbSet<TenantStaff> Staff => Set<TenantStaff>();
    public DbSet<TaskAssignment> TaskAssignments => Set<TaskAssignment>();
    public DbSet<AssignmentHistory> AssignmentHistory => Set<AssignmentHistory>();
    public DbSet<ServiceOffering> Services => Set<ServiceOffering>();
    public DbSet<TenantBranch> Branches => Set<TenantBranch>();
    public DbSet<Vehicle> Vehicles => Set<Vehicle>();
    public DbSet<Estimate> Estimates => Set<Estimate>();
    public DbSet<EstimateLine> EstimateLines => Set<EstimateLine>();
    public DbSet<JobCancellationRequest> JobCancellationRequests => Set<JobCancellationRequest>();
    public DbSet<Refund> Refunds => Set<Refund>();
    public DbSet<BusinessAction> BusinessActions => Set<BusinessAction>();
    public DbSet<RetentionOutreach> RetentionOutreaches => Set<RetentionOutreach>();
    public DbSet<PromotionCampaign> PromotionCampaigns => Set<PromotionCampaign>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<LoyaltyAccount> LoyaltyAccounts => Set<LoyaltyAccount>();
    public DbSet<LoyaltyTransaction> LoyaltyTransactions => Set<LoyaltyTransaction>();
    public DbSet<PromotionRedemption> PromotionRedemptions => Set<PromotionRedemption>();
    public DbSet<InsuranceClaim> InsuranceClaims => Set<InsuranceClaim>();
    public DbSet<TermsPolicy> TermsPolicies => Set<TermsPolicy>();
    public DbSet<TermsClause> TermsClauses => Set<TermsClause>();
    public DbSet<JobOrderTermsAcceptance> JobOrderTermsAcceptances => Set<JobOrderTermsAcceptance>();

    private readonly string? _targetDatabaseName;
    public bool IsLegacyPrototypeTenantA => string.Equals(_targetDatabaseName, "RevCare_TenantA", StringComparison.OrdinalIgnoreCase);
    public bool UseLegacyCatalogTables { get; }

    public TenantCrmDbContext(DbContextOptions<TenantCrmDbContext> options) : base(options)
    {
        UseLegacyCatalogTables = options.FindExtension<LegacyCatalogTablesOptionsExtension>() != null;
        var relational = options.Extensions
            .OfType<Microsoft.EntityFrameworkCore.Infrastructure.RelationalOptionsExtension>()
            .FirstOrDefault();
        var connStr = relational?.ConnectionString;
        if (!string.IsNullOrWhiteSpace(connStr))
        {
            try
            {
                var builder = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(connStr);
                _targetDatabaseName = builder.InitialCatalog;
            }
            catch
            {
            }
        }
    }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        base.OnConfiguring(optionsBuilder);
        optionsBuilder.ReplaceService<Microsoft.EntityFrameworkCore.Infrastructure.IModelCacheKeyFactory, TenantCrmModelCacheKeyFactory>();
    }
    protected override void OnModelCreating(ModelBuilder builder)
    {
        WorkshopModel.Configure(builder);
        builder.Entity<TenantBranch>(e =>
        {
            e.HasKey(x => x.BranchId);
            e.Property(x => x.BranchCode).HasMaxLength(50).IsRequired();
            e.Property(x => x.BranchName).HasMaxLength(200).IsRequired();
            e.Property(x => x.Address).HasMaxLength(500);
            e.Property(x => x.ContactNumber).HasMaxLength(50);
            e.Property(x => x.IsActive).HasDefaultValue(true);
            e.Property(x => x.CreatedAtUtc).IsRequired();
            e.HasIndex(x => x.BranchCode).IsUnique();
        });
        if (!IsLegacyPrototypeTenantA)
        {
            builder.Entity<TenantBranch>(entity =>
            {
                entity.Property(x => x.ManagerUserId).HasMaxLength(450);
                entity.HasOne<TenantStaff>().WithMany().HasForeignKey(x => x.ManagerUserId).OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<JobOrder>(entity =>
            {
                entity.HasOne(x => x.Vehicle).WithMany().HasForeignKey(x => x.VehicleId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(x => x.ApprovedEstimate).WithMany().HasForeignKey(x => x.ApprovedEstimateId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne<TenantBranch>().WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);
                entity.Property(x => x.CancellationReason).HasMaxLength(500);
                entity.Property(x => x.CancelledBy).HasMaxLength(100);
            });

            builder.Entity<Payment>(entity =>
            {
                entity.HasOne<TenantBranch>().WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);
                entity.Property(x => x.PaymentPurpose).HasMaxLength(50).HasDefaultValue("Unknown");
                entity.Property(x => x.PayerType).HasMaxLength(50).HasDefaultValue("Unknown");
            });

            if (UseLegacyCatalogTables)
            {
                builder.Entity<Customer>().Ignore(x => x.FirstName);
                builder.Entity<Customer>().Ignore(x => x.LastName);
                builder.Entity<Customer>().Ignore(x => x.BranchId);
                builder.Entity<Inquiry>().Ignore(x => x.BranchId);
                builder.Entity<Complaint>().Ignore(x => x.BranchId);
                builder.Entity<Feedback>().Ignore(x => x.BranchId);
                builder.Entity<AuditEntry>().Ignore(x => x.BranchId);
            }
            else
            {
                builder.Entity<Customer>(entity =>
                {
                    entity.Ignore(x => x.FullName);
                    entity.Property(x => x.FirstName).HasMaxLength(100).IsRequired();
                    entity.Property(x => x.LastName).HasMaxLength(100).IsRequired();
                    entity.HasIndex(x => new { x.LastName, x.FirstName });
                    entity.HasIndex(x => x.BranchId);
                });
                builder.Entity<TenantStaff>().Ignore(x => x.DisplayName);
                builder.Entity<Inquiry>().HasIndex(x => x.BranchId);
                builder.Entity<Complaint>().HasIndex(x => x.BranchId);
                builder.Entity<Feedback>().HasIndex(x => x.BranchId);
                builder.Entity<AuditEntry>().HasIndex(x => x.BranchId);
            }
            builder.Entity<Appointment>().HasIndex(x => x.BranchId);

            builder.Entity<JobTask>(entity =>
            {
                entity.Ignore(x => x.ServiceCatalog);
                entity.Property(x => x.AgreedPrice).HasPrecision(18, 2);
                entity.Property(x => x.ServiceNameSnapshot).HasMaxLength(200);
            });

            builder.Entity<BusinessAction>(entity =>
            {
                entity.HasKey(x => x.ActionId);
                entity.Property(x => x.ActionId).ValueGeneratedOnAdd().UseIdentityColumn();
                entity.Property(x => x.SourceFinding).HasMaxLength(150).IsRequired();
                entity.Property(x => x.SystemAction).HasMaxLength(150).IsRequired();
                entity.Property(x => x.TargetGroup).HasMaxLength(200);
                entity.Property(x => x.Reason).HasMaxLength(1000).IsRequired();
                entity.Property(x => x.ResponsibleStaff).HasMaxLength(150);
                entity.Property(x => x.Status).HasMaxLength(30).IsRequired().HasDefaultValue("Planned");
                entity.Property(x => x.ActualOutcome).HasMaxLength(1000);
                entity.Property(x => x.CreatedBy).HasMaxLength(150);
                entity.Property(x => x.ReviewedBy).HasMaxLength(150);
                entity.Property(x => x.ReviewNotes).HasMaxLength(500);
                entity.HasIndex(x => x.CreatedAtUtc);
                entity.HasIndex(x => x.Status);
            });

            builder.Entity<RetentionOutreach>(entity =>
            {
                entity.HasKey(x => x.OutreachId);
                entity.Property(x => x.OutreachId).ValueGeneratedOnAdd().UseIdentityColumn();
                entity.Property(x => x.Segment).HasMaxLength(60).IsRequired();
                entity.Property(x => x.Channel).HasMaxLength(40).IsRequired();
                entity.Property(x => x.Problem).HasMaxLength(500).IsRequired().HasDefaultValue("");
                entity.Property(x => x.OfferOrNote).HasMaxLength(500);
                entity.Property(x => x.Reason).HasMaxLength(500).IsRequired();
                entity.Property(x => x.Solution).HasMaxLength(500).IsRequired().HasDefaultValue("");
                entity.Property(x => x.Outcome).HasMaxLength(40).IsRequired().HasDefaultValue("Pending");
                entity.Property(x => x.LinkedPromotionCode).HasMaxLength(40);
                entity.Property(x => x.ResponsibleStaff).HasMaxLength(150);
                entity.Property(x => x.CreatedBy).HasMaxLength(150);
                entity.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne<PromotionCampaign>().WithMany().HasForeignKey(x => x.PromotionCampaignId).OnDelete(DeleteBehavior.Restrict);
                entity.HasIndex(x => x.CustomerId);
                entity.HasIndex(x => x.PromotionCampaignId);
                entity.HasIndex(x => x.CreatedAtUtc);
                entity.HasIndex(x => x.BranchId);
            });

            builder.Entity<PromotionCampaign>(entity =>
            {
                entity.HasKey(x => x.PromotionCampaignId);
                entity.Property(x => x.PromotionCampaignId).ValueGeneratedOnAdd().UseIdentityColumn();
                entity.Property(x => x.Code).HasMaxLength(40).IsRequired();
                entity.Property(x => x.Name).HasMaxLength(150).IsRequired();
                entity.Property(x => x.DiscountType).HasMaxLength(20).IsRequired().HasDefaultValue("Percent");
                entity.Property(x => x.DiscountValue).HasPrecision(18, 2);
                entity.Property(x => x.Scope).HasMaxLength(40).IsRequired().HasDefaultValue("All");
                entity.Property(x => x.TargetReason).HasMaxLength(500);
                entity.Property(x => x.CreatedBy).HasMaxLength(150);
                entity.HasIndex(x => x.Code).IsUnique();
                entity.HasIndex(x => x.BranchId);
            });

            builder.Entity<LoyaltyAccount>(entity =>
            {
                entity.HasKey(x => x.LoyaltyAccountId);
                entity.Property(x => x.LoyaltyAccountId).ValueGeneratedOnAdd().UseIdentityColumn();
                entity.Property(x => x.Tier).HasMaxLength(30).IsRequired().HasDefaultValue("Bronze");
                entity.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
                entity.HasIndex(x => x.CustomerId).IsUnique();
            });

            builder.Entity<LoyaltyTransaction>(entity =>
            {
                entity.HasKey(x => x.LoyaltyTransactionId);
                entity.Property(x => x.LoyaltyTransactionId).ValueGeneratedOnAdd().UseIdentityColumn();
                entity.Property(x => x.TransactionType).HasMaxLength(30).IsRequired();
                entity.Property(x => x.Reason).HasMaxLength(500).IsRequired();
                entity.Property(x => x.CreatedBy).HasMaxLength(150);
                entity.HasOne(x => x.LoyaltyAccount).WithMany().HasForeignKey(x => x.LoyaltyAccountId).OnDelete(DeleteBehavior.Cascade);
                entity.HasOne<JobOrder>().WithMany().HasForeignKey(x => x.JobOrderId).OnDelete(DeleteBehavior.Restrict);
                entity.HasIndex(x => x.LoyaltyAccountId);
                entity.HasIndex(x => x.CreatedAtUtc);
                entity.HasIndex(x => x.BranchId);
            });

            builder.Entity<PromotionRedemption>(entity =>
            {
                entity.HasKey(x => x.RedemptionId);
                entity.Property(x => x.RedemptionId).ValueGeneratedOnAdd().UseIdentityColumn();
                entity.Property(x => x.DiscountAmount).HasPrecision(18, 2);
                entity.Property(x => x.AppliedBy).HasMaxLength(150);
                entity.HasOne(x => x.PromotionCampaign).WithMany().HasForeignKey(x => x.PromotionCampaignId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne<JobOrder>().WithMany().HasForeignKey(x => x.JobOrderId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
                entity.HasIndex(x => x.JobOrderId);
                entity.HasIndex(x => x.PromotionCampaignId);
                entity.HasIndex(x => x.BranchId);
            });

            builder.Entity<InsuranceClaim>(entity =>
            {
                entity.HasKey(x => x.ClaimId);
                entity.Property(x => x.ClaimId).ValueGeneratedOnAdd().UseIdentityColumn();
                entity.Property(x => x.ClaimReference).HasMaxLength(64).IsRequired();
                entity.Property(x => x.ProviderName).HasMaxLength(150).IsRequired();
                entity.Property(x => x.Status).HasMaxLength(30).IsRequired().HasDefaultValue("Pending");
                entity.Property(x => x.RequestedCoverage).HasPrecision(18, 2);
                entity.Property(x => x.ApprovedCoverage).HasPrecision(18, 2);
                entity.Property(x => x.CustomerResponsibility).HasPrecision(18, 2);
                entity.Property(x => x.InsurerResponsibility).HasPrecision(18, 2);
                entity.Property(x => x.Notes).HasMaxLength(1000);
                entity.Property(x => x.CreatedBy).HasMaxLength(150);
                entity.Property(x => x.ReviewedBy).HasMaxLength(150);
                entity.HasOne<JobOrder>().WithMany().HasForeignKey(x => x.JobOrderId).OnDelete(DeleteBehavior.Restrict);
                entity.HasIndex(x => x.ClaimReference).IsUnique();
                entity.HasIndex(x => x.JobOrderId);
                entity.HasIndex(x => x.BranchId);
            });

            builder.Entity<TermsPolicy>(entity =>
            {
                entity.HasKey(x => x.TermsPolicyId);
                entity.Property(x => x.TermsPolicyId).ValueGeneratedOnAdd().UseIdentityColumn();
                entity.Property(x => x.Version).HasMaxLength(40).IsRequired();
                entity.Property(x => x.Title).HasMaxLength(200).IsRequired();
                entity.Property(x => x.PublishedBy).HasMaxLength(150);
                entity.HasIndex(x => x.Version).IsUnique();
            });

            builder.Entity<TermsClause>(entity =>
            {
                entity.HasKey(x => x.ClauseId);
                entity.Property(x => x.ClauseId).ValueGeneratedOnAdd().UseIdentityColumn();
                entity.Property(x => x.ClauseText).HasMaxLength(1000).IsRequired();
                entity.HasOne(x => x.TermsPolicy).WithMany(p => p.Clauses).HasForeignKey(x => x.TermsPolicyId).OnDelete(DeleteBehavior.Cascade);
                entity.HasIndex(x => new { x.TermsPolicyId, x.SortOrder });
            });

            builder.Entity<JobOrderTermsAcceptance>(entity =>
            {
                entity.HasKey(x => x.AcceptanceId);
                entity.Property(x => x.AcceptanceId).ValueGeneratedOnAdd().UseIdentityColumn();
                entity.Property(x => x.AcceptedByName).HasMaxLength(150);
                entity.Property(x => x.Channel).HasMaxLength(60);
                entity.Property(x => x.Notes).HasMaxLength(500);
                entity.Property(x => x.RecordedBy).HasMaxLength(150);
                entity.HasOne<JobOrder>().WithMany().HasForeignKey(x => x.JobOrderId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(x => x.TermsPolicy).WithMany().HasForeignKey(x => x.TermsPolicyId).OnDelete(DeleteBehavior.Restrict);
                entity.HasIndex(x => x.JobOrderId);
            });
        }
        else
        {
            builder.Entity<TenantBranch>(entity =>
            {
                entity.Ignore(x => x.ManagerUserId);
            });

            builder.Entity<JobOrder>(entity =>
            {
                entity.Ignore(x => x.Vehicle);
                entity.Ignore(x => x.ApprovedEstimate);
                entity.Ignore(x => x.VehicleId);
                entity.Ignore(x => x.ApprovedEstimateId);
                entity.Ignore(x => x.BranchId);
                entity.Ignore(x => x.CancelledAtUtc);
                entity.Ignore(x => x.CancellationReason);
                entity.Ignore(x => x.CancelledBy);
            });

            builder.Entity<Payment>(entity =>
            {
                entity.Ignore(x => x.BranchId);
                entity.Ignore(x => x.PaymentPurpose);
                entity.Ignore(x => x.PayerType);
            });

            builder.Entity<JobTask>(entity =>
            {
                entity.Ignore(x => x.ServiceCatalog);
                entity.Ignore(x => x.AgreedPrice);
                entity.Ignore(x => x.ServiceNameSnapshot);
                entity.Ignore(x => x.CategorySnapshot);
                entity.Ignore(x => x.StageOrder);
            });

            builder.Entity<ServiceOffering>(entity =>
            {
                entity.Ignore(x => x.Category);
                entity.Ignore(x => x.StandardHours);
            });

            builder.Entity<Customer>(entity =>
            {
                entity.Ignore(x => x.BranchId);
                if (UseLegacyCatalogTables)
                {
                    entity.Ignore(x => x.FirstName);
                    entity.Ignore(x => x.LastName);
                }
                else
                {
                    entity.Ignore(x => x.FullName);
                    entity.Property(x => x.FirstName).HasMaxLength(100).IsRequired();
                    entity.Property(x => x.LastName).HasMaxLength(100).IsRequired();
                }
            });
            if (!UseLegacyCatalogTables)
                builder.Entity<TenantStaff>().Ignore(x => x.DisplayName);
            builder.Entity<Inquiry>().Ignore(x => x.BranchId);
            builder.Entity<Complaint>().Ignore(x => x.BranchId);
            builder.Entity<Feedback>().Ignore(x => x.BranchId);
            builder.Entity<AuditEntry>().Ignore(x => x.BranchId);

            builder.Ignore<Vehicle>();
            builder.Ignore<Estimate>();
            builder.Ignore<EstimateLine>();
            builder.Ignore<JobCancellationRequest>();
            builder.Ignore<Refund>();
            builder.Ignore<BusinessAction>();
            builder.Ignore<RetentionOutreach>();
            builder.Ignore<PromotionCampaign>();
            if (UseLegacyCatalogTables)
                builder.Ignore<Appointment>();
            builder.Ignore<LoyaltyAccount>();
            builder.Ignore<LoyaltyTransaction>();
            builder.Ignore<PromotionRedemption>();
            builder.Ignore<InsuranceClaim>();
            builder.Ignore<TermsPolicy>();
            builder.Ignore<TermsClause>();
            builder.Ignore<JobOrderTermsAcceptance>();
        }

        builder.Entity<Inquiry>(entity =>
        {
            entity.HasOne(x => x.Vehicle).WithMany().HasForeignKey(x => x.VehicleId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Vehicle>(entity =>
        {
            entity.HasKey(x => x.VehicleId);
            entity.Property(x => x.VehicleId).ValueGeneratedOnAdd().UseIdentityColumn();
            entity.Property(x => x.PlateNumber).HasMaxLength(50);
            entity.Property(x => x.Make).HasMaxLength(100).IsRequired();
            entity.Property(x => x.Model).HasMaxLength(100).IsRequired();
            entity.Property(x => x.Color).HasMaxLength(50);
            entity.Property(x => x.Vin).HasMaxLength(50);
            entity.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.PlateNumber);
            entity.HasIndex(x => x.CustomerId);
        });

        builder.Entity<Estimate>(entity =>
        {
            entity.HasKey(x => x.EstimateId);
            entity.Property(x => x.EstimateId).ValueGeneratedOnAdd().UseIdentityColumn();
            entity.Property(x => x.EstimateNumber).HasMaxLength(50).IsRequired();
            entity.Property(x => x.Status).HasMaxLength(30).IsRequired().HasDefaultValue("Draft");
            entity.Property(x => x.TotalAmount).HasPrecision(18, 2);
            entity.Property(x => x.Notes).HasMaxLength(1000);
            entity.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Vehicle).WithMany().HasForeignKey(x => x.VehicleId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.EstimateNumber).IsUnique();
            if (IsLegacyPrototypeTenantA || UseLegacyCatalogTables)
            {
                entity.Ignore(x => x.BranchId);
            }
            else
            {
                entity.HasIndex(x => x.BranchId);
            }
            if (IsLegacyPrototypeTenantA)
            {
                entity.Ignore(x => x.InquiryId);
            }
            else
            {
                entity.HasIndex(x => x.InquiryId);
            }
        });

        builder.Entity<EstimateLine>(entity =>
        {
            entity.HasKey(x => x.EstimateLineId);
            entity.Property(x => x.EstimateLineId).ValueGeneratedOnAdd().UseIdentityColumn();
            entity.Property(x => x.Description).HasMaxLength(250).IsRequired();
            entity.Property(x => x.Quantity).HasPrecision(18, 2);
            entity.Property(x => x.UnitPrice).HasPrecision(18, 2);
            entity.Property(x => x.LineTotal).HasPrecision(18, 2);
            entity.Ignore(x => x.ServiceCatalog);
            entity.HasOne(x => x.Estimate).WithMany(e => e.Lines).HasForeignKey(x => x.EstimateId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<JobCancellationRequest>(entity =>
        {
            entity.HasKey(x => x.RequestId);
            entity.Property(x => x.RequestId).ValueGeneratedOnAdd().UseIdentityColumn();
            entity.Property(x => x.ReasonCategory).HasMaxLength(100).IsRequired();
            entity.Property(x => x.ReasonExplanation).HasMaxLength(2000);
            entity.Property(x => x.Status).HasMaxLength(50).IsRequired().HasDefaultValue("Pending Review");
            entity.Property(x => x.RequestedBy).HasMaxLength(150).IsRequired();
            entity.Property(x => x.TotalPaidAtRequest).HasPrecision(18, 2);
            entity.Property(x => x.IncurredCharges).HasPrecision(18, 2);
            entity.Property(x => x.ProposedRefund).HasPrecision(18, 2);
            entity.Property(x => x.ApprovedRefund).HasPrecision(18, 2);
            entity.Property(x => x.ReviewJustification).HasMaxLength(2000);
            entity.Property(x => x.ReviewedBy).HasMaxLength(150);
            entity.HasOne(x => x.JobOrder).WithMany().HasForeignKey(x => x.JobOrderId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.JobOrderId);
            entity.HasIndex(x => x.Status);
            if (IsLegacyPrototypeTenantA || UseLegacyCatalogTables)
                entity.Ignore(x => x.BranchId);
            else
                entity.HasIndex(x => x.BranchId);
        });

        builder.Entity<Refund>(entity =>
        {
            entity.HasKey(x => x.RefundId);
            entity.Property(x => x.RefundId).ValueGeneratedOnAdd().UseIdentityColumn();
            entity.Property(x => x.Amount).HasPrecision(18, 2);
            entity.Property(x => x.RefundMethod).HasMaxLength(50).IsRequired();
            entity.Property(x => x.RecipientName).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Reason).HasMaxLength(1000).IsRequired();
            entity.Property(x => x.AuthorizedBy).HasMaxLength(150).IsRequired();
            entity.HasIndex(x => x.SubmissionId).IsUnique();
            entity.HasOne(x => x.JobOrder).WithMany().HasForeignKey(x => x.JobOrderId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Payment).WithMany().HasForeignKey(x => x.PaymentId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.CancellationRequest).WithMany(x => x.Refunds).HasForeignKey(x => x.CancellationRequestId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.JobOrderId);
            if (IsLegacyPrototypeTenantA || UseLegacyCatalogTables)
                entity.Ignore(x => x.BranchId);
            else
                entity.HasIndex(x => x.BranchId);
        });

        builder.Entity<TaskWork>().HasKey(x => x.JobTaskId);
        builder.Entity<TaskWork>().HasOne(x => x.Task).WithOne().HasForeignKey<TaskWork>(x => x.JobTaskId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<TaskWork>().Property(x => x.ReferencePriceAtApproval).HasPrecision(18, 2);
        builder.Entity<TaskReview>().HasOne<JobTask>().WithMany().HasForeignKey(x => x.JobTaskId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<TenantStaff>(e =>
        {
            e.HasKey(x => x.UserId);
            e.Property(x => x.Role).HasMaxLength(50).HasDefaultValue("");
            e.Property(x => x.IsActive).HasDefaultValue(true);
            e.Property(x => x.HasLoginAccount).HasDefaultValue(true);
            e.Property(x => x.PinHash).HasMaxLength(250);
            if (UseLegacyCatalogTables) e.ToTable("TenantStaff");
        });
        builder.Entity<TaskAssignment>().HasKey(x => x.JobTaskId);
        builder.Entity<TaskAssignment>().HasOne(x => x.Task).WithMany().HasForeignKey(x => x.JobTaskId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<TaskAssignment>().HasOne<TenantStaff>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<AssignmentHistory>().HasOne<JobTask>().WithMany().HasForeignKey(x => x.JobTaskId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ServiceOffering>(e =>
        {
            if (UseLegacyCatalogTables) e.ToTable("TenantServices");
            e.Property(x => x.Price).HasPrecision(18, 2);
            e.HasIndex(x => x.Name).IsUnique();
        });
        builder.Entity<TenantDatabaseIdentity>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.TenantId).HasMaxLength(50);
            e.ToTable("TenantDatabaseIdentity", t => t.HasCheckConstraint("CK_TenantIdentity_Singleton", "[Id] = 1"));
        });
    }
}

public class TenantCrmModelCacheKeyFactory : Microsoft.EntityFrameworkCore.Infrastructure.ModelCacheKeyFactory
{
    public TenantCrmModelCacheKeyFactory(Microsoft.EntityFrameworkCore.Infrastructure.ModelCacheKeyFactoryDependencies dependencies)
        : base(dependencies)
    {
    }

    public override object Create(DbContext context, bool designTime)
    {
        if (context is TenantCrmDbContext tenant)
        {
            return (context.GetType(), tenant.IsLegacyPrototypeTenantA, tenant.UseLegacyCatalogTables, designTime);
        }
        return base.Create(context, designTime);
    }
}

public sealed class LegacyCatalogTablesOptionsExtension : Microsoft.EntityFrameworkCore.Infrastructure.IDbContextOptionsExtension
{
    public Microsoft.EntityFrameworkCore.Infrastructure.DbContextOptionsExtensionInfo Info => new ExtensionInfo(this);

    public void ApplyServices(Microsoft.Extensions.DependencyInjection.IServiceCollection services) { }

    public void Validate(Microsoft.EntityFrameworkCore.Infrastructure.IDbContextOptions options) { }

    private sealed class ExtensionInfo(Microsoft.EntityFrameworkCore.Infrastructure.IDbContextOptionsExtension extension)
        : Microsoft.EntityFrameworkCore.Infrastructure.DbContextOptionsExtensionInfo(extension)
    {
        public override bool IsDatabaseProvider => false;
        public override string LogFragment => "UseLegacyCatalogTables ";
        public override int GetServiceProviderHashCode() => 0;
        public override bool ShouldUseSameServiceProvider(Microsoft.EntityFrameworkCore.Infrastructure.DbContextOptionsExtensionInfo other)
            => other is ExtensionInfo;
        public override void PopulateDebugInfo(IDictionary<string, string> debugInfo)
            => debugInfo["RevCare:UseLegacyCatalogTables"] = "1";
    }
}

public static class TenantCrmDbContextOptionsExtensions
{
    public static DbContextOptionsBuilder<TenantCrmDbContext> UseLegacyCatalogTables(
        this DbContextOptionsBuilder<TenantCrmDbContext> builder)
    {
        ((Microsoft.EntityFrameworkCore.Infrastructure.IDbContextOptionsBuilderInfrastructure)builder)
            .AddOrUpdateExtension(new LegacyCatalogTablesOptionsExtension());
        return builder;
    }

    public static async Task<bool> ShouldUseLegacyCatalogBridgeAsync(string connectionString, bool allowMissingDatabase = false, CancellationToken ct = default)
    {
        try
        {
            await using var conn = new Microsoft.Data.SqlClient.SqlConnection(connectionString);
            await conn.OpenAsync(ct);
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT CASE WHEN OBJECT_ID('dbo.TenantStaff','U') IS NOT NULL AND OBJECT_ID('dbo.TenantServices','U') IS NOT NULL THEN 1 ELSE 0 END";
            return Convert.ToInt32(await cmd.ExecuteScalarAsync(ct)) == 1;
        }
        catch (Microsoft.Data.SqlClient.SqlException) when (allowMissingDatabase)
        {
            return false;
        }
    }
}
public sealed class TenantDatabaseIdentity
{
    public int Id { get; set; } = 1;
    public string TenantId { get; set; } = "tenant-a";
}
