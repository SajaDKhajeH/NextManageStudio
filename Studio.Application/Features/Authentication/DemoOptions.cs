namespace Studio.Application.Features.Authentication;

/// <summary>
/// The public demo (section <c>Demo</c>), off by default. Only the demo server turns it on, in its own
/// <c>appsettings.Production.json</c>. Its visitors share the same staff accounts, so nothing one of them does may lock the
/// others out or show who else signed in: no two-factor (also no forced setup for an Admin), no password change or
/// recovery (own or someone else's), no recent sign-ins, no list of signed-in devices and no signing them out.
/// <c>Session/Options</c> says <c>demo</c>, and the pages then show that this is the demo. The platform admins' staff-password tool stays, as the owner's way back in.
/// The booking website's <c>otp/send</c> sends no SMS and returns the code in the response, for the page to show.
/// </summary>
public sealed class DemoOptions
{
    public const string SectionName = "Demo";

    public const string RefusedMessage = "این امکان در نسخهٔ نمایشی غیرفعال است.";

    public bool Enabled { get; init; }
}
