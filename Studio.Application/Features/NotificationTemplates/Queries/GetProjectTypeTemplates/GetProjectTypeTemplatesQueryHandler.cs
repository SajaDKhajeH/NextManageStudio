using Microsoft.EntityFrameworkCore;
using Studio.Application.Common.Interfaces;

namespace Studio.Application.Features.NotificationTemplates.Queries.GetProjectTypeTemplates;

public class GetProjectTypeTemplatesQueryHandler(IStudioUnitOfWork uow)
    : IRequestHandler<GetProjectTypeTemplatesQuery, Result<List<ProjectTypeTemplateDto>>>
{
    public async Task<Result<List<ProjectTypeTemplateDto>>> Handle(GetProjectTypeTemplatesQuery request,
        CancellationToken ct)
    {
        return null;
        //TODO:
        //var keys = PerProjectTypeTemplateKeys.All;

        //var rows = await uow.NotificationTemplates
        //    .AsNoTracking()
        //    .Where(x => keys.Contains(x.Key))
        //    //.Where(x => x.ProjectTypeId == null || x.ProjectTypeId == request.ProjectTypeId)
        //    .Select(x => new
        //    {
        //        x.Id,
        //        x.Key,
        //        x.Title,
        //        x.Keywords,
        //        x.TemplateText,
        //        x.Active,
        //        //x.ProjectTypeId
        //    })
        //    .ToListAsync(ct);

        //var result = keys
        //    .Select(key =>
        //    {
        //        var global = rows.FirstOrDefault(x => x.Key == key && x.ProjectTypeId == null);
        //        var custom = rows.FirstOrDefault(x => x.Key == key && x.ProjectTypeId == request.ProjectTypeId);
        //        return new ProjectTypeTemplateDto
        //        {
        //            Key = key,
        //            Title = global?.Title ?? key,
        //            Keywords = global?.Keywords,
        //            GlobalText = global?.TemplateText,
        //            GlobalActive = global?.Active ?? false,
        //            CustomTemplateId = custom?.Id,
        //            CustomText = custom?.TemplateText,
        //            CustomActive = custom?.Active
        //        };
        //    })
        //    .ToList();

        //return Result<List<ProjectTypeTemplateDto>>.Ok(result);
    }
}
