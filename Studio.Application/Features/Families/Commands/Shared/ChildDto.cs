using Studio.Domain.Enums;

namespace Studio.Application.Features.Families.Commands.Shared;

public record ChildDto(
       Guid? Id,
string FirstName,
Gender Gender,
string BirthDate,
Guid? HospitalId
);
