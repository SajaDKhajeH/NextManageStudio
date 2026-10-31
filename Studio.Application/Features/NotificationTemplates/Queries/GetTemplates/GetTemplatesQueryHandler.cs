using Studio.Shared.Dtos;

namespace Studio.Application.Features.NotificationTemplates.Queries.GetTemplates;

public class GetTemplatesQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetTemplatesQuery, PaginatedResultDto<GetTemplatesDto>>
{
    public async Task<PaginatedResultDto<GetTemplatesDto>> Handle(GetTemplatesQuery request, CancellationToken ct)
    {
        var query = uow.NotificationTemplates
            .AsNoTracking();
            //.Where(x => x.ProjectTypeId == null);

        if (!string.IsNullOrEmpty(request.SearchText))
        {
            query = query.Where(x => x.Title.Contains(request.SearchText));
        }

        string[] skipKeys =
            [
                Domain.NotifyHelper.DesignerStepChange.DesignerStepChangeKey,
                Domain.NotifyHelper.DesignerStepChange.DesignerStepChangeToPreKey,
                Domain.NotifyHelper.EditorStepChange.EditorStepChangeToPreKey,
                Domain.NotifyHelper.EditorStepChange.EditorStepChangeKey,
                Domain.NotifyHelper.AlbumStepChange.AlbumStepChangeKey,
                Domain.NotifyHelper.AlbumStepChange.AlbumStepChangeToPreKey,

                Domain.NotifyHelper.ProjectRules.ProjectRulesKey,
                Domain.NotifyHelper.FailedProject.FailedProjectKey,
                Domain.NotifyHelper.FailedProject.FailedProjectReasonKey,
                Domain.NotifyHelper.ScheduleNotify.CancelScheduleReasonKey
            ];

        query = query.Where(x => !skipKeys.Contains(x.Key));


        var items = await query
        .OrderBy(x => x.Priority)
        .Skip(request.PageIndex * request.PageSize)
        .Take(request.PageSize)
        .Select(i => new GetTemplatesDto
        {
            Id = i.Id,
            Title = i.Title,
            KeyWords = i.Keywords,
            SendToFather = i.SendToFather,
            SendToMother = i.SendToMother,
            TemplateText = i.TemplateText,
            Active = i.Active
        }).ToListAsync(ct);

        var totalCount = await query.CountAsync(ct);

        return new PaginatedResultDto<GetTemplatesDto>()
        {
            Items = items,
            TotalCount = totalCount,
            PageIndex = request.PageIndex,
            PageSize = request.PageSize
        };
    }
}

