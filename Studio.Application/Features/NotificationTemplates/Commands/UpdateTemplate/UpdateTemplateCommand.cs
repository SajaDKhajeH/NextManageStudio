namespace Studio.Application.Features.NotificationTemplates.Commands.UpdateTemplate;

public record UpdateTemplateCommand(
Guid Id,
string Title,
string NotificationTemplate,
string Keywords,
int SendDaysToEvent,
bool SendToFather,
bool SendToMother,
bool Active,
Guid?[] Users
) : IRequest<Result<Guid>>;
