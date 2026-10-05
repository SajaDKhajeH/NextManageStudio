using Studio.Domain.Enums;

namespace Studio.Application.Features.Families.Commands.Shared;

public class PersonDto
{
    public long? Id { get; set; }
    public string FirstName { get; set; }
    public string LastName { get; set; }
    public string Mobile { get; set; }
    public string BirthDate { get; set; }
    public Gender Gender { get; set; }
    public bool HasData()
    {
        if (!string.IsNullOrEmpty(FirstName))
            return true;
        if (!string.IsNullOrEmpty(LastName))
            return true;
        if (!string.IsNullOrEmpty(Mobile))
            return true;
        if (!string.IsNullOrEmpty(BirthDate))
            return true;
        return false;
    }
}
