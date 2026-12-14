using Studio.Domain.Entities.Alerts;
using Studio.Domain.Enums;

namespace Studio.Application.Features.CustomerProfile;

/// <summary>Profile reads of sets that <see cref="Common.IStudioUnitOfWork"/> does not expose. Tenant-filtered, no tracking.</summary>
public interface ICustomerProfileReader
{
    Task<List<Alert>> GetAlertsAsync(long familyId, bool includeFinance, CancellationToken ct);

    /// <summary>Latest recorded stage entry per project and workflow; a project without a record has none.</summary>
    Task<Dictionary<(long ProjectId, ProductionTransitionKind Kind), DateTime>> GetStageEntriesAsync(
        IReadOnlyCollection<long> projectIds, CancellationToken ct);
}
