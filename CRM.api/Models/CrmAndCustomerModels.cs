#nullable enable
namespace CRM.api;

public sealed record CreateAppointmentRequest(
    int CustomerId,
    int VehicleId,
    int? InquiryId,
    string? ServiceSummary,
    DateTime ScheduledStartUtc,
    DateTime? ScheduledEndUtc,
    string? AssignedAdvisor,
    string? Notes,
    int? BranchId = null);

public sealed record UpdateAppointmentRequest(
    string? Status,
    DateTime? ScheduledStartUtc,
    DateTime? ScheduledEndUtc,
    string? ServiceSummary,
    string? AssignedAdvisor,
    string? Notes,
    int? BranchId = null);

public sealed record CustomerFollowUpRecord(
    Guid FollowUpId,
    int CustomerId,
    string CustomerName,
    string ContactNumber,
    int? VehicleId,
    int? JobOrderId,
    string Reason,
    DateTime ScheduledDate,
    string Status,
    string ResponsibleStaff,
    string? OutcomeNotes,
    DateTime? CompletedAtUtc,
    string RecordedBy,
    DateTime CreatedAtUtc,
    int? BranchId = null
);

public sealed record CreateFollowUpRequest(
    int CustomerId,
    int? VehicleId,
    int? JobOrderId,
    string Reason,
    DateTime? ScheduledDate,
    string? ResponsibleStaff,
    string? Notes
);

public sealed record UpdateFollowUpStatusRequest(
    string Status,
    string? OutcomeNotes
);

public sealed record InsuranceClaimRecord(
    string ClaimReference,
    string ProviderName,
    int JobOrderId,
    int CustomerId,
    int VehicleId,
    int? EstimateId,
    string Status,
    decimal RequestedCoverage,
    decimal ApprovedCoverage,
    decimal CustomerResponsibility,
    decimal InsurerResponsibility,
    decimal ActualReceivedPayments,
    string Notes,
    string? ApprovalReference,
    string? ReviewedBy,
    DateTime? ReviewedAtUtc,
    DateTime CreatedAtUtc
);

public sealed record InsuranceClaimView(
    string ClaimReference,
    string ProviderName,
    int JobOrderId,
    string JobReference,
    string JobStatus,
    decimal? TotalEstimatedCost,
    int CustomerId,
    string CustomerName,
    string CustomerContact,
    int VehicleId,
    string VehicleDisplay,
    int? EstimateId,
    string Status,
    string SettlementState,
    decimal RequestedCoverage,
    decimal ApprovedCoverage,
    decimal CustomerResponsibility,
    decimal InsurerResponsibility,
    decimal ActualReceivedPayments,
    decimal RemainingCoverage,
    string Notes,
    string? ApprovalReference,
    string? ReviewedBy,
    DateTime? ReviewedAtUtc,
    DateTime CreatedAtUtc
);

public sealed record InsuranceClaimCreateRequest(
    string ProviderName,
    string ClaimReference,
    int JobOrderId,
    decimal? RequestedCoverage,
    decimal? CustomerDeductible,
    string? Notes
);

public sealed record InsuranceApprovalRequest(
    decimal ApprovedCoverage,
    decimal CustomerResponsibility,
    string? ApprovalReference,
    string? Notes
);

public sealed record InsuranceDeclineRequest(
    string Reason
);

public sealed record InsurancePaymentRecordRequest(
    decimal AmountPaid,
    string? PaymentMethod,
    string? ReferenceNotes,
    Guid? SubmissionId = null
);
