using System.Text.Json.Serialization;

namespace Studio.Application.Common;

/// <summary>
/// Transport-agnostic classification of a failed <see cref="Result"/>.
/// The API layer is the single place that maps it to an HTTP status code.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter<ErrorType>))]
public enum ErrorType
{
    /// <summary>The operation succeeded.</summary>
    None = 0,

    /// <summary>Generic business-rule / operation failure (default for <c>Result.Failed</c>).</summary>
    Failure,

    /// <summary>Input is invalid.</summary>
    Validation,

    /// <summary>The requested resource does not exist (or is not visible to the caller).</summary>
    NotFound,

    /// <summary>The request conflicts with current state (e.g. duplicate, concurrent booking).</summary>
    Conflict,

    /// <summary>The caller is not authenticated / credentials are invalid.</summary>
    Unauthorized,

    /// <summary>The caller is authenticated but not permitted.</summary>
    Forbidden,

    /// <summary>
    /// An external call was made and its effect is not known (e.g. it timed out): it may have happened, so it must not be
    /// repeated automatically.
    /// </summary>
    OutcomeUnknown
}
