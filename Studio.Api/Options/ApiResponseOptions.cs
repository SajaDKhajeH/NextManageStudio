namespace Studio.Api.Options;

public sealed class ApiResponseOptions
{
    public const string SectionName = "ApiResponses";

    /// <summary>
    /// When <c>true</c>, failed <see cref="Studio.Application.Common.Result"/> envelopes returned by controllers
    /// get the HTTP status mapped from their <c>ErrorType</c> (400/401/403/404/409) instead of 200.
    /// Default <c>false</c> preserves the legacy "always 200 + success flag" contract until clients migrate.
    /// </summary>
    public bool MapFailuresToHttpStatusCodes { get; init; }
}
