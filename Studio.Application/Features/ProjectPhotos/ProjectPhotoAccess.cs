using Studio.Application.Features.Authentication;
using Studio.Application.Features.CustomerBalances;
using Studio.Domain.Entities;

namespace Studio.Application.Features.ProjectPhotos;

/// <summary>The connection of the current studio, or null when it is not set up.</summary>
internal static class StudioStorage
{
    public static StorageConnection Connect(TenantStorage row, IStorageSecretProtector secrets)
        => row is null || secrets.Unprotect(row.PasswordProtected) is not { } password
            ? null
            : new StorageConnection(row.TenantId, row.Host, row.Port, row.UserName, password, row.Folder, row.UseTls);

    public static async Task<StorageConnection> CurrentAsync(IProjectPhotoStore store, IStorageSecretProtector secrets, CancellationToken ct)
        => Connect(await store.StorageAsync(ct), secrets);
}

/// <summary>What a signed-in customer may see. The family comes from the token.</summary>
internal static class CustomerPhotoGate
{
    /// <summary>
    /// The studio marked the family "photos after settlement" and it owes money: no photo, count or code is sent to it.
    /// </summary>
    public static async Task<bool> IsLockedAsync(IStudioUnitOfWork uow, long familyId, CancellationToken ct)
    {
        if (!await uow.Families.AsNoTracking().AnyAsync(x => x.Id == familyId && x.RequireSettlementForMediaApproval, ct))
            return false;
        // The same figure as the debt of the panel (FamilyLedger.Net).
        var net = await uow.Transactions.AsNoTracking().Where(x => x.FamilyId == familyId)
            .SumAsync(x => (decimal?)(x.BedPrice - x.BesPrice), ct) ?? 0;
        return CustomerBalanceRules.Whole(net) > 0;
    }

    public static Task<long?> FamilyIdAsync(IStudioUnitOfWork uow, long personId, CancellationToken ct)
        => CustomerFamily.Of(uow, personId).Select(x => (long?)x.Id).FirstOrDefaultAsync(ct);
}
