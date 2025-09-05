namespace Studio.Application.Features.Users.Queries.GetUsers;

public class UserDto
{
    public long Id { get; set; }
    public List<UserRoleDto> Roles { get; set; }
    public string FirstName { get; set; }
    public string LastName { get; set; }
    public string FullName => $"{FirstName} {LastName}";
    public string Mobile { get; set; }
    public string UserName { get; set; }
    public bool Active { get; set; }
}
public class UserRoleDto
{
    public long Id { get; set; }
    public byte RoleId { get; set; }
    public long UserId { get; set; }
    public string Title { get; set; }

}
