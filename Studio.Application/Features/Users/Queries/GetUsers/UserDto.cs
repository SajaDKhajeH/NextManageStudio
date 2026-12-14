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
    /// <summary>Identity of the person's profile page; the user id as text.</summary>
    public string PersonnelId => Id.ToString();
    /// <summary>Whether the caller may open that profile (the profile API checks it again).</summary>
    public bool CanViewPersonnelProfile { get; set; }
}
public class UserRoleDto
{
    public long Id { get; set; }
    public byte RoleId { get; set; }
    public long UserId { get; set; }
    public string Title { get; set; }

}
