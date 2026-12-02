namespace Studio.Application.Features.Authentication.Queries.Login;

public record LoginQuery(string Username, string Password, string SelectedRole) : IRequest<Result<LoginUserDto>>;