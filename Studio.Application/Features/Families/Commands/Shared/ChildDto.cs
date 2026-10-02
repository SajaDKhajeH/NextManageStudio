using Studio.Domain.Enums;

namespace Studio.Application.Features.Families.Commands.Shared;

public record ChildDto(
       long? Id,
string FirstName,
string LastName,
Gender Gender,
string BirthDate,
long? HospitalId
);
