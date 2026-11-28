using Studio.Shared.Dtos;

namespace Studio.Application.Features.Tracks.Queries.GetTrackManageGrid;

/// <summary>
/// Global tracking-case list of the ManageTracking page. Dates are Shamsi (<c>yyyy/MM/dd</c>) and filter the NEXT
/// follow-up date of the case's latest follow-up. <see cref="PageIndex"/> is 0-based like every <see cref="PaginatedResultDto{T}"/>.
/// </summary>
public class GetTrackManageGridQuery : IRequest<Result<PaginatedResultDto<TrackManageRowDto>>>
{
    public int PageIndex { get; set; }
    public int PageSize { get; set; } = 10;
    /// <summary>Matches customer title, follow-up type, case number or the latest follow-up description.</summary>
    public string SearchText { get; set; }
    public long? FamilyId { get; set; }
    public long? TypeId { get; set; }
    /// <summary>User who created the case.</summary>
    public long? CreatorId { get; set; }
    public long? FailureReasonId { get; set; }
    /// <summary>Only cases that are still open.</summary>
    public bool PendingOnly { get; set; }
    public string NextFrom { get; set; }
    public string NextTo { get; set; }
}
