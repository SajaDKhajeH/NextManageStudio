using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Alerts;
using Studio.Application.Features.Projects;
using Studio.Application.Features.TenantFeatures;
using Studio.Domain.Entities.Projects;
using Studio.Shared.Constants;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.ProjectPhotos;

public class ProjectPhotoDto
{
    public long Id { get; set; }
    public string Code { get; set; }
    public int Size { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    public string UploadedAt { get; set; }
    /// <summary><c>none</c> | <c>approved</c> | <c>changes</c></summary>
    public string Decision { get; set; }
    public string Note { get; set; }
    public string DecidedAt { get; set; }
    public long Version { get; set; }

    internal static ProjectPhotoDto From(ProjectPhotoFile x) => new()
    {
        Id = x.Id, Code = x.Code, Size = x.Size, Width = x.Width, Height = x.Height, UploadedAt = Moment(x.UploadedAtUtc),
        Decision = PhotoDecisionNames.Of(x.Decision), Note = x.CustomerNote, DecidedAt = x.DecidedAtUtc is { } at ? Moment(at) : null,
        Version = ProjectPhotoRules.VersionOf(x)
    };

    private static string Moment(DateTime utc) => AlertTime.ToTehran(utc).ToShamsiWithTime();
}

public static class PhotoDecisionNames
{
    public static string Of(PhotoDecision decision) => decision switch
    {
        PhotoDecision.Approved => "approved",
        PhotoDecision.ChangesRequested => "changes",
        _ => "none"
    };
}

public class ProjectPhotosDto
{
    /// <summary>The studio has the module or already keeps photos: otherwise the page shows nothing about photos.</summary>
    public bool Visible { get; set; }
    public bool CanUpload { get; set; }
    /// <summary>Why uploading is closed.</summary>
    public string Blocked { get; set; }
    public long UsedBytes { get; set; }
    public long QuotaBytes { get; set; }
    public int MaxPhotoBytes { get; set; }
    public int MaxSide { get; set; } = ProjectPhotoRules.MaxSide;
    /// <summary>The customer owes money and sees the photos only after settling.</summary>
    public bool CustomerLocked { get; set; }
    public List<ProjectPhotoDto> Photos { get; set; } = [];
}

/// <summary>Photos of one project for the staff, with what the customer said.</summary>
public sealed record GetProjectPhotosQuery(long ProjectId) : IRequest<Result<ProjectPhotosDto>>;

public sealed class GetProjectPhotosQueryHandler(IStudioUnitOfWork uow, IProjectPhotoStore store, IProjectAccessService access)
    : IRequestHandler<GetProjectPhotosQuery, Result<ProjectPhotosDto>>
{
    public const string NotConfigured = "هاست عکس‌های مجموعه هنوز ثبت نشده است. با پشتیبانی تماس بگیرید";

    public async Task<Result<ProjectPhotosDto>> Handle(GetProjectPhotosQuery request, CancellationToken ct)
    {
        var allowed = await access.CanAccessProjectAsync(request.ProjectId, ct);
        if (!allowed.Success)
            return Result<ProjectPhotosDto>.Failed(allowed.ErrorType, allowed.Message);

        var enabled = await TenantFeatureStore.IsEnabledAsync(uow, TenantFeatureKeys.PhotoUpload, ct);
        var storage = await store.StorageAsync(ct);
        var photos = await store.OfProjectAsync(request.ProjectId, ct);
        var familyId = await uow.Projects.Where(x => x.Id == request.ProjectId).Select(x => x.FamilyId).FirstAsync(ct);
        return Result<ProjectPhotosDto>.Ok(new ProjectPhotosDto
        {
            Visible = enabled || photos.Count > 0,
            CanUpload = enabled && storage != null,
            Blocked = !enabled ? TenantFeatureStore.UnavailableMessage : storage == null ? NotConfigured : null,
            UsedBytes = await store.UsedBytesAsync(ct),
            QuotaBytes = storage?.QuotaBytes ?? 0,
            MaxPhotoBytes = storage?.MaxPhotoBytes ?? 0,
            CustomerLocked = await CustomerPhotoGate.IsLockedAsync(uow, familyId, ct),
            Photos = photos.Select(ProjectPhotoDto.From).ToList()
        });
    }
}

public sealed record GetProjectPhotoImageQuery(long Id, bool Full) : IRequest<byte[]>;

public sealed class GetProjectPhotoImageQueryHandler(
    IProjectPhotoStore store, IProjectAccessService access, ITenantFileStorage files, IStorageSecretProtector secrets)
    : IRequestHandler<GetProjectPhotoImageQuery, byte[]>
{
    public async Task<byte[]> Handle(GetProjectPhotoImageQuery request, CancellationToken ct)
    {
        var photo = await store.FindReadyAsync(request.Id, ct);
        if (photo == null || !(await access.CanAccessProjectAsync(photo.ProjectId, ct)).Success
            || await StudioStorage.CurrentAsync(store, secrets, ct) is not { } connection)
            return null;
        return await files.ReadAsync(connection, ProjectPhotoRules.PathOf(photo, !request.Full), cache: !request.Full, ct);
    }
}

/// <summary>One light photo and its thumbnail. <paramref name="Replace"/>: put it in place of the photo with the same code.</summary>
public sealed record UploadProjectPhotoCommand(long ProjectId, string FileName, bool Replace, byte[] Photo, byte[] Thumb)
    : IRequest<Result<ProjectPhotoDto>>;

public sealed class UploadProjectPhotoCommandHandler(
    IStudioUnitOfWork uow, IProjectPhotoStore store, IProjectAccessService access, ITenantFileStorage files, IStorageSecretProtector secrets,
    ICurrentUserService currentUser, ICurrentTenantService tenant, TimeProvider clock)
    : IRequestHandler<UploadProjectPhotoCommand, Result<ProjectPhotoDto>>
{
    public const string QuotaFull = "فضای عکس مجموعه پر شده است. عکس‌های قدیمی را حذف کنید یا فضای بیشتری بخرید";
    public const string CodeTaken = "عکسی با همین کد در این پروژه هست";
    public const string HostFailed = "عکس روی هاست ذخیره نشد. کمی بعد دوباره تلاش کنید";
    private static readonly TimeSpan UploadLimit = TimeSpan.FromMinutes(10);

    private DateTime Now
    {
        get
        {
            var now = clock.GetUtcNow().UtcDateTime;
            return now.AddTicks(-(now.Ticks % TimeSpan.TicksPerMillisecond)); // the precision of the column
        }
    }

    public async Task<Result<ProjectPhotoDto>> Handle(UploadProjectPhotoCommand request, CancellationToken ct)
    {
        static Result<ProjectPhotoDto> Refuse(Result reason) => Result<ProjectPhotoDto>.Failed(reason.ErrorType, reason.Message);

        var allowed = await access.CanAccessProjectAsync(request.ProjectId, ct);
        if (!allowed.Success)
            return Refuse(allowed);
        if (!await TenantFeatureStore.IsEnabledAsync(uow, TenantFeatureKeys.PhotoUpload, ct))
            return Refuse(Result.Forbidden(TenantFeatureStore.UnavailableMessage));
        var storage = await store.StorageAsync(ct);
        if (StudioStorage.Connect(storage, secrets) is not { } connection)
            return Refuse(Result.Conflict(GetProjectPhotosQueryHandler.NotConfigured));

        var code = ProjectPhotoRules.CodeOf(request.FileName);
        if (code.Length == 0)
            return Refuse(Result.Invalid("نام فایل عکس خالی است"));
        var valid = ProjectPhotoRules.Check(request.Photo, request.Thumb, storage.MaxPhotoBytes, out var size);
        if (!valid.Success)
            return Refuse(valid);

        // Space and code are held first, under a lock, so uploads running side by side cannot pass the limit together.
        // The host is slow: nothing is locked while the files are sent.
        var key = Guid.NewGuid();
        ProjectPhotoFile photo = null;
        List<ProjectPhotoFile> abandoned = [];
        var held = await uow.ExecuteInTransactionAsync(async token =>
        {
            await uow.AcquireExclusiveLockAsync($"project-photos:{tenant.CurrentTenant.TenantId}", token);
            foreach (var stale in await store.StaleAsync(Now - UploadLimit, token))
            {
                stale.ReservedBytes = 0;
                stale.ReservedAtUtc = null;
                if (stale.Ready)
                    continue;
                store.Remove(stale);
                abandoned.Add(stale);
            }
            if (abandoned.Count > 0)
                await uow.SaveChangesAsync(token);

            photo = await store.FindByCodeAsync(request.ProjectId, code, token);
            if (photo is { Ready: false } or { ReservedAtUtc: not null })
                return Result.Conflict("همین عکس الان در حال آپلود است");
            if (photo != null && !request.Replace)
                return Result.Conflict(CodeTaken);

            var bytes = request.Photo.Length + request.Thumb.Length;
            var freed = photo == null ? 0 : photo.Size + photo.ThumbSize;
            if (await store.UsedBytesAsync(token) - freed + bytes > storage.QuotaBytes)
                return Result.Conflict(QuotaFull);

            if (photo == null)
                store.Add(photo = new ProjectPhotoFile { ProjectId = request.ProjectId, Code = code, Key = key, UploadedAtUtc = Now, UploadedById = currentUser.UserId });
            photo.ReservedBytes = Math.Max(0, bytes - freed);
            photo.ReservedAtUtc = Now;
            return await uow.SaveChangesAsync(token);
        }, ct);
        if (!held.Success)
            return Refuse(held);

        var oldKey = photo.Ready ? photo.Key : (Guid?)null;
        var stored = false;
        try
        {
            stored = await files.WriteAsync(connection, ProjectPhotoRules.PathOf(request.ProjectId, key, thumb: true), request.Thumb, ct)
                     && await files.WriteAsync(connection, ProjectPhotoRules.PathOf(request.ProjectId, key, thumb: false), request.Photo, ct);
            if (stored)
            {
                photo.Key = key;
                (photo.Size, photo.ThumbSize, photo.Width, photo.Height) = (request.Photo.Length, request.Thumb.Length, size.Width, size.Height);
                (photo.Ready, photo.ReservedBytes, photo.ReservedAtUtc) = (true, 0, null);
                (photo.UploadedAtUtc, photo.UploadedById) = (Now, currentUser.UserId);
                // A new version: the customer looks at it again.
                (photo.Decision, photo.CustomerNote, photo.DecidedAtUtc, photo.DecidedById) = (PhotoDecision.None, null, null, null);
                stored = (await uow.SaveChangesAsync(CancellationToken.None)).Success;
            }
        }
        finally
        {
            // Also when the browser went away in the middle.
            if (!stored)
                await ReleaseAsync(photo.Id, oldKey == null);
        }
        if (!stored)
        {
            await DeleteFilesAsync(connection, request.ProjectId, key);
            return Refuse(Result.Failed(HostFailed));
        }

        if (oldKey is { } old)
            await DeleteFilesAsync(connection, request.ProjectId, old);
        foreach (var file in abandoned)
            await DeleteFilesAsync(connection, file.ProjectId, file.Key);
        return Result<ProjectPhotoDto>.Ok(ProjectPhotoDto.From(photo));
    }

    private async Task ReleaseAsync(long id, bool isNew)
    {
        uow.DiscardPendingChanges();
        var row = await store.FindAsync(id, CancellationToken.None);
        if (row == null)
            return;
        if (isNew)
            store.Remove(row);
        (row.ReservedBytes, row.ReservedAtUtc) = (0, null);
        await uow.SaveChangesAsync(CancellationToken.None);
    }

    private async Task DeleteFilesAsync(StorageConnection connection, long projectId, Guid key)
    {
        await files.DeleteAsync(connection, ProjectPhotoRules.PathOf(projectId, key, thumb: false), CancellationToken.None);
        await files.DeleteAsync(connection, ProjectPhotoRules.PathOf(projectId, key, thumb: true), CancellationToken.None);
    }
}

public sealed record DeleteProjectPhotosCommand(long ProjectId, List<long> Ids) : IRequest<Result>;

public sealed class DeleteProjectPhotosCommandHandler(
    IStudioUnitOfWork uow, IProjectPhotoStore store, IProjectAccessService access, ITenantFileStorage files, IStorageSecretProtector secrets)
    : IRequestHandler<DeleteProjectPhotosCommand, Result>
{
    public async Task<Result> Handle(DeleteProjectPhotosCommand request, CancellationToken ct)
    {
        var allowed = await access.CanAccessProjectAsync(request.ProjectId, ct);
        if (!allowed.Success)
            return allowed;
        var ids = (request.Ids ?? []).ToHashSet();
        var photos = (await store.OfProjectAsync(request.ProjectId, ct)).Where(x => ids.Contains(x.Id)).ToList();
        if (photos.Count == 0)
            return Result.NotFound("عکسی برای حذف پیدا نشد");
        if (await StudioStorage.CurrentAsync(store, secrets, ct) is not { } connection)
            return Result.Conflict(GetProjectPhotosQueryHandler.NotConfigured);

        // A row goes only after its files did: otherwise they would stay on the host with nobody knowing about them.
        var deleted = 0;
        foreach (var photo in photos)
        {
            if (!await files.DeleteAsync(connection, ProjectPhotoRules.PathOf(photo, thumb: false), ct)
                || !await files.DeleteAsync(connection, ProjectPhotoRules.PathOf(photo, thumb: true), ct))
                break;
            store.Remove(photo);
            var saved = await uow.SaveChangesAsync(ct);
            if (!saved.Success)
                return saved;
            deleted++;
        }
        return deleted == photos.Count ? Result.Ok("عکس‌ها حذف شدند")
            : Result.Failed($"هاست پاسخ نداد؛ {deleted} عکس از {photos.Count} عکس حذف شد. کمی بعد دوباره تلاش کنید");
    }
}
