using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Studio.Application.Common;

namespace Studio.Infrastructure.Persistence.Context;

public partial class StudioUnitOfWork(StudioDbContext studioDbContext)
    : IStudioUnitOfWork
{
    private readonly StudioDbContext _context = studioDbContext;

    public async Task<Result> SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _context.SaveChangesAsync(cancellationToken);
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

    public Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken)
    {
        return _context.Database.BeginTransactionAsync(cancellationToken);
    }

    public void UseTenant(int tenantId)
    {
        _context.UseTenant(tenantId);
    }
}