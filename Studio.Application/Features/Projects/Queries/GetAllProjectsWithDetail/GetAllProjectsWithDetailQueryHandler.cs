using Studio.Domain.ValueObjects;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Projects.Queries.GetAllProjectsWithDetail;

public class GetAllProjectsWithDetailQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetAllProjectsWithDetailQuery, Result<List<GetAllProjectsWithDetailViewModel>>>
{
    public async Task<Result<List<GetAllProjectsWithDetailViewModel>>> Handle(GetAllProjectsWithDetailQuery request, CancellationToken cancellationToken)
    {
        var projectsQuery = uow.Projects.AsQueryable();

        var startDate = new PersianDate(request.StartDate);
        if (startDate.HasDate && startDate.IsValidDate)
        {
            projectsQuery = projectsQuery.Where(x => x.StartDateMiladi.Date >= startDate.MiladiDate);
        }
        var endDate = new PersianDate(request.EndDate);
        if (endDate.HasDate && endDate.IsValidDate)
        {
            projectsQuery = projectsQuery.Where(x => x.EndDateMiladi.Date <= endDate.MiladiDate);
        }
        if (request.FamilyId.HasValue)
        {
            projectsQuery = projectsQuery.Where(x => x.FamilyId == request.FamilyId);
        }
        if (request.ProjectTypeId.HasValue)
        {
            projectsQuery = projectsQuery.Where(x => x.ProjectTypeId == request.ProjectTypeId);
        }
        if (request.DesignerId.HasValue)
        {
            projectsQuery = projectsQuery.Where(x => x.DesginerId == request.DesignerId);
        }
        if (request.PhotographerId.HasValue)
        {
            projectsQuery = projectsQuery.Where(x => x.ProjectFiles.Any(y => y.WorkerId == request.PhotographerId && y.ProjectFileType == Domain.Enums.ProjectFileTypes.Picture));
        }
        if (request.EditorId.HasValue)
        {
            projectsQuery = projectsQuery.Where(x => x.EditorId == request.EditorId);
        }
        if (request.VideographerId.HasValue)
        {
            projectsQuery = projectsQuery.Where(x => x.ProjectFiles.Any(y => y.WorkerId == request.VideographerId && y.ProjectFileType == Domain.Enums.ProjectFileTypes.Video));
        }
        if (request.DesignerStep.HasValue)
        {
            projectsQuery = projectsQuery.Where(x => x.DesignerStepId == request.DesignerStep.Value);
        }
        if (request.EditorStep.HasValue)
        {
            projectsQuery = projectsQuery.Where(x => x.EditorStepId == request.EditorStep.Value);
        }
        if (request.CreatorId.HasValue)
        {
            projectsQuery = projectsQuery.Where(x => x.CreatedById == request.CreatorId.Value);
        }
        var projects = await projectsQuery
            .Join(uow.Users, p => p.CreatedById, u => u.Id, (p, u) => new { P = p, U = u })
            .Select(x => new GetAllProjectsWithDetailViewModel
            {
                Id = x.P.Id,
                Title = x.P.Title,
                Family = x.P.Family.Title,
                Urgent = x.P.IsForce,
                DebtAmount = x.P.Invoices.Sum(x => x.SumPrice - x.SumDiscount) - x.P.Payments.Sum(x => x.BesPrice),
                Date = x.P.StartDate,
                EndDateMiladi = x.P.EndDateMiladi,
                CreationDate = x.P.CreationTime.ToShamsi(),
                CreationTime = x.P.CreationTime.TimeOfDay.ToTime(),
                Creator = $"{x.U.FirstName} {x.U.LastName}",
                StatusId = x.P.StatusId,
                Designer = x.P.Designer == null ? "---" : $"{x.P.Designer.FirstName} {x.P.Designer.LastName}",
                DesignerStep = x.P.DesignerStep == null ? "---" : x.P.DesignerStep.Title,
                Editor = x.P.Editor == null ? "---" : $"{x.P.Editor.FirstName} {x.P.Editor.LastName}",
                EditorStep = x.P.EditorStep == null ? "---" : x.P.EditorStep.Title,
            }).ToListAsync(cancellationToken);

        return Result<List<GetAllProjectsWithDetailViewModel>>.Ok(projects);
    }
}
