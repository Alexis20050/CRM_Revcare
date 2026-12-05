#nullable enable
namespace CRM.api;

public sealed record RegisterTenantRequest(string TenantId, string DisplayName, string ConnectionKey);
public sealed record UpdateTenantStatusRequest(string? Status, bool? IsActive);
public sealed record ProvisionOwnerRequest(string Username, string Password, string? DisplayName);
public sealed record UpdateModuleEntitlementRequest(bool IsEnabled, string Reason);
public sealed record ChangeSubscriptionRequest(string PlanId, string Reason);
public sealed record UpdateFeatureEntitlementRequest(bool IsEnabled, string Reason);
public sealed record SystemSettingWriteItem(string SettingKey, string? SettingValue, string? Description);
public sealed record UpdateSystemSettingsRequest(List<SystemSettingWriteItem> Settings);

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
