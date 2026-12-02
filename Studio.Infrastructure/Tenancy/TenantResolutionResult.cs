namespace Studio.Infrastructure.Tenancy;

public record TenantResolutionResult(TenantResolveType Type, string? Value);
