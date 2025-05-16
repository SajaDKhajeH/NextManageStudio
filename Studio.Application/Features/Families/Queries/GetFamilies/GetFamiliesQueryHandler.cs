using Studio.Shared.Dtos;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Families.Queries.GetFamilies;

public class GetFamiliesQueryHandler(IStudioUnitOfWork applicationUnitOfWork)
: IRequestHandler<GetFamiliesQuery, PaginatedResultDto<FamilyDto>>
{
    private readonly IStudioUnitOfWork _uow = applicationUnitOfWork;

    public async Task<PaginatedResultDto<FamilyDto>> Handle(GetFamiliesQuery request,
                                         CancellationToken cancellationToken = default)
    {
        var familiesQuery = _uow.Families
              .Join(_uow.Persons, x => x.MotherId, y => y.Id, (x, y) => new { fam = x, m = y })
              .Join(_uow.Persons, x => x.fam.FatherId, y => y.Id, (x, y) => new { fam = x, f = y })
              .Select(x => new { Father = x.f, Mother = x.fam.m, Family = x.fam.fam });

        familiesQuery = familiesQuery
            .Where(x => string.IsNullOrEmpty(request.SearchText) ||
            x.Family.Title.Contains(request.SearchText) ||
            x.Father.FirstName.Contains(request.SearchText) ||
            x.Father.LastName.Contains(request.SearchText) ||
            x.Mother.FirstName.Contains(request.SearchText) ||
            x.Mother.LastName.Contains(request.SearchText));

        var totalCount = await familiesQuery.CountAsync(cancellationToken);

        var families = await familiesQuery
                .Skip(request.PageIndex * request.PageSize) // Pagination
                .Take(request.PageSize)
            .Select(x => new FamilyDto
            {
                Active = x.Family.Active,
                Title = x.Family.Title,
                FatherMobile = x.Father.Mobile,
                MotherMobile = x.Mother.Mobile,
                Id = x.Family.Id,
                CreationBy = x.Family.CreatedBy.ToString(),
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
