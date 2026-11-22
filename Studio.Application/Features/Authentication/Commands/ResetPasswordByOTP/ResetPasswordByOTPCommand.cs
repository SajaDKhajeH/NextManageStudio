namespace Studio.Application.Features.Authentication.Commands.ResetPasswordByOTP;

/// <summary>
/// Staff password recovery, step 2: redeem the code from <c>SendResetPasswordOTP</c>; on success the password is
/// replaced by a temporary one that is sent by SMS (the current password is never read back or sent).
/// </summary>
/// <param name="Code">Digits as typed (string, so the browser can send it as-is).</param>
public record ResetPasswordByOTPCommand(string Mobile, string Code) : IRequest<Result>;
