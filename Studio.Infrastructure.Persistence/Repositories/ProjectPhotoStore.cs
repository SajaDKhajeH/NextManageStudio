using Microsoft.EntityFrameworkCore;
using Studio.Application.Features.ProjectPhotos;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Projects;

namespace Studio.Infrastructure.Persistence.Repositories;

/// <inheritdoc cref="IProjectPhotoStore"/>
public sealed class ProjectPhotoStore(StudioDbContext db) : IProjectPhotoStore
{
    private DbSet<ProjectPhotoFile> Photos => db.Set<ProjectPhotoFile>();

    public Task<TenantStorage?> StorageAsync(CancellationToken ct) => db.Set<TenantStorage>().FirstOrDefaultAsync(ct);

    public Task<bool> AccountUsedByAnotherTenantAsync(int tenantId, string host, string userName, CancellationToken ct)
        => db.Set<TenantStorage>().IgnoreQueryFilters()
            .AnyAsync(x => x.TenantId != tenantId && x.Host == host && x.UserName == userName, ct);

    public async Task<long> UsedBytesAsync(CancellationToken ct)
        => await Photos.SumAsync(x => (long?)((long)x.Size + x.ThumbSize + x.ReservedBytes), ct) ?? 0;

    public Task<int> CountAsync(CancellationToken ct) => Photos.CountAsync(x => x.Ready, ct);

    public Task<List<ProjectPhotoFile>> StaleAsync(DateTime reservedBeforeUtc, CancellationToken ct)
        => Photos.Where(x => x.ReservedAtUtc != null && x.ReservedAtUtc < reservedBeforeUtc).ToListAsync(ct);

    public Task<ProjectPhotoFile?> FindByCodeAsync(long projectId, string code, CancellationToken ct)
        => Photos.FirstOrDefaultAsync(x => x.ProjectId == projectId && x.Code == code, ct);

    public Task<ProjectPhotoFile?> FindAsync(long id, CancellationToken ct) => Photos.FirstOrDefaultAsync(x => x.Id == id, ct);

    public Task<ProjectPhotoFile?> FindReadyAsync(long id, CancellationToken ct)
        => Photos.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id && x.Ready, ct);

    public Task<List<ProjectPhotoFile>> OfProjectAsync(long projectId, CancellationToken ct)
        => Photos.Where(x => x.ProjectId == projectId && x.Ready).OrderBy(x => x.Code).ThenBy(x => x.Id).ToListAsync(ct);

    public Task<bool> AnyOfProjectAsync(long projectId, CancellationToken ct) => Photos.AnyAsync(x => x.ProjectId == projectId, ct);

    public Task<List<ProjectPhotoFile>> OfFamilyAsync(long familyId, CancellationToken ct)
        => Photos.AsNoTracking().Where(x => x.Project.FamilyId == familyId && x.Ready).OrderBy(x => x.Code).ThenBy(x => x.Id).ToListAsync(ct);

    public Task<Dictionary<long, int>> CountsOfFamilyAsync(long familyId, CancellationToken ct)
        => Photos.Where(x => x.Project.FamilyId == familyId && x.Ready).GroupBy(x => x.ProjectId)
            .Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count, ct);

    public void Add(TenantStorage storage) => db.Set<TenantStorage>().Add(storage);
    public void Add(ProjectPhotoFile photo) => Photos.Add(photo);
    public void Remove(ProjectPhotoFile photo) => Photos.Remove(photo);
}
