namespace Studio.Application.Features.Authentication.Queries.Login;

public class LoginUserDto
{
    public long Id { get; set; }
    public string UserName { get; set; }
    public string FullName { get; set; }
    public List<LoginUserRoleDto> Roles { get; set; }
    public string Token { get; set; }
}
public class LoginUserRoleDto
{
    public byte Id { get; set; }
    public long UserRoleId { get; set; }
    public string Title { get; set; }
    public string Name { get; set; }
}