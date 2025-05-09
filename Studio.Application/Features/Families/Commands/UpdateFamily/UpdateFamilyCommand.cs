using Studio.Domain.Enums;

namespace Studio.Application.Features.Families.Commands.UpdateFamily;

public record UpdateFamilyCommand(
 Guid FamilyId,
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
 List<UpdateChildRequest> Children
) : IRequest<Result>;

public record UpdateChildRequest(
 Guid? ChildId, // null if the child is new
 string FirstName,
 Gender Gender,
 string BirthDate,
 DateTime? BirthDateMiladi,
 Guid HospitalId
);