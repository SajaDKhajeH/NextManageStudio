namespace Studio.Domain.Enums;

/// <summary>What signing in with a role opens. Fixed in code: it is not a setting of the studio.</summary>
public enum LoginScope : byte
{
    /// <summary>Works in projects only; the role is not offered at sign-in.</summary>
    None = 0,
    /// <summary>The person's own schedule and follow-ups.</summary>
    Limited = 1,
    /// <summary>The staff pages, as the role's permissions allow.</summary>
    Full = 2
}
