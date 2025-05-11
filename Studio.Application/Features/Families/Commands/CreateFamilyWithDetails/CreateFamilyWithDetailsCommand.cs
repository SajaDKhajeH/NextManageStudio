using Studio.Domain.Enums;
using Studio.Domain.ValueObjects;

namespace Studio.Application.Features.Families.Commands.CreateFamilyWithDetails;

public record CreateFamilyWithDetailsCommand(
 string Title,
 string MarriageDate,
 string Tel,
 bool Active,
 string Address,
 string Desc,
 PersonDto Father,
 PersonDto Mother,
 List<ChildDto> Children
) : IRequest<Result<Guid>>;

public record PersonDto(
 string FirstName,
 string LastName,
 string Mobile,
 string BirthDate,
 Gender Gender
);

public record ChildDto(
 string FirstName,
 Gender Gender,
 string BirthDate,
 Guid? HospitalId
);