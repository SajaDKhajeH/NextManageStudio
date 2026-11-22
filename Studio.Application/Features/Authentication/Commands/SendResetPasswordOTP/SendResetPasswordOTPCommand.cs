namespace Studio.Application.Features.Authentication.Commands.SendResetPasswordOTP;

/// <summary>Staff password recovery, step 1: send a verification code to the user's registered mobile.</summary>
/// <param name="IpAddress">Set by the controller from the connection; never trusted from the body.</param>
public record SendResetPasswordOTPCommand(string Mobile, string IpAddress) : IRequest<Result>;
