#nullable enable
namespace CRM.api;

public sealed record CreateBusinessActionRequest(
    string SourceFinding,
    string SystemAction,
    string? TargetGroup,
    string Reason,
    string? ResponsibleStaff = null,
    string? Status = "Planned",
    string? ActualOutcome = null,
    int? CustomerId = null
);

public sealed record UpdateBusinessActionStatusRequest(
    string Status,
    string? ActualOutcome,
    byte[]? RowVersion = null
);

public sealed record ReviewBusinessActionRequest(
    bool Approve,
    string? Notes = null,
    byte[]? RowVersion = null
);

public sealed record CreateRetentionOutreachRequest(
    int CustomerId,
    string Segment,
    string Channel,
    string? OfferOrNote,
    string Reason,
    string? Outcome = "Pending",
    string? LinkedPromotionCode = null,
    int? LinkedBusinessActionId = null,
    string? ResponsibleStaff = null,
    string? Problem = null,
    string? Solution = null,
    int? BranchId = null
);

public sealed record UpdateRetentionOutreachRequest(
    string Outcome,
    string? Solution = null
);

public sealed record CreatePromotionRequest(
    string Code,
    string Name,
    string DiscountType,
    decimal DiscountValue,
    string? Scope = "All",
    string? TargetReason = null,
    DateTime? ValidFromUtc = null,
    DateTime? ValidToUtc = null,
    int? MaxUses = null,
    int? LinkedBusinessActionId = null,
    int? BranchId = null
);

public sealed record RejectPromotionRequest(string Reason);

public sealed record LoyaltyAdjustRequest(
    int CustomerId,
    int PointsDelta,
    string Reason
);

public sealed record LoyaltyRedeemRequest(
    int CustomerId,
    int PointsToRedeem,
    int? JobOrderId = null,
    string? Reason = null
);

public sealed record ApplyPromotionRequest(
    string Code,
    int JobOrderId
);

public sealed record BranchEmployeeAssignmentRequest(
    string UserId,
    string Action = "Assign",
    int? TargetBranchId = null
);
