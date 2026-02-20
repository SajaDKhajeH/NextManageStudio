using Studio.Shared.Extentions;

namespace Studio.Application.Features.Transactions.Queries.GetPaymentsOfProject;

public class GetAllPaymentsOfProjectQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetAllPaymentsOfProjectQuery, List<PaymentsOfProjectDto>>
{
    public async Task<List<PaymentsOfProjectDto>> Handle(GetAllPaymentsOfProjectQuery request, CancellationToken cancellationToken)
    {
        var payments = await uow.Transactions
            .Where(x => (x.ProjectId != null && x.ProjectId == request.ProjectId) || (x.Schedule != null && x.Schedule.ProjectId != null && x.Schedule.ProjectId == request.ProjectId))
            .Join(uow.Users, p => p.CreatedById, u => u.Id, (p, u) => new { P = p, U = u })
            .Select(x => new PaymentsOfProjectDto
            {
                Bank = x.P.CashBank.Title,
                Creator = $"{x.U.FirstName} {x.U.LastName}",
                DateTime = x.P.CreationTime.ToShamsiWithTime(),
                PayType = x.P.PayType.Title,
                Price = x.P.BesPrice,
                TrackingCode = x.P.TrackingCode
            }).ToListAsync(cancellationToken);

        return payments;
    }
}
