namespace Studio.Application.Common.Interfaces;

/// <summary>The mobile proven by the booking session token of the current request (set only by the session filter).</summary>
public interface ISiteSessionContext
{
    /// <summary>Canonical mobile, or <c>null</c> when the request carries no valid session.</summary>
    string Mobile { get; }
}
