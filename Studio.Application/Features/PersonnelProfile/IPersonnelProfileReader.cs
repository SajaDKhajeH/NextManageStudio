using Studio.Domain.Entities.Alerts;

namespace Studio.Application.Features.PersonnelProfile;

/// <summary>Profile reads of sets that <see cref="Common.IStudioUnitOfWork"/> does not expose. Tenant-filtered, no tracking.</summary>
public interface IPersonnelProfileReader
{
    /// <summary>Alerts owned by the person, newest first; cancelled ones are left out. <paramref name="ownOnly"/>: only those of rules that name the person of the work.</summary>
    Task<List<Alert>> GetOwnedAlertsAsync(long userId, bool includeFinance, bool ownOnly, CancellationToken ct);
}
