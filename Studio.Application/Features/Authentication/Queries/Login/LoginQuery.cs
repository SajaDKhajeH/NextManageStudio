namespace Studio.Application.Features.Authentication.Queries.Login;

public record LoginQuery(string Username, string Password, string SelectedRole, long? CaptchaId = null, string CaptchaCode = null)
    : IRequest<Result<LoginUserDto>>;