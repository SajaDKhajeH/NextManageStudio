using Studio.Domain.Repositories;
using Studio.Shared.Dtos;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Notification.Queries.GetNotifications;

public class GetNotificationsQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetNotificationsQuery, PaginatedResultDto<GetNotificationsDto>>
{
    public async Task<PaginatedResultDto<GetNotificationsDto>> Handle(GetNotificationsQuery request, CancellationToken ct)
    {
        var notifQuery = uow.Notifications.AsQueryable();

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
        .Join(uow.Users, n => n.CreatedById, u => u.Id, (n, u) => new { N = n, U = u })
        .Select(x => new GetNotificationsDto
        {
            Id = x.N.Id,
            CreationDateTime = x.N.CreationTime.ToShamsiWithTime(),
            Mobile = x.N.Mobile,
            //Title = $"{x.N.Person.FirstName} {x.N.Person.LastName}",
            Text = x.N.Text,
            Creator = $"{x.U.FirstName} {x.U.LastName}",
            SendDateTime = x.N.SendAt.ToShamsiWithTime(),
            Status = x.N.SentTime == null ? (x.N.SendAt < now ? 1 : 2) : 3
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
