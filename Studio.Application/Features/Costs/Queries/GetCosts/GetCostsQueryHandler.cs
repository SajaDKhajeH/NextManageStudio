using Studio.Application.Features.Costs.Queries.GetCosts;
using Studio.Domain.ValueObjects;
using Studio.Shared.Dtos;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Costs.Queries;

public class GetCostsQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetCostsQuery, PaginatedResultDto<CostDto>>
{
    public async Task<PaginatedResultDto<CostDto>> Handle(GetCostsQuery request, CancellationToken ct)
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

        if (request.ProjectId.HasValue)
        {
            costsQuery = costsQuery.Where(x => x.ProjectId == request.ProjectId.Value);
        }

        var fromDate = new PersianDate(request.FromDate);
        if (fromDate.HasDate && fromDate.IsValidDate)
        {
            costsQuery = costsQuery.Where(x => x.Date.CompareTo(fromDate.Date) >= 0);
        }

        var toDate = new PersianDate(request.ToDate);
        if (toDate.HasDate && toDate.IsValidDate)
        {
            costsQuery = costsQuery.Where(x => x.Date.CompareTo(toDate.Date) <= 0);
        }

        var totalCount = await costsQuery.CountAsync(ct);
        var costs = await costsQuery
        .OrderByDescending(f => f.Date)
        .ThenByDescending(x => x.CreationTime)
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
            TrackingCode = x.TrackingCode,
            ProjectId = x.ProjectId
        }).ToListAsync(ct);

        var titles = await CostProjects.TitlesAsync(uow, [.. costs.Where(x => x.ProjectId != null).Select(x => x.ProjectId.Value).Distinct()], ct);
        foreach (var cost in costs.Where(x => x.ProjectId != null))
            cost.Project = titles.GetValueOrDefault(cost.ProjectId.Value);

        return new PaginatedResultDto<CostDto>
        {
            Items = costs,
            PageIndex = request.PageIndex,
            PageSize = request.PageSize,
            TotalCount = totalCount
        };
    }
}