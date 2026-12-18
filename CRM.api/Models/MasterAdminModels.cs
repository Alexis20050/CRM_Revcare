#nullable enable
namespace CRM.api;

public sealed record RegisterTenantRequest(string TenantId, string DisplayName, string ConnectionKey);
public sealed record OnboardTenantRequest(
    string DisplayName,
    string PlanId,
    string BillingCycle,
    string OwnerFirstName,
    string OwnerLastName,
    string OwnerUsername,
    string OwnerPassword,
    string? TenantId = null,
    string? CompanyCode = null,
    string? ConnectionKey = null,
    string? DatabaseName = null,
    bool AutoProvisionDatabase = true,
    bool RecordInitialPayment = true);
public sealed record UpdateTenantStatusRequest(string? Status, bool? IsActive);
public sealed record ProvisionOwnerRequest(string Username, string Password, string? DisplayName = null, string? FirstName = null, string? LastName = null);
public sealed record UpdateModuleEntitlementRequest(bool IsEnabled, string Reason);
public sealed record ChangeSubscriptionRequest(string PlanId, string Reason);
public sealed record UpdatePlanPricingRequest(decimal MonthlyPrice, decimal? AnnualPrice, bool SyncActiveSubscribers, string Reason);
public sealed record RecordSubscriptionPaymentRequest(
    decimal AmountPaid,
    string? PlanId = null,
    string? BillingCycle = "Monthly",
    string? PaymentMethod = "Bank Transfer",
    string? ReferenceNo = null,
    string? Notes = null
);
public sealed record UpdateFeatureEntitlementRequest(bool IsEnabled, string Reason);
public sealed record SystemSettingWriteItem(string SettingKey, string? SettingValue, string? Description);
public sealed record UpdateSystemSettingsRequest(List<SystemSettingWriteItem> Settings);
public sealed record SavePlatformTermsRequest(string Version, string Title, List<string> Clauses, bool Activate = true);

public sealed record TenantTelemetrySummary(
    string TenantId,
    string DisplayName,
    string PlanId,
    string Status,
    bool IsActive,
    bool DbReachable,
    string DbDiagnostics,
    int EnabledModulesCount,
    int DisabledFeaturesCount,
    int ActiveStaffCount,
    int CustomerCount,
    int JobOrderCount,
    int CompletedJobCount,
    double CompletionRatePct,
    int InquiryCount,
    double ConversionRatePct,
    decimal NetCollections,
    decimal RefundsIssued,
    int FeedbackCount,
    double CsatPct,
    int OpenComplaints,
    int BiActionsCount,
    DateTime? LastActivityUtc);
