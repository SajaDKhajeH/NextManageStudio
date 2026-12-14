namespace Studio.Application.Features.Authentication.Commands.ResetPasswordByOTP;

/// <summary>
/// Staff password recovery, step 2: redeem the code from <c>SendResetPasswordOTP</c>. The current password is never
/// read back or sent.
/// </summary>
/// <param name="Code">Digits as typed (string, so the browser can send it as-is).</param>
/// <param name="NewPassword">
/// Used only with <c>Authentication:Passwords:LifecycleEnabled</c>: it becomes the password. Without the switch it is
/// ignored and a temporary password is sent by SMS.
/// </param>
public record ResetPasswordByOTPCommand(string Mobile, string Code, string NewPassword = null) : IRequest<Result>;
