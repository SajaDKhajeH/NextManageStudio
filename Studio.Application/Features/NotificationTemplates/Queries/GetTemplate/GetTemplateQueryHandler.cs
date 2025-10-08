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
            CanSetSendDaysToEvent = Domain.Enums.NotificationTemplateKeys.Mahgard.All.Contains(notification.Key),
            Active = notification.Active
        };
        if (notification.Users != null)
        {
            notif.Users = notification.Users.Select(x => x.Id).ToArray();
        }
        return Result<GetTemplateDto>.Ok(notif);
    }
}
