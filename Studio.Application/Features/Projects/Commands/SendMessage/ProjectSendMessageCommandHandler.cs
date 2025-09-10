using Studio.Application.Features.Families.Services;
using Studio.Application.Notifications.Placeholders;

namespace Studio.Application.Features.Projects.Commands.SendMessage;

public class ProjectSendMessageCommandHandler(
    IStudioUnitOfWork uow,
    ISendNotificationService sendNotificationService)
    : IRequestHandler<ProjectSendMessageCommand, Result<List<Result>>>
{
    public async Task<Result<List<Result>>> Handle(ProjectSendMessageCommand request, CancellationToken cancellationToken)
    {
        var projects = await uow.Projects
                .Where(x => request.ProjectIds.Contains(x.Id))
                .Select(x => new { x.FamilyId, x.StatusId })
                .ToListAsync(cancellationToken);

        if (projects.Count != request.ProjectIds.Count())
        {
            return Result<List<Result>>.Failed("درخواست نامعتبر است!");
        }
        if (!projects.TrueForAll(x => x.StatusId == request.ProjectStatusId))
        {
            return Result<List<Result>>.Failed("درخواست نامعتبر است!!!");
        }

        var familyIds = projects.Select(x => x.FamilyId).ToList();

        var keyWords = new Dictionary<NotificationPlaceholder, string>()
        {
            [NotificationPlaceholder.Url] = "person.FamilyTitle",
            [NotificationPlaceholder.Price] = "person.FamilyTitle"
        };

        var res = await sendNotificationService.SendAllAsync(
            familyIds.ToArray(),
            request.SendToMother,
            request.SendToFather,
            request.Message,
            50000,
            null,
            cancellationToken);

        if (!res.Success)
            return Result<List<Result>>.Failed(res.Message);

        return Result<List<Result>>.Ok(res.Data.Where(x => x.IsFailure).ToList());
    }
}
