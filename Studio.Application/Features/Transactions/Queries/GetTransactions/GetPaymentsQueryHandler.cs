using Studio.Shared.Dtos;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Transactions.Queries.GetPayments;

public class GetPaymentsQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetPaymentsQuery, PaginatedResultDto<PayDto>>
{
    public async Task<PaginatedResultDto<PayDto>> Handle(GetPaymentsQuery request, CancellationToken ct)
    {
        Domain.Enums.PayRegards[] paymentRegards =
        [
            Domain.Enums.PayRegards.CustomerPay,
            Domain.Enums.PayRegards.ScheduleDeposit
        ];
        var paymentsQuery = uow.Transactions
            .Where(x => paymentRegards.Contains(x.PayRegard))
            .AsQueryable();

        if (request.FamilyId.HasValue)
        {
            paymentsQuery = paymentsQuery.Where(x => x.FamilyId == request.FamilyId.Value);
        }

        if (request.PayTypeId.HasValue)
        {
            paymentsQuery = paymentsQuery.Where(x => x.PayTypeId == request.PayTypeId.Value);
        }


        var totalCount = await paymentsQuery.CountAsync();
        var payments = await paymentsQuery
        .OrderByDescending(f => f.CreationTime)
        .Skip(request.PageIndex * request.PageSize)
        .Take(request.PageSize)
        .Select(x => new PayDto
        {
            Id = x.Id,
            Family = x.Family.Title,
            Price = x.BedPrice == 0 ? x.BesPrice : x.BedPrice,
            PayType = x.PayType.Title,
            TrackingCode = x.TrackingCode,
            FundAndBank = x.CashBank!.Title,
            Desc = x.Description,
            CreatedBy = $"{x.CreatedBy.FirstName} {x.CreatedBy.LastName}",
            CreationTime = x.CreationTime.ToShamsiWithTime(),
            DateTime = x.MiladiDate.ToShamsiWithTime()

        }).ToListAsync(ct);

        return new PaginatedResultDto<PayDto>
        {
            Items = payments,
            PageIndex = request.PageIndex,
            PageSize = request.PageSize,
            TotalCount = totalCount
        };
    }
}
