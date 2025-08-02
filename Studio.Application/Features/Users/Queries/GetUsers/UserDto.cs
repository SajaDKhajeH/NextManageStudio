using Studio.Application.Dtos;

namespace Studio.Application.Features.Users.Queries.GetUsers;

public class UserDto
{
    public Guid Id { get; set; }
    public List<ItemComboBoxDto<byte>> Roles { get; set; }
    public string FirstName { get; set; }
    public string LastName { get; set; }
    public string FullName => $"{FirstName} {LastName}";
    public string Mobile { get; set; }
    public string UserName { get; set; }
    public bool Active { get; set; }
}
