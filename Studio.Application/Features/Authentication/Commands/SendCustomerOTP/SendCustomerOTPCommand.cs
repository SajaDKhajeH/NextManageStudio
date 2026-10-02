namespace Studio.Application.Features.Authentication.Commands.SendCustomerOTP;

public record SendCustomerOTPCommand(string MobileNumber, long CaptchaId, string CaptchaCode, string IpAddress) : IRequest<Result>;
