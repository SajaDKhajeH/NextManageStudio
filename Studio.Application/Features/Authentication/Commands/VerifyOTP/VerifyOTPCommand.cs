using Studio.Application.Features.Authentication.Queries.Login;

namespace Studio.Application.Features.Authentication.Commands.VerifyOTP;

public record VerifyOTPCommand(string MobileNumber, int Code) : IRequest<Result<LoginUserDto>>;
