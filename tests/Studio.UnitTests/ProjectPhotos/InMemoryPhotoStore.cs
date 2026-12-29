using Studio.Application.Features.ProjectPhotos;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Projects;

namespace Studio.UnitTests.ProjectPhotos;

/// <summary>Photos of one studio in a list.</summary>
internal sealed class InMemoryPhotoStore : IProjectPhotoStore
{
    public List<ProjectPhotoFile> Photos { get; } = [];
    public TenantStorage? Storage { get; set; }

    public Task<TenantStorage> StorageAsync(CancellationToken ct) => Task.FromResult(Storage!);
    public Task<bool> AccountUsedByAnotherTenantAsync(int tenantId, string host, string userName, CancellationToken ct) => Task.FromResult(false);
    public Task<long> UsedBytesAsync(CancellationToken ct) => Task.FromResult(Photos.Sum(x => (long)x.Size + x.ThumbSize + x.ReservedBytes));
    public Task<int> CountAsync(CancellationToken ct) => Task.FromResult(Photos.Count(x => x.Ready));
    public Task<List<ProjectPhotoFile>> StaleAsync(DateTime reservedBeforeUtc, CancellationToken ct)
        => Task.FromResult(Photos.Where(x => x.ReservedAtUtc < reservedBeforeUtc).ToList());
    public Task<ProjectPhotoFile> FindByCodeAsync(long projectId, string code, CancellationToken ct)
        => Task.FromResult(Photos.FirstOrDefault(x => x.ProjectId == projectId && x.Code == code)!);
    public Task<ProjectPhotoFile> FindAsync(long id, CancellationToken ct) => Task.FromResult(Photos.FirstOrDefault(x => x.Id == id)!);
    public Task<ProjectPhotoFile> FindReadyAsync(long id, CancellationToken ct) => Task.FromResult(Photos.FirstOrDefault(x => x.Id == id && x.Ready)!);
    public Task<List<ProjectPhotoFile>> OfProjectAsync(long projectId, CancellationToken ct)
        => Task.FromResult(Photos.Where(x => x.ProjectId == projectId && x.Ready).ToList());
    public Task<bool> AnyOfProjectAsync(long projectId, CancellationToken ct) => Task.FromResult(Photos.Any(x => x.ProjectId == projectId));
    public Task<List<ProjectPhotoFile>> OfFamilyAsync(long familyId, CancellationToken ct)
        => Task.FromResult(Photos.Where(x => x.Project.FamilyId == familyId && x.Ready).ToList());
    public Task<Dictionary<long, int>> CountsOfFamilyAsync(long familyId, CancellationToken ct)
        => Task.FromResult(Photos.Where(x => x.Project.FamilyId == familyId && x.Ready).GroupBy(x => x.ProjectId).ToDictionary(g => g.Key, g => g.Count()));
    public void Add(TenantStorage storage) => Storage = storage;
    public void Add(ProjectPhotoFile photo) => Photos.Add(photo);
    public void Remove(ProjectPhotoFile photo) => Photos.Remove(photo);
}
