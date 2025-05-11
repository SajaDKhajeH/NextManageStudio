using Studio.Application.Dtos;

namespace Studio.Application.Features.Families.Queries.GetAllFamilies
{
    public class GetAllFamiliesQueryHandler(IStudioUnitOfWork uow)
: IRequestHandler<GetAllFamiliesQuery, List<ItemComboBoxDto>>
    {
        private readonly IStudioUnitOfWork _uow = uow;

        public async Task<List<ItemComboBoxDto>> Handle(GetAllFamiliesQuery request, CancellationToken cancellationToken = default)
        {
            var families = await _uow.Families
                .Where(x => x.Active)
                .Join(_uow.Persons, x => x.MotherId, y => y.Id, (x, y) => new { fam = x, m = y })
                .Join(_uow.Persons, x => x.fam.FatherId, y => y.Id, (x, y) => new { fam = x, f = y })
                .Select(x => new ItemComboBoxDto
                {
                    Id = x.fam.fam.Id,
                    Title = $"{x.fam.fam.Title}-{x.f.Mobile}-{x.fam.m.Mobile}"
                }).ToListAsync(cancellationToken);
            return families;
        }
    }

}
