namespace Studio.Shared.Attributes;

/// <summary>
/// Marks endpoints (the booking website API) whose studio is found from the <c>Origin</c> header against
/// <c>Tenant.WebsiteUrl</c> instead of <c>DomainName</c>. The API key is ignored there. It grants nothing else:
/// every other endpoint keeps resolving by API key or <c>DomainName</c> only.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
public sealed class SiteTenantResolutionAttribute : Attribute
{
}
