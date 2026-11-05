namespace Studio.Application.Common.Interfaces;

/// <summary>
/// Lightweight lookup of a person's display name. Implemented without the EF DbContext so it can be used by
/// <see cref="ICurrentUserService"/> (which the DbContext itself depends on) without a dependency cycle.
/// </summary>
public interface IUserDisplayNameReader
{
    Task<string> GetFullNameAsync(long personId, int tenantId, CancellationToken cancellationToken);
}
