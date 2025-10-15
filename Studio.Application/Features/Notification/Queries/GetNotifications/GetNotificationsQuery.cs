using Studio.Shared.Dtos;
using Studio.Shared.Requests;

namespace Studio.Application.Features.Notification.Queries.GetNotifications;

public class GetNotificationsQuery : PaginatedRequestBase, IRequest<PaginatedResultDto<GetNotificationsDto>>
{
    public string FromDate { get; set; }
    public string ToDate { get; set; }
    public long? ProjectId { get; set; }
}
