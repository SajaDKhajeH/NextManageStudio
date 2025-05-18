using Studio.Application.Features.Costs.Queries.GetCosts;
using Studio.Shared.Dtos;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Costs.Queries;

public class GetCostsQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetCostsQuery, PaginatedResultDto<CostDto>>
{
    public async Task<PaginatedResultDto<CostDto>> Handle(GetCostsQuery request, CancellationToken cancellationToken)
    {
        var costsQuery = uow.Costs.AsQueryable();

        if (request.CreatorId.HasValue)
        {
            costsQuery = costsQuery.Where(x => x.CreatedById == request.CreatorId.Value);
        }

        if (request.ExpenseTypeId.HasValue)
        {
            costsQuery = costsQuery.Where(x => x.ExpenseTypeId == request.ExpenseTypeId.Value);
        }

        if (request.PayTypeId.HasValue)
        {
            costsQuery = costsQuery.Where(x => x.PayTypeId == request.PayTypeId.Value);
        }

        if (request.PayFromId.HasValue)
        {
            costsQuery = costsQuery.Where(x => x.PayFromId == request.PayFromId.Value);
        }

        if (request.PayToId.HasValue)
        {
            costsQuery = costsQuery.Where(x => x.PayToId == request.PayToId.Value);
        }

        var totalCount = await costsQuery.CountAsync();
        var Costs = await costsQuery
        .OrderByDescending(f => f.CreationTime)
        .Skip(request.PageIndex * request.PageSize)
        .Take(request.PageSize)
        .Select(x => new CostDto
        {
            Id = x.Id,
            CreatedBy = $"{x.CreatedBy.FirstName} {x.CreatedBy.LastName}",
            CreationTime = x.CreationTime.ToShamsi(),
            Date = x.Date,
            ExpenseType = x.ExpenseType.Title,
            PayFrom = $"{x.PayFrom.FirstName} {x.PayFrom.LastName}",
            PayTo = $"{x.PayTo.FirstName} {x.PayTo.LastName}",
            PayType = x.PayType.Title,
            Price = x.Price,
            TrackingCode = x.TrackingCode
        }).ToListAsync(cancellationToken);

        return new PaginatedResultDto<CostDto>
        {
            Items = Costs,
            PageIndex = request.PageIndex,
            PageSize = request.PageSize,
            TotalCount = totalCount
        };
    }
}