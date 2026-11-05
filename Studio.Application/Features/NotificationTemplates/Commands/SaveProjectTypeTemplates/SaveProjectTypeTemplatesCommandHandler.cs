using Studio.Domain.Entities;
using Studio.Domain.Enums;

namespace Studio.Application.Features.NotificationTemplates.Commands.SaveProjectTypeTemplates;

public class SaveProjectTypeTemplatesCommandHandler(IStudioUnitOfWork uow)
    : IRequestHandler<SaveProjectTypeTemplatesCommand, Result>
{
    public async Task<Result> Handle(SaveProjectTypeTemplatesCommand request, CancellationToken ct)
    {
        var projectTypeExists = await uow.Items
            .AnyAsync(x => x.Id == request.ProjectTypeId && x.CategoryId == (short)Categories.ProjectType, ct);
        if (!projectTypeExists)
            return Result.NotFound("نوع پروژه یافت نشد!");

        var existing = await uow.ProjectTypeNotificationTemplates
            .Where(x => x.ProjectTypeId == request.ProjectTypeId)
            .ToDictionaryAsync(x => x.Key, ct);

        foreach (var input in request.Templates)
        {
            if (!existing.TryGetValue(input.Key, out var entity))
            {
                entity = new ProjectTypeNotificationTemplate
                {
                    ProjectTypeId = request.ProjectTypeId,
                    Key = input.Key
                };
                uow.ProjectTypeNotificationTemplates.Add(entity); // TenantId stamped by the tenant integrity interceptor
            }

            entity.TemplateText = input.Text?.Trim() ?? string.Empty;
            entity.Active = input.Active;
            entity.SendToMother = input.SendToMother;
            entity.SendToFather = input.SendToFather;
        }

        // Single SaveChanges → all messages of the project type are stored atomically.
        return await uow.SaveChangesAsync(ct);
    }
}
