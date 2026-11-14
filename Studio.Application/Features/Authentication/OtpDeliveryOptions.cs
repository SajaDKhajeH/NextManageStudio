namespace Studio.Application.Features.Authentication;

/// <summary>
/// How customer OTPs are delivered (SEC-D04), section <c>Authentication:Otp</c>.
/// Replaces the old <c>TenantContext.IsDemo</c> substring check on the tenant's domain.
/// </summary>
public sealed class OtpDeliveryOptions
{
    public const string SectionName = "Authentication:Otp";

    /// <summary>
    /// Local testing only: skip the SMS and return the code in the API response. Startup fails if this is enabled
    /// outside the Development environment (validated in the composition root).
    /// </summary>
    public bool ReturnCodeInResponse { get; init; }
}
