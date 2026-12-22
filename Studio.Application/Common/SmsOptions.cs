namespace Studio.Application.Common;

/// <summary>How SMS leave this server, section <c>Sms</c>.</summary>
public sealed class SmsOptions
{
    public const string SectionName = "Sms";

    /// <summary>
    /// Stage only, set in that server's own configuration: every SMS (OTP included) goes to the messenger chat that
    /// receives error reports and none reaches a phone. Not derived from the environment name, because stage also
    /// reads <c>appsettings.Production.json</c>.
    /// </summary>
    public bool RedirectToSupportChannel { get; set; }
}
