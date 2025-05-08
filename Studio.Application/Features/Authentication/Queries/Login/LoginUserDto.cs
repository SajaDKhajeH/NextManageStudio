namespace Studio.Application.Features.Authentication.Queries.Login;

public class LoginUserDto
{
    public Guid Id { get; set; }
    public string FullName { get; set; }
    public byte[] RoleIds { get; set; }
    public string[] Roles { get; set; }
    public string Token { get; set; }
}