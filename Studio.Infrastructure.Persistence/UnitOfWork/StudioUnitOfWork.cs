using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Studio.Application.Common;

namespace Studio.Infrastructure.Persistence.Context;

public partial class StudioUnitOfWork(StudioDbContext studioDbContext)
    : IStudioUnitOfWork
{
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
            Console.WriteLine(e);
            //If you want to do something
            return Result.Failed(e.Message);
        }
        catch (DbUpdateException e)
        {
            Console.WriteLine(e);
            if (e.InnerException != null)
                Console.WriteLine(e.InnerException);
            return Result.Failed(e.Message);
        }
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
    public void ChangeValues<T>(T oldEntry, T newEntry)
    {
        _context.Entry(oldEntry!).CurrentValues.SetValues(newEntry!);
    }
}