namespace Studio.Application.Features.NotificationTemplates.Commands.UpdateTemplate;

public record UpdateTemplateCommand(
long Id,
string Title,
string NotificationTemplate,
string Keywords,
int SendDaysToEvent,
bool SendToFather,
bool SendToMother,
bool Active,
long?[] Users
) : IRequest<Result<long>>;
