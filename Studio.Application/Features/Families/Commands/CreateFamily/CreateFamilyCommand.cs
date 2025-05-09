using Studio.Domain.Enums;

namespace Studio.Application.Features.Families.Commands.CreateFamily;

public record CreateFamilyCommand(
 string Title,
 Guid FatherId,
 Guid MotherId,
 string FatherMobile,
 string MotherMobile,
 string Tel,
 string HomeAddress,
 string Desc,
 string MarriageDate,
 DateTime? MotherBirthDate,
 DateTime? FatherBirthDate,
 int CityId,
 int StateId,
 bool Archive,
 long MotherSituation,
 long FatherSituation,
 long CauserId,
 List<CreateChildRequest> Children
) : IRequest<Result<Guid>>;

public record CreateChildRequest(
 string FirstName,
 Gender Gender,
 string BirthDate,
 DateTime? BirthDateMiladi,
 Guid HospitalId
);