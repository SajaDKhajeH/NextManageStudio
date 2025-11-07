using Studio.Shared.Dtos;
using Studio.Shared.Requests;

namespace Studio.Application.Features.Notification.Queries.GetNotifications;

public sealed class GetNotificationsQuery : PaginatedRequestBase, IRequest<PaginatedResultDto<GetNotificationsDto>>
{
    public string FromDate { get; set; }
    public string ToDate { get; set; }
    public bool IsFailed { get; set; }
    public long? FamilyId { get; set; }
    public long? CreatorId { get; set; }
    public long? ProjectId { get; set; }
}
