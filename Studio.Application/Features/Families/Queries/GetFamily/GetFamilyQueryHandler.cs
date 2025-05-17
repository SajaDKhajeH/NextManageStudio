namespace Studio.Application.Features.Families.Queries.GetFamily;

public class GetFamilyQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetFamilyQuery, Result<GetFamilyDto>>
{
    private readonly IStudioUnitOfWork _uow = uow;

    public async Task<Result<GetFamilyDto>> Handle(GetFamilyQuery request, CancellationToken cancellationToken)
    {
        var family = await _uow.Families
          .Where(x => x.Id == request.Id)
          .Join(_uow.Persons, x => x.MotherId, y => y.Id, (x, y) => new { fam = x, m = y })
          .Join(_uow.Persons, x => x.fam.FatherId, y => y.Id, (x, y) => new { fam = x, f = y })
          .Select(x => new { Father = x.f, Mother = x.fam.m, Family = x.fam.fam })
          .Select(x => new GetFamilyDto
          {
              Active = x.Family.Active,
              Address = x.Family.Address,
              Desc = x.Family.Description,
              MarriageDate = x.Family.MarriageDate,
              Phone = x.Family.Tel,
              Title = x.Family.Title,
              DiscoveryMethodId = x.Family.DiscoveryMethodId,
              Father = new PersonForFamilyDto(x.Father.Id, x.Father.FirstName, x.Father.LastName, x.Father.Mobile, x.Father.BirthDate),
              Mother = new PersonForFamilyDto(x.Mother.Id, x.Mother.FirstName, x.Mother.LastName, x.Mother.Mobile, x.Mother.BirthDate),
              Children = x.Family.Children.Select(c => new ChildForFamilyDto(c.Id, c.FirstName, c.BirthDate, c.Gender, c.HospitalId)).ToList()
          }).FirstOrDefaultAsync(cancellationToken);

        return Result<GetFamilyDto>.Ok(family);
    }
}
