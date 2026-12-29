using System.ComponentModel.DataAnnotations;

namespace Studio.Application.Features.Authentication;

/// <summary>Sign-in of customers to the customer panel, section <c>Authentication:CustomerSessions</c>.</summary>
public sealed class CustomerSessionOptions
{
    public const string SectionName = "Authentication:CustomerSessions";

    /// <summary>How long one code by SMS keeps the customer signed in. The browser gets the same number.</summary>
    [Range(5, 1_440)]
    public int Minutes { get; init; } = 30;
}
