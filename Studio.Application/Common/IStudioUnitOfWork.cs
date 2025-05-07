using Studio.Domain.Entities;

namespace Studio.Application.Common;

public interface IUnitOfWork : IDisposable, IAsyncDisposable
{
    /// <summary>
    /// Save all entities in to database.
    /// </summary>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    public Task<Result> SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface IStudioUnitOfWork : IUnitOfWork
{
    public DbSet<User> Users { get; }
    public DbSet<Domain.Entities.Role> Roles { get; }
}
