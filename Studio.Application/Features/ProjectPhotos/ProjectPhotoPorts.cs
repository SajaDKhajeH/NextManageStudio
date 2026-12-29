using Studio.Domain.Entities;
using Studio.Domain.Entities.Projects;

namespace Studio.Application.Features.ProjectPhotos;

/// <summary>How to reach one studio's host. Holds the plain password: never log or return it.</summary>
public sealed record StorageConnection(int TenantId, string Host, int Port, string UserName, string Password, string Folder, bool UseTls)
{
    /// <summary>Every file of the studio is under its own folder, whatever host and folder were entered.</summary>
    public string Root => $"{(Folder.Length == 0 ? "" : "/" + Folder)}/studio-{TenantId}";

    public override string ToString() => $"tenant {TenantId} at {Host}:{Port}";
}

/// <summary>Files on a studio's host. Paths are relative to <see cref="StorageConnection.Root"/>. Nothing here throws for an unreachable host.</summary>
public interface ITenantFileStorage
{
    /// <summary>Writes, reads and deletes a test file, and closes the folder to web visitors where the host allows it.</summary>
    Task<Result> CheckAsync(StorageConnection connection, CancellationToken ct);
    Task<bool> WriteAsync(StorageConnection connection, string path, byte[] content, CancellationToken ct);
    /// <summary><c>null</c> when the file is missing or the host does not answer.</summary>
    Task<byte[]> ReadAsync(StorageConnection connection, string path, bool cache, CancellationToken ct);
    /// <summary>True also when the file was not there.</summary>
    Task<bool> DeleteAsync(StorageConnection connection, string path, CancellationToken ct);
}

/// <summary>Encrypts the password of a studio's host.</summary>
public interface IStorageSecretProtector
{
    string Protect(string password);
    /// <summary><c>null</c> when it cannot be read any more.</summary>
    string Unprotect(string protectedPassword);
}

/// <summary>Photos and storage of the current studio; every query goes through the tenant filter unless its name says otherwise.</summary>
public interface IProjectPhotoStore
{
    Task<TenantStorage> StorageAsync(CancellationToken ct);
    Task<bool> AccountUsedByAnotherTenantAsync(int tenantId, string host, string userName, CancellationToken ct);
    /// <summary>Bytes in use or held by running uploads.</summary>
    Task<long> UsedBytesAsync(CancellationToken ct);
    Task<int> CountAsync(CancellationToken ct);
    /// <summary>Uploads that never finished.</summary>
    Task<List<ProjectPhotoFile>> StaleAsync(DateTime reservedBeforeUtc, CancellationToken ct);
    Task<ProjectPhotoFile> FindByCodeAsync(long projectId, string code, CancellationToken ct);
    Task<ProjectPhotoFile> FindAsync(long id, CancellationToken ct);
    Task<ProjectPhotoFile> FindReadyAsync(long id, CancellationToken ct);
    /// <summary>Finished photos of a project, by code.</summary>
    Task<List<ProjectPhotoFile>> OfProjectAsync(long projectId, CancellationToken ct);
    Task<bool> AnyOfProjectAsync(long projectId, CancellationToken ct);
    /// <summary>Finished photos of a family's projects.</summary>
    Task<List<ProjectPhotoFile>> OfFamilyAsync(long familyId, CancellationToken ct);
    Task<Dictionary<long, int>> CountsOfFamilyAsync(long familyId, CancellationToken ct);
    void Add(TenantStorage storage);
    void Add(ProjectPhotoFile photo);
    void Remove(ProjectPhotoFile photo);
}
