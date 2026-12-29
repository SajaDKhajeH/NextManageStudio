using System.Text.RegularExpressions;
using FluentValidation;
using Studio.Application.Common.Interfaces;
using Studio.Domain.Entities;

namespace Studio.Application.Features.ProjectPhotos;

/// <summary>A studio's photo space, for the platform admin. The password is never returned.</summary>
public class TenantStorageDto
{
    public bool Configured { get; set; }
    public string Host { get; set; } = "";
    public int Port { get; set; } = 21;
    public string UserName { get; set; } = "";
    public string Folder { get; set; } = "";
    public bool UseTls { get; set; } = true;
    public int QuotaMb { get; set; } = 5 * 1024;
    public int MaxPhotoKb { get; set; } = 1024;
    public long UsedBytes { get; set; }
    public int PhotoCount { get; set; }
}

public sealed record GetTenantStorageQuery(int TenantId) : IRequest<Result<TenantStorageDto>>;

public sealed class GetTenantStorageQueryHandler(IStudioUnitOfWork uow, IProjectPhotoStore store)
    : IRequestHandler<GetTenantStorageQuery, Result<TenantStorageDto>>
{
    public async Task<Result<TenantStorageDto>> Handle(GetTenantStorageQuery request, CancellationToken ct)
    {
        if (!await uow.Tenants.AnyAsync(x => x.Id == request.TenantId, ct))
            return Result<TenantStorageDto>.NotFound("مشتری یافت نشد");
        uow.UseTenant(request.TenantId); // the request runs on the platform admin's own domain

        var dto = new TenantStorageDto { UsedBytes = await store.UsedBytesAsync(ct), PhotoCount = await store.CountAsync(ct) };
        if (await store.StorageAsync(ct) is { } row)
        {
            (dto.Configured, dto.Host, dto.Port, dto.UserName, dto.Folder, dto.UseTls) = (true, row.Host, row.Port, row.UserName, row.Folder, row.UseTls);
            (dto.QuotaMb, dto.MaxPhotoKb) = ((int)(row.QuotaBytes / 1024 / 1024), row.MaxPhotoBytes / 1024);
        }
        return Result<TenantStorageDto>.Ok(dto);
    }
}

/// <summary>
/// Saves the host only after a file could be written, read and deleted there. An empty <paramref name="Password"/> keeps the
/// stored one. <paramref name="Moved"/>: the admin has copied the studio's existing photos to the new place.
/// </summary>
public sealed record SaveTenantStorageCommand(
    int TenantId, string Host, int Port, string UserName, string Password, string Folder, bool UseTls, int QuotaMb, int MaxPhotoKb, bool Moved)
    : IRequest<Result>
{
    // The generated text of a record would put the password in any log line that prints the command.
    public override string ToString() => $"{nameof(SaveTenantStorageCommand)} {{ TenantId = {TenantId}, Host = {Host} }}";
}

public sealed partial class SaveTenantStorageCommandValidator : AbstractValidator<SaveTenantStorageCommand>
{
    public const int MaxQuotaMb = 2_000_000; // about 2 TB

    public SaveTenantStorageCommandValidator()
    {
        RuleFor(x => x.Host).Must(h => HostPattern().IsMatch(h?.Trim() ?? "")).WithMessage("نشانی هاست را بدون //:ftp و بدون / بنویسید")
            .MaximumLength(TenantStorage.HostMaxLength).WithMessage("نشانی هاست طولانی است");
        RuleFor(x => x.Port).InclusiveBetween(1, 65535).WithMessage("پورت معتبر نیست");
        RuleFor(x => x.UserName).Must(u => !string.IsNullOrWhiteSpace(u) && !u.Any(char.IsControl)).WithMessage("نام کاربری FTP را وارد کنید")
            .MaximumLength(TenantStorage.UserNameMaxLength).WithMessage("نام کاربری طولانی است");
        RuleFor(x => x.Password).Must(p => p == null || p.Length <= 200 && !p.Any(char.IsControl)).WithMessage("رمز FTP معتبر نیست");
        RuleFor(x => x.Folder).Must(f => FolderPattern().IsMatch(Clean(f))).WithMessage("پوشه فقط با حروف و اعداد انگلیسی، خط تیره، نقطه و / نوشته می‌شود")
            .MaximumLength(TenantStorage.FolderMaxLength).WithMessage("نام پوشه طولانی است");
        RuleFor(x => x.QuotaMb).InclusiveBetween(1, MaxQuotaMb).WithMessage("سقف فضا معتبر نیست");
        RuleFor(x => x.MaxPhotoKb).InclusiveBetween(100, ProjectPhotoRules.MaxPhotoBytesLimit / 1024).WithMessage("سقف حجم هر عکس باید بین ۱۰۰ و ۵۱۲۰ کیلوبایت باشد");
    }

    public static string Clean(string folder) => (folder ?? "").Trim().Trim('/');

    [GeneratedRegex(@"^[A-Za-z0-9]([A-Za-z0-9.\-]*[A-Za-z0-9])?$")]
    private static partial Regex HostPattern();

    /// <summary>Names of letters, digits, <c>_ . -</c>; no part made of dots only.</summary>
    [GeneratedRegex(@"^$|^(?!\.+(/|$))[A-Za-z0-9_.\-]+(/(?!\.+(/|$))[A-Za-z0-9_.\-]+)*$")]
    private static partial Regex FolderPattern();
}

public sealed class SaveTenantStorageCommandHandler(
    IStudioUnitOfWork uow, IProjectPhotoStore store, ITenantFileStorage files, IStorageSecretProtector secrets, TimeProvider clock)
    : IRequestHandler<SaveTenantStorageCommand, Result>
{
    public const string AccountTaken = "این حساب FTP برای آتلیه دیگری ثبت شده است. برای هر آتلیه یک حساب جدا بسازید";
    public const string PasswordNeeded = "رمز FTP را وارد کنید";

    public async Task<Result> Handle(SaveTenantStorageCommand request, CancellationToken ct)
    {
        if (!await uow.Tenants.AnyAsync(x => x.Id == request.TenantId, ct))
            return Result.NotFound("مشتری یافت نشد");
        uow.UseTenant(request.TenantId);

        var host = request.Host.Trim().ToLowerInvariant();
        var userName = request.UserName.Trim();
        var folder = SaveTenantStorageCommandValidator.Clean(request.Folder);
        var row = await store.StorageAsync(ct);

        if (await store.AccountUsedByAnotherTenantAsync(request.TenantId, host, userName, ct))
            return Result.Conflict(AccountTaken);

        var samePlace = row != null && row.Host == host && row.UserName == userName && row.Folder == folder;
        if (row != null && !samePlace && !request.Moved && await store.CountAsync(ct) is > 0 and var count)
            return Result.Conflict($"{count} عکس روی هاست قبلی است. اول پوشه studio-{request.TenantId} را به جای تازه کپی کنید و بعد گزینه «عکس‌ها را منتقل کرده‌ام» را بزنید");

        // The stored password is sent only where it was entered for.
        var sameAccount = row != null && row.Host == host && row.Port == request.Port && row.UserName == userName;
        var password = string.IsNullOrEmpty(request.Password) ? sameAccount ? secrets.Unprotect(row.PasswordProtected) : null : request.Password;
        if (password == null)
            return Result.Invalid(PasswordNeeded);

        if (!sameAccount || !samePlace || row.UseTls != request.UseTls || !string.IsNullOrEmpty(request.Password))
        {
            var works = await files.CheckAsync(new StorageConnection(request.TenantId, host, request.Port, userName, password, folder, request.UseTls), ct);
            if (!works.Success)
                return works;
        }

        if (row == null)
            store.Add(row = new TenantStorage { TenantId = request.TenantId });
        (row.Host, row.Port, row.UserName, row.Folder, row.UseTls) = (host, request.Port, userName, folder, request.UseTls);
        if (!string.IsNullOrEmpty(request.Password))
            row.PasswordProtected = secrets.Protect(password);
        (row.QuotaBytes, row.MaxPhotoBytes, row.UpdatedAtUtc) = (request.QuotaMb * 1024L * 1024L, request.MaxPhotoKb * 1024, clock.GetUtcNow().UtcDateTime);
        var saved = await uow.SaveChangesAsync(ct);
        return saved.Success ? Result.Ok("هاست آزمایش و ذخیره شد") : saved;
    }
}
