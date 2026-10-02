using Studio.Application.Dtos;
using Studio.Domain.Entities;

namespace Studio.Application.Mappers;

internal static class PersonMappers
{
    public static ItemComboBoxDto ToCombo(this Person person)
    {
        if (person == null)
            return null;

        return new ItemComboBoxDto
        {
            Id = person.Id,
            Title = person.ToString()
        };
    }
}
