namespace crm.domain.entities;

/// <summary>
/// Shared soft-archival contract for operational records that must never be hard-deleted.
/// </summary>
public interface ISoftArchivable
{
    bool IsArchived { get; set; }
    DateTime? ArchivedAtUtc { get; set; }
    string? ArchivedBy { get; set; }
    string? ArchiveReason { get; set; }
}
