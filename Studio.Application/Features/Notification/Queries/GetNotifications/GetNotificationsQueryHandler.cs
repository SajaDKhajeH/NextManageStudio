using Studio.Application.Common.Interfaces;
using Studio.Shared.Dtos;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Notification.Queries.GetNotifications;

public class GetNotificationsQueryHandler(
    IStudioUnitOfWork uow,
    ICurrentTenantService currentTenantService
) : IRequestHandler<GetNotificationsQuery, PaginatedResultDto<GetNotificationsDto>>
{
    public async Task<PaginatedResultDto<GetNotificationsDto>> Handle(GetNotificationsQuery request, CancellationToken ct)
    {
        var tenantId = currentTenantService.CurrentTenant.TenantId;

        var notifQuery = uow.Notifications
            .IgnoreQueryFilters()
            .Where(x => x.TenantId == tenantId && x.Deleted == false)
            .AsQueryable();

        if (!string.IsNullOrEmpty(request.SearchText))
        {
            notifQuery = notifQuery.Where
                (x =>
                    x.Text.Contains(request.SearchText) ||
                    x.Person.FirstName.Contains(request.SearchText) ||
                    x.Person.LastName.Contains(request.SearchText) ||
                    x.Mobile.Contains(request.SearchText)
                );
        }

        if (request.ProjectId.HasValue)
        {
            notifQuery = notifQuery.Where(x => x.ProjectId == request.ProjectId);
        }

        var now = DateTime.UtcNow;

        var totalCount = await notifQuery.CountAsync();

        var notifications = await notifQuery
        .OrderByDescending(f => f.CreationTime)
        .Skip(request.PageIndex * request.PageSize)
        .Take(request.PageSize)
        .Select(x => new GetNotificationsDto
        {
            Id = x.Id,
            CreationDateTime = x.CreationTime.ToShamsiWithTime(),
            Mobile = x.Mobile,
            Text = x.Text,
            Creator = x.CreatedBy == null ? "سیستم" : $"{x.CreatedBy.FirstName} {x.CreatedBy.LastName}",
            SendDateTime = x.SendAt.ToShamsiWithTime(),
            Status = x.FailedTime != null ? -1 : x.SentTime == null ? (x.SendAt < now ? 1 : 2) : 3
        }).ToListAsync(ct);

        return new PaginatedResultDto<GetNotificationsDto>
        {
            Items = notifications,
            PageIndex = request.PageIndex,
            PageSize = request.PageSize,
            TotalCount = totalCount
        };
    }
}
