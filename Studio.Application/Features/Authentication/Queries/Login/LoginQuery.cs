namespace Studio.Application.Features.Authentication.Queries.Login;

public record LoginQuery(string Username, string Password) : IRequest<Result<LoginUserDto>>;