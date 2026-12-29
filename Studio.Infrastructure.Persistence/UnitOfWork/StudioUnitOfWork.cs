using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;
using Studio.Application.Common;
using System.Data;

namespace Studio.Infrastructure.Persistence.Context;

public partial class StudioUnitOfWork(StudioDbContext studioDbContext, ILogger<StudioUnitOfWork> logger)
    : IStudioUnitOfWork
{
    private const string SaveFailedMessage = "ذخیره اطلاعات با خطا مواجه شد. لطفاً دوباره تلاش کنید.";
    private const string DuplicateMessage = "این اطلاعات تکراری است و قبلاً ثبت شده است.";
    private const string ConcurrencyMessage = "این اطلاعات همزمان توسط کاربر دیگری تغییر کرده است. لطفاً صفحه را بارگذاری مجدد کنید.";
    private static readonly TimeSpan LockTimeout = TimeSpan.FromSeconds(15);

    private readonly StudioDbContext _context = studioDbContext;

    public async Task<Result> SaveChangesAsync(CancellationToken ct)
    {
        try
        {
            await _context.SaveChangesAsync(ct);
            return Result.Ok();
        }
        catch (DbUpdateConcurrencyException e)
        {
            logger.LogWarning(e, "Concurrency conflict while saving changes.");
            return Result.Conflict(ConcurrencyMessage);
        }
        catch (DbUpdateException e) when (e.InnerException is Microsoft.Data.SqlClient.SqlException { Number: 2601 or 2627 })
        {
            // PERSIST-05: a unique index rejected the write (a concurrent duplicate) — an expected conflict, not a 500.
            logger.LogWarning(e, "Unique constraint violation while saving changes.");
            return Result.Conflict(DuplicateMessage);
        }
        catch (DbUpdateException e)
        {
            // Never surface provider/SQL details to clients; they are logged instead (MIN-03).
            logger.LogError(e, "Saving changes failed.");
            return Result.Failed(SaveFailedMessage);
        }
    }

    public async Task<TResult> ExecuteInTransactionAsync<TResult>(
        Func<CancellationToken, Task<TResult>> operation, CancellationToken ct) where TResult : Result
    {
        if (_context.Database.CurrentTransaction is not null)
            return await operation(ct); // join the ambient transaction; the outer owner commits/rolls back

        await using var transaction = await _context.Database.BeginTransactionAsync(ct);
        TResult result;
        try
        {
            result = await operation(ct);
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }

        if (result.Success)
            await transaction.CommitAsync(ct);
        else
            await transaction.RollbackAsync(CancellationToken.None);

        return result;
    }

    public async Task AcquireExclusiveLockAsync(string resource, CancellationToken ct)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(resource);
        if (_context.Database.CurrentTransaction is null)
            throw new InvalidOperationException("An application lock requires an active transaction.");

        // sp_getapplock: >= 0 granted, < 0 timeout/deadlock/error. Lock is released when the transaction ends.
        var statusParameter = new SqlParameter("@status", SqlDbType.Int) { Direction = ParameterDirection.Output };
        await _context.Database.ExecuteSqlRawAsync(
            "EXEC @status = sp_getapplock @Resource = @resource, @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = @timeout;",
            [
                statusParameter,
                new SqlParameter("@resource", SqlDbType.NVarChar, 255) { Value = resource },
                new SqlParameter("@timeout", SqlDbType.Int) { Value = (int)LockTimeout.TotalMilliseconds }
            ],
            ct);

        var status = (int)statusParameter.Value;
        if (status < 0)
            throw new TimeoutException($"Could not acquire application lock '{resource}' (sp_getapplock status {status}).");
    }

    public void Dispose()
    {
        _context.Dispose();
        GC.SuppressFinalize(this);
    }

    public async ValueTask DisposeAsync()
    {
        await _context.DisposeAsync();
        GC.SuppressFinalize(this);
    }

    public Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken ct)
    {
        return _context.Database.BeginTransactionAsync(ct);
    }

    public void UseTenant(int tenantId)
    {
        _context.UseTenant(tenantId);
    }

    public void DiscardPendingChanges() => _context.ChangeTracker.Clear();
    /// <summary>
    /// Columns <see cref="ChangeValues{T}"/> never takes from the incoming instance (APP-101): identity, tenant, audit,
    /// soft-delete, the link to the parent, the time's schedule link and the «انجام شد» mark of a work. Builders create detached instances without
    /// these values; copying them blindly cleared <c>ProjectTime.ScheduleId</c>, orphaned children and rewrote creation info.
    /// </summary>
    internal static readonly IReadOnlySet<string> PreservedOnChange = new HashSet<string>
    {
        "Id", "TenantId", "CreationTime", "CreatedById", "Deleted", "DeletedById", "DeletedTime",
        "ProjectId", "ProjectTimeId", "ScheduleId", "DoneAtUtc", "DoneById"
    };

    public void ChangeValues<T>(T oldEntry, T newEntry)
    {
        var entry = _context.Entry(oldEntry!);
        entry.CurrentValues.SetValues(newEntry!);

        foreach (var property in entry.Properties)
        {
            if (!PreservedOnChange.Contains(property.Metadata.Name))
                continue;
            property.CurrentValue = property.OriginalValue;
            property.IsModified = false;
        }
    }
}