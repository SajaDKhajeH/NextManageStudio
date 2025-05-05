using Microsoft.EntityFrameworkCore;
using Studio.Application.Common;

namespace Studio.Infrastructure.Persistence.Context;

public partial class ApplicationUnitOfWork(StudioDbContext studioDbContext)
    : IStudioUnitOfWork
{
    private readonly StudioDbContext _context = studioDbContext;

    public async Task<Result> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await _context.SaveChangesAsync(cancellationToken);
            return Result.Success();
        }
        catch (DbUpdateConcurrencyException e)
        {
            Console.WriteLine(e);
            //If you want to do something
            return Result.Failure(e.Message);
        }
        catch (DbUpdateException e)
        {
            Console.WriteLine(e);
            return Result.Failure(e.Message);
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
}