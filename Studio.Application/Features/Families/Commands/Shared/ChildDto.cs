using Studio.Domain.Enums;

namespace Studio.Application.Features.Families.Commands.Shared;

public record ChildDto(
       long? Id,
string FirstName,
Gender Gender,
string BirthDate,
long? HospitalId
);
