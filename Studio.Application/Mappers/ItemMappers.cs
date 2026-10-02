using Studio.Application.Dtos;
using Studio.Domain.Entities;

namespace Studio.Application.Mappers;

internal static class ItemMappers
{
    public static ItemComboBoxDto ToCombo(this Item item)
    {
        if (item == null)
            return null;

        return new ItemComboBoxDto
        {
            Id = item.Id,
            Title = item.Title
        };
    }
}