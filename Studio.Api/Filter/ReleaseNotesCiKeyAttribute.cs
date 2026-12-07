using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Options;
using Studio.Api.Options;

namespace Studio.Api.Filter;

/// <summary>
/// Machine authentication of the release-notes CI job. The header is intentionally not <c>x-api-key</c>, which tenant
/// resolution reads as a tenant key. Use together with <c>[AllowAnonymous]</c> and <c>[AllowAnonymousTenant]</c>.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class ReleaseNotesCiKeyAttribute : Attribute, IAuthorizationFilter
{
    public const string HeaderName = "X-Release-Key";

    public void OnAuthorization(AuthorizationFilterContext context)
    {
        var expected = context.HttpContext.RequestServices.GetRequiredService<IOptionsMonitor<ReleaseNotesOptions>>().CurrentValue.CiKey;
        var provided = context.HttpContext.Request.Headers[HeaderName].ToString();

        if (!Matches(expected, provided))
            context.Result = new UnauthorizedResult();
    }

    internal static bool Matches(string? expected, string? provided)
        => !string.IsNullOrEmpty(expected) && !string.IsNullOrEmpty(provided)
           && CryptographicOperations.FixedTimeEquals(
               SHA256.HashData(Encoding.UTF8.GetBytes(expected)), SHA256.HashData(Encoding.UTF8.GetBytes(provided)));
}
