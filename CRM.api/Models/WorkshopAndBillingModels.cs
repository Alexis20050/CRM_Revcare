#nullable enable
namespace CRM.api;

public sealed record EstimateCreate(int CustomerId, int? VehicleId, string? Notes, List<EstimateLineCreate>? Lines, int? InquiryId = null, int? BranchId = null);
public sealed record EstimateLineCreate(int? ServiceCatalogId, string Description, decimal Quantity, decimal UnitPrice);
public sealed record TermsAcceptanceRequest(string? TermsVersion, bool? CustomerAcknowledged = null, string? Notes = null, string? CustomerName = null, string? AcceptanceMethod = null);

public sealed record ManagedTermsRecord(
    string Version,
    string Title,
    List<string> Terms,
    DateTime EffectiveDateUtc,
    bool IsActive,
    string CreatedBy,
    DateTime CreatedAtUtc
);

public sealed record TermsPublishRequest(
    string Version,
    string Title,
    List<string> Terms,
    DateTime? EffectiveDateUtc,
    bool MakeActive = true
);

public sealed record JobCancelApiRequest(string? ReasonCategory, string? Explanation, decimal IncurredCharges = 0m, decimal ProposedRefund = 0m);
public sealed record CancellationDecisionRequest(string? Action, string? Justification, decimal? ApprovedRefundAmount = null);
public sealed record RefundApiRequest(int? CancellationRequestId, int? PaymentId, decimal Amount, string? RefundMethod, string? RecipientName, string? Reason, Guid? SubmissionId = null);
public sealed record JobArchiveApiRequest(string? Reason);

public sealed record JobOrderWrite(int CustomerId, string VehicleDetails, decimal? TotalEstimatedCost,
    DateTime StartedAt, string Status, string InquiryNotes, string[] Services, byte[] RowVersion, int? BranchId = null, int? VehicleId = null);
public sealed record TaskWrite(string Status, string Remarks, byte[] RowVersion, string? Pin = null);
public sealed record PaymentWrite(int JobOrderId, decimal AmountPaid, string PaymentType, string PaymentMethod, bool AllowCustomerCredit, Guid SubmissionId, int? BranchId = null);
public sealed record PaymentCorrection(decimal AmountPaid, string PaymentType, string PaymentMethod, bool AllowCustomerCredit, byte[] RowVersion);
public sealed record VoidPayment(string Reason, byte[] RowVersion, string? IncidentCategory = null, string? PaidByName = null, string? EvidenceReference = null);

public sealed record JobStatusChange(string Status, byte[] RowVersion);
public sealed record AssignJob(string UserId, string Reason, byte[] RowVersion, bool OverwriteSplitAssignments = true);
public sealed record AssignTask(string UserId, string Reason, byte[] RowVersion);
public sealed record SplitTaskAssignmentItem(int JobTaskId, string UserId);
public sealed record SplitAssignJob(string? JobLeadUserId, string Reason, byte[] RowVersion, List<SplitTaskAssignmentItem> Tasks);
public sealed record ServiceWrite(string Name, decimal Price, bool IsActive, byte[] RowVersion);
public sealed record ReviewRequest(string? Result, string? Notes, byte[] RowVersion);

public sealed record CreateStaff(string? Username, string? Password, string DisplayName, string Role, bool AllowOwnerGrant = false, bool CreateLoginAccount = true, string? Pin = null, string? BranchCode = null, string? FirstName = null, string? LastName = null);
public sealed record UpdateStaff(string DisplayName, string Role, bool IsActive, byte[] RowVersion, bool AllowOwnerGrant = false, string? Pin = null, bool ClearPin = false, string? BranchCode = null, string? FirstName = null, string? LastName = null);
public sealed record PromoteOwnerRequest(string Reason, byte[] RowVersion);
public sealed record ResetPasswordRequest(string NewPassword, byte[]? RowVersion = null);
