using Studio.Domain.Entities.Cheques;

namespace Studio.Application.Features.Cheques.Commands;

/// <summary>
/// Runs a cheque write under an application lock in a transaction: loads the cheque, checks the version the client
/// read, applies <paramref name="change"/>, saves once. Two editors acting on the same read cannot both succeed.
/// </summary>
internal static class ChequeWrite
{
    public static async Task<Result> RunAsync(
        IStudioUnitOfWork uow,
        int tenantId,
        long chequeId,
        int? expectedVersion,
        Func<Cheque, CancellationToken, Task<Result>> change,
        CancellationToken ct)
    {
        Result outcome = Result.Ok();
        var saved = await uow.ExecuteInTransactionAsync(async tct =>
        {
            await uow.AcquireExclusiveLockAsync(ChequeRules.LockKey(tenantId, chequeId), tct);
            var cheque = await uow.Cheques.SingleOrDefaultAsync(x => x.Id == chequeId, tct);
            if (cheque == null)
            {
                outcome = Result.NotFound(ChequeRules.NotFoundMessage);
                return Result.Ok();
            }
            if (expectedVersion.HasValue && expectedVersion.Value != cheque.Version)
            {
                outcome = Result.Conflict(ChequeRules.VersionConflictMessage);
                return Result.Ok();
            }

            outcome = await change(cheque, tct);
            if (!outcome.Success)
                return Result.Ok(); // nothing to save; the refusal is returned below

            return await uow.SaveChangesAsync(tct);
        }, ct);

        return saved.Success ? outcome : saved;
    }
}
