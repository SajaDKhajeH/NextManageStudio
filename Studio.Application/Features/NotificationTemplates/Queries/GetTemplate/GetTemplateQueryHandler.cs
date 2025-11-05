namespace Studio.Application.Features.NotificationTemplates.Queries.GetTemplate;

public class GetTemplateQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetTemplateQuery, Result<GetTemplateDto>>
{
    public async Task<Result<GetTemplateDto>> Handle(GetTemplateQuery request, CancellationToken cancellationToken)
    {
        var notification = await uow.NotificationTemplates
            .Include(x => x.Users)
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == request.Id, cancellationToken);

        if (notification == null)
        {
            return Result<GetTemplateDto>.Failed("Notification with ID {request.Id} not found.");
        }

        List<string> canSetSendDaysToEvent =
        [
            Domain.Enums.NotificationTemplateKeys.ProjectBeneficiaryReminder
        ];
        canSetSendDaysToEvent.AddRange(Domain.Enums.NotificationTemplateKeys.Mahgard.All);

        string[] canSetSendHoursToEventKeys =
        [
            Domain.Enums.NotificationTemplateKeys.ScheduleReminder,
            Domain.Enums.NotificationTemplateKeys.InvoiceUrl,
        ];
        string[] sendBeforeEventKeys =
        [
            Domain.Enums.NotificationTemplateKeys.ScheduleReminder,
            Domain.Enums.NotificationTemplateKeys.ProjectBeneficiaryReminder
        ];

        string[] dontSendToParentsKeys =
        [
            Domain.Enums.NotificationTemplateKeys.ProjectBeneficiaryCreateProject,
            Domain.Enums.NotificationTemplateKeys.ProjectBeneficiaryReminder
        ];
        
        string[] hidePriorityKeys =
        [
            Domain.Enums.NotificationTemplateKeys.ProjectBeneficiaryCreateProject,
            Domain.Enums.NotificationTemplateKeys.ProjectBeneficiaryReminder
        ];

        var notif = new GetTemplateDto
        {
            Id = notification.Id,
            Title = notification.Title,
            TemplateText = notification.TemplateText,
            Keywords = notification.Keywords,
            DescForUser = notification.DescForUser,
            Priority = notification.Priority,
            SendToMother = notification.SendToMother,
            SendToFather = notification.SendToFather,
            SendDaysToEvent = notification.SendDaysToEvent,
            SendHoursToEvent = notification.SendHoursToEvent,
            CanSetSendDaysToEvent = canSetSendDaysToEvent.Contains(notification.Key),
            CanSetSendHoursToEvent = canSetSendHoursToEventKeys.Contains(notification.Key),
            SendBeforeEvent = sendBeforeEventKeys.Contains(notification.Key),
            Active = notification.Active,
            CanSendToParent = !dontSendToParentsKeys.Contains(notification.Key),
            HidePriority = hidePriorityKeys.Contains(notification.Key)
        };
        if (notification.Users != null)
        {
            notif.Users = notification.Users.Select(x => x.Id).ToArray();
        }

        return Result<GetTemplateDto>.Ok(notif);
    }
}