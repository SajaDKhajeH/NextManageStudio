using Studio.Domain.Entities;

namespace Studio.Application.Common.Interfaces;

/// <summary>Support sign-ins of platform admins; every query goes through the tenant filters.</summary>
public interface IImpersonationStore
{
    void Add(ImpersonationGrant grant);

    Task<ImpersonationGrant> FindByCodeHashAsync(string codeHash, CancellationToken ct);

    /// <summary>Marks an unused, unexpired code as used by <paramref name="sid"/>. True for exactly one caller.</summary>
    Task<bool> TryConsumeAsync(long id, Guid sid, DateTime utcNow, CancellationToken ct);

    /// <summary>Tracks the end of the grant behind a session; the caller saves.</summary>
    Task StageEndAsync(Guid sid, DateTime utcNow, CancellationToken ct);
}
