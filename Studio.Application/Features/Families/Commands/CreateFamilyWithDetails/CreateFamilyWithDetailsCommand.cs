using Studio.Domain.Enums;

namespace Studio.Application.Features.Families.Commands.CreateFamilyWithDetails;

public record CreateFamilyWithDetailsCommand(
 string Title,
 PersonDto Father,
 PersonDto Mother,
 List<ChildDto> Children
) : IRequest<Result<Guid>>;

public record PersonDto(
 string FirstName,
 string LastName,
 string Mobile,
 string BirthDate,
 DateTime? BirthDateMiladi,
 Gender Gender
);

public record ChildDto(
 string FirstName,
 Gender Gender,
 string BirthDate,
 DateTime? BirthDateMiladi,
 Guid HospitalId
);