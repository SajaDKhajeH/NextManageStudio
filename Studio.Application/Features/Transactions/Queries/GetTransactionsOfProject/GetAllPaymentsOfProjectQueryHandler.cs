using Studio.Shared.Extentions;

namespace Studio.Application.Features.Transactions.Queries.GetPaymentsOfProject;

public class GetAllPaymentsOfProjectQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetAllPaymentsOfProjectQuery, List<PaymentsOfProjectDto>>
{
    public async Task<List<PaymentsOfProjectDto>> Handle(GetAllPaymentsOfProjectQuery request, CancellationToken ct)
    {
        if ((request.ProjectId ?? 0) == 0 && (request.ScheduleId ?? 0) == 0)
        {
            return new List<PaymentsOfProjectDto>();
        }

        var query = uow.Transactions.AsQueryable();

        if ((request.ProjectId ?? 0) > 0)
        {
            query = query.Where(x => (x.ProjectId != null && x.ProjectId == request.ProjectId) || (x.Schedule != null && x.Schedule.ProjectId != null && x.Schedule.ProjectId == request.ProjectId));
        }

        if ((request.ScheduleId ?? 0) > 0)
        {
            query = query.Where(x => x.ScheduleId != null && x.ScheduleId == request.ScheduleId);
        }

        var payments = await query
            .Join(uow.Persons, p => p.CreatedById, u => u.Id, (p, u) => new { t = p, U = u })
            .Select(x => new PaymentsOfProjectDto
            {
                Id = x.t.Id,
                Bank = x.t.CashBank.Title ?? "-",
                Creator = $"{x.U.FirstName} {x.U.LastName}",
                DateTime = x.t.MiladiDate.ToShamsiWithTime(),
                PayType = x.t.PayType.Title ?? "-",
                Price = x.t.BesPrice,
                TrackingCode = x.t.TrackingCode
            }).ToListAsync(ct);

        return payments;
    }
}
