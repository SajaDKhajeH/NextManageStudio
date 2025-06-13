namespace Studio.Application.Features.NotificationTemplates.Commands.UpdateTemplate;

public record UpdateTemplateCommand(
int Id,
string Title,
string NotificationTemplate,
string Keywords,
int SendDaysToEvent,
bool SendToFather,
bool SendToMother,
bool Active
) : IRequest<Result<Guid>>;
