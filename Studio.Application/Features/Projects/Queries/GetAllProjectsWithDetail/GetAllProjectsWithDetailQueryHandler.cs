using Studio.Shared.Extentions;

namespace Studio.Application.Features.Projects.Queries.GetAllProjectsWithDetail;

public class GetAllProjectsWithDetailQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetAllProjectsWithDetailQuery, Result<List<GetAllProjectsWithDetailViewModel>>>
{
    public async Task<Result<List<GetAllProjectsWithDetailViewModel>>> Handle(GetAllProjectsWithDetailQuery request, CancellationToken cancellationToken)
    {
        var projectsQuery = uow.Projects.AsQueryable();

        var projects = await projectsQuery
            .Join(uow.Users, p => p.CreatedById, u => u.Id, (p, u) => new { P = p, U = u })
            .Select(x => new GetAllProjectsWithDetailViewModel
            {
                Id = x.P.Id,
                Title = x.P.Title,
                Family = x.P.Family.Title,
                Urgent = x.P.IsForce,
                DebtAmount = x.P.Invoices.Sum(x => x.SumPrice - x.SumDiscount),
                Date = x.P.StartDate,
                EndDateMiladi = x.P.EndDateMiladi,
                CreationDate = x.P.CreationTime.ToShamsi(),
                CreationTime = x.P.CreationTime.TimeOfDay.ToTime(),
                Creator = $"{x.U.FirstName} {x.U.LastName}",
                StatusId = x.P.StatusId
            }).ToListAsync(cancellationToken);

        return Result<List<GetAllProjectsWithDetailViewModel>>.Ok(projects);
    }
}
