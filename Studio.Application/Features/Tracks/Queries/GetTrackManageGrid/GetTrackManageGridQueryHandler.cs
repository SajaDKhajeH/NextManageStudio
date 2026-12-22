using Studio.Application.Common.Interfaces;
using Studio.Shared.Dtos;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Tracks.Queries.GetTrackManageGrid;

/// <summary>
/// ManageTracking list: filters, count and paging run in SQL on a no-tracking projection; the "last follow-up" is the
/// case's newest detail (one correlated subquery, no per-row queries).
/// </summary>
public class GetTrackManageGridQueryHandler(IStudioUnitOfWork uow, ICurrentUserService currentUser,
    CustomerProfile.ICustomerProfileAccess profileAccess)
    : IRequestHandler<GetTrackManageGridQuery, Result<PaginatedResultDto<TrackManageRowDto>>>
{
    public async Task<Result<PaginatedResultDto<TrackManageRowDto>>> Handle(GetTrackManageGridQuery request, CancellationToken ct)
    {
        var tracks = uow.Tracks.AsNoTracking();

        if (request.FamilyId is > 0) tracks = tracks.Where(x => x.FamilyId == request.FamilyId);
        if (request.TypeId is > 0) tracks = tracks.Where(x => x.TypeId == request.TypeId);
        if (request.CreatorId is > 0) tracks = tracks.Where(x => x.CreatedById == request.CreatorId);
        if (request.FailureReasonId is > 0) tracks = tracks.Where(x => x.CloseReasonId == request.FailureReasonId);
        if (request.PendingOnly) tracks = tracks.Where(x => !x.IsCaseClosed);

        var rows = tracks.Select(t => new
        {
            t.Id,
            t.FamilyId,
            FamilyTitle = t.Family.Title,
            t.TypeId,
            TypeTitle = t.Type.Title,
            t.IsCaseClosed,
            t.CloseSuccess,
            t.CloseReasonId,
            CloseReasonTitle = t.CloseReason.Title,
            t.CreationTime,
            t.CreatedById,
            CauserFirstName = t.CreatedBy.FirstName,
            CauserLastName = t.CreatedBy.LastName,
            Last = t.Details
                .OrderByDescending(d => d.Id)
                .Select(d => new
                {
                    d.CreatedById,
                    d.Date,
                    d.Time,
                    d.Desc,
                    d.NextDate,
                    d.NextTime,
                    d.NextMiladiDate,
                    CreatedByFirstName = d.CreatedBy.FirstName,
                    CreatedByLastName = d.CreatedBy.LastName
                })
                .FirstOrDefault()
        });

        if (!string.IsNullOrWhiteSpace(request.NextFrom))
        {
            var from = request.NextFrom.ToMiladi().Date;
            rows = rows.Where(x => x.Last != null && x.Last.NextMiladiDate >= from);
        }
        if (!string.IsNullOrWhiteSpace(request.NextTo))
        {
            var toExclusive = request.NextTo.ToMiladi().Date.AddDays(1);
            rows = rows.Where(x => x.Last != null && x.Last.NextMiladiDate < toExclusive);
        }
        if (!string.IsNullOrWhiteSpace(request.SearchText))
        {
            var search = request.SearchText.Trim();
            rows = rows.Where(x =>
                x.FamilyTitle.Contains(search) ||
                x.TypeTitle.Contains(search) ||
                x.Id.ToString().Contains(search) ||
                (x.Last != null && x.Last.Desc.Contains(search)));
        }

        var totalCount = await rows.CountAsync(ct);

        var pageRows = await rows
            .OrderByDescending(x => x.Id)
            .Skip(request.PageIndex * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync(ct);

        var canDelete = currentUser.IsStaffTeam;
        var canViewProfile = await profileAccess.CanViewAsync(ct);

        return Result<PaginatedResultDto<TrackManageRowDto>>.Ok(new PaginatedResultDto<TrackManageRowDto>
        {
            Items = pageRows.Select(x => new TrackManageRowDto
            {
                TrackId = x.Id,
                FamilyId = x.FamilyId,
                FamilyTitle = x.FamilyTitle ?? "",
                CanViewCustomerProfile = canViewProfile,
                TypeId = x.TypeId,
                TypeTitle = x.TypeTitle ?? "",
                IsCaseClosed = x.IsCaseClosed,
                Success = x.IsCaseClosed ? x.CloseSuccess : null,
                FailureReasonId = x.CloseReasonId,
                FailureReasonTitle = x.CloseReasonTitle,
                LastTrackDate = x.Last?.Date,
                LastTrackTime = x.Last?.Time,
                LastTrackById = x.Last?.CreatedById,
                LastTrackByName = x.Last == null ? null : FullName(x.Last.CreatedByFirstName, x.Last.CreatedByLastName),
                LastTrackDesc = x.Last?.Desc,
                NextDate = x.Last?.NextDate,
                NextTime = x.Last?.NextTime,
                CauserId = x.CreatedById,
                CauserName = FullName(x.CauserFirstName, x.CauserLastName),
                CreationTime = $"{x.CreationTime.ToShamsi()} - {x.CreationTime:HH:mm}",
                CanDelete = canDelete
            }).ToList(),
            PageIndex = request.PageIndex,
            PageSize = request.PageSize,
            TotalCount = totalCount
        });
    }

    private static string FullName(string first, string last)
        => string.IsNullOrWhiteSpace(first) && string.IsNullOrWhiteSpace(last) ? null : $"{first} {last}".Trim();
}
