namespace Studio.Application.Features.Authentication;

public sealed class AccountUiOptions
{
    public const string SectionName = "Authentication:AccountUi";

    /// <summary>
    /// Rollout switch (AUTH 4), off by default. The pages then show the new sign-in card, role switch, account security
    /// (devices, recent sign-ins) and the session expiry warning with sign-in in place. They read it from
    /// <c>Session/Options</c>; an older page ignores it, and a newer page on an older API never sees it.
    /// </summary>
    public bool Enabled { get; init; }
}
