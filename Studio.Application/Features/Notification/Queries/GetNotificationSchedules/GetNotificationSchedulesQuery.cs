using Studio.Shared.Dtos;
using Studio.Shared.Requests;

namespace Studio.Application.Features.Notification.Queries.GetNotificationSchedules;

public class GetNotificationSchedulesQuery: PaginatedRequestBase, IRequest<PaginatedResultDto<GetNotificationSchedulesDto>>
{
    public string FromDate { get; set; }
    public string ToDate { get; set; }
    public long? NotificationTemplateId { get; set; }
}