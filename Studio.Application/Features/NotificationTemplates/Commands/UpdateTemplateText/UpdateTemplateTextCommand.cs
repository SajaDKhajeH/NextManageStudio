namespace Studio.Application.Features.NotificationTemplates.Commands.UpdateTemplateText;

public sealed record UpdateTemplateTextCommand(long Id, string Text) : IRequest<Result>;