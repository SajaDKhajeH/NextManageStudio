using Studio.Domain.ValueObjects;
using Studio.Shared.Dtos;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Families.Queries.GetFamilies;

public class GetFamiliesQueryHandler(IStudioUnitOfWork uow)
: IRequestHandler<GetFamiliesQuery, PaginatedResultDto<FamilyDto>>
{
    private readonly IStudioUnitOfWork _uow = uow;

    public async Task<PaginatedResultDto<FamilyDto>> Handle(GetFamiliesQuery request,
                                         CancellationToken cancellationToken = default)
    {
        var familiesQuery = _uow.Families
              .Join(_uow.Persons, x => x.MotherId, y => y.Id, (x, y) => new { fam = x, m = y })
              .Join(_uow.Persons, x => x.fam.FatherId, y => y.Id, (x, y) => new { fam = x, f = y })
              .Join(_uow.Users, x => x.fam.fam.CreatedById, y => y.Id, (x, y) => new { fam = x, c = y })
              .Select(x => new { Father = x.fam.f, Mother = x.fam.fam.m, Family = x.fam.fam.fam, Creator = x.c });

        familiesQuery = familiesQuery.Where(x => x.Family.Active == request.Active);

        if (request.Creator.HasValue)
            familiesQuery = familiesQuery.Where(x => x.Family.CreatedById == request.Creator.Value);
        if (request.DiscoveryMethod.HasValue)
            familiesQuery = familiesQuery.Where(x => x.Family.DiscoveryMethodId == request.DiscoveryMethod.Value);
        if (request.HospitalId.HasValue)
            familiesQuery = familiesQuery.Where(x => x.Family.Children.Any(y => (y.HospitalId ?? Guid.Empty) == request.HospitalId.Value));

        var fromDate = new PersianDate(request.FromDate);
        if (fromDate.HasDate)
            familiesQuery = familiesQuery.Where(x => x.Family.CreationTime.Date >= fromDate.MiladiDate);

        var toDate = new PersianDate(request.ToDate);
        if (toDate.HasDate)
            familiesQuery = familiesQuery.Where(x => x.Family.CreationTime.Date >= toDate.MiladiDate);

        familiesQuery = familiesQuery
            .Where(x => string.IsNullOrEmpty(request.SearchText) ||
            x.Family.Title.Contains(request.SearchText) ||
            x.Father.FirstName.Contains(request.SearchText) ||
            x.Father.LastName.Contains(request.SearchText) ||
            x.Mother.FirstName.Contains(request.SearchText) ||
            x.Mother.LastName.Contains(request.SearchText));


        var totalCount = await familiesQuery.CountAsync(cancellationToken);

        var families = await familiesQuery
                .OrderByDescending(x => x.Family.CreationTime)
                .Skip(request.PageIndex * request.PageSize)
                .Take(request.PageSize)
            .Select(x => new FamilyDto
            {
                Active = x.Family.Active,
                Title = x.Family.Title,
                FatherMobile = x.Father.Mobile,
                MotherMobile = x.Mother.Mobile,
                Id = x.Family.Id,
                CreationBy = $"{x.Creator.FirstName} {x.Creator.LastName}",
                CreationTime = x.Family.CreationTime.ToShamsi(),
                FatherFullName = $"{x.Father.FirstName} {x.Father.LastName}",
                MotherFullName = $"{x.Mother.FirstName} {x.Mother.LastName}",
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
