namespace Studio.Application.Features.Families.Queries.GetFamily;

public class GetFamilyQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetFamilyQuery, Result<GetFamilyDto>>
{
    public async Task<Result<GetFamilyDto>> Handle(GetFamilyQuery request, CancellationToken cancellationToken)
    {
        var family = await uow.Families.Include(x => x.Children).Include(x => x.Mother).Include(x => x.Father)
          .Where(x => x.Id == request.Id)
          .Select(x => new GetFamilyDto
          {
              Active = x.Active,
              Address = x.Address,
              Desc = x.Description,
              MarriageDate = x.MarriageDate,
              RequireSettlementForMediaApproval = x.RequireSettlementForMediaApproval,
              Phone = x.Tel,
              Title = x.Title,
              DiscoveryMethodId = x.DiscoveryMethodId,
              Father = x.Father == null ? null : new PersonForFamilyDto(x.Father.Id, x.Father.FirstName, x.Father.LastName, x.Father.Mobile, x.Father.BirthDate),
              Mother = x.Mother == null ? null : new PersonForFamilyDto(x.Mother.Id, x.Mother.FirstName, x.Mother.LastName, x.Mother.Mobile, x.Mother.BirthDate),
              Children = x.Children.Select(c => new ChildForFamilyDto(c.Id, c.FirstName, c.BirthDate, c.Gender, c.HospitalId, c.LastName)).ToList()
          }).FirstOrDefaultAsync(cancellationToken);

        return Result<GetFamilyDto>.Ok(family);
    }
}
