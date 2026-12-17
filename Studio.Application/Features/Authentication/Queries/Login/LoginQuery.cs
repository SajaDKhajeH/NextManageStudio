namespace Studio.Application.Features.Authentication.Queries.Login;

public record LoginQuery(string Username, string Password, string SelectedRole, long? CaptchaId = null, string CaptchaCode = null,
    bool RememberMe = false, bool TwoFactor = false, string DeviceToken = null,
    bool PasswordChange = false, string NewPassword = null,
    string PlatformCode = null)
    : IRequest<Result<LoginUserDto>>;