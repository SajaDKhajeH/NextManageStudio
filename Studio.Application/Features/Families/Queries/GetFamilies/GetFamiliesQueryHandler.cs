using Studio.Domain.ValueObjects;
using Studio.Shared.Dtos;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Families.Queries.GetFamilies;

public class GetFamiliesQueryHandler(IStudioUnitOfWork uow)
: IRequestHandler<GetFamiliesQuery, PaginatedResultDto<FamilyDto>>
{
    public async Task<PaginatedResultDto<FamilyDto>> Handle(GetFamiliesQuery request,
                                         CancellationToken cancellationToken)
    {
        var familiesQuery = uow.ViewFamilies.AsQueryable();

        familiesQuery = familiesQuery.Where(x => x.Active == request.Active);

        if (request.Creator.HasValue)
            familiesQuery = familiesQuery.Where(x => x.CreatedById == request.Creator.Value);
        if (request.DiscoveryMethod.HasValue)
            familiesQuery = familiesQuery.Where(x => x.DiscoveryMethodId == request.DiscoveryMethod.Value);

        var fromDate = new PersianDate(request.FromDate);
        if (fromDate.HasDate)
            familiesQuery = familiesQuery.Where(x => x.CreationTime.Date >= fromDate.MiladiDate);

        var toDate = new PersianDate(request.ToDate);
        if (toDate.HasDate)
            familiesQuery = familiesQuery.Where(x => x.CreationTime.Date <= toDate.MiladiDate);

        familiesQuery = familiesQuery
            .Where(x => string.IsNullOrEmpty(request.SearchText) ||
            x.Title.Contains(request.SearchText) ||
            (x.FatherFullName ?? "").Contains(request.SearchText) ||
            (x.MotherFullName ?? "").Contains(request.SearchText) ||
            (x.FatherMobile ?? "").Contains(request.SearchText) ||
            (x.MotherMobile ?? "").Contains(request.SearchText));


        var totalCount = await familiesQuery.CountAsync(cancellationToken);

        var families = await familiesQuery
                .OrderByDescending(x => x.CreationTime)
                .Skip(request.PageIndex * request.PageSize)
                .Take(request.PageSize)
            .Select(x => new FamilyDto
            {
                Id = x.Id,
                Title = x.Title,
                Active = x.Active,
                CreationTime = x.CreationTime.ToShamsi(),
                FatherMobile = x.FatherMobile,
                MotherMobile = x.MotherMobile,
                CreationBy = x.CreatorFullName,
                FatherFullName = x.FatherFullName,
                MotherFullName = x.MotherFullName
            }).ToListAsync(cancellationToken);

        return new PaginatedResultDto<FamilyDto>()
        {
            Items = families,
            TotalCount = totalCount,
            PageIndex = request.PageIndex,
            PageSize = request.PageSize
        };
    }
}
