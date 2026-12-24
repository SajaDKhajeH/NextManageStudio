using FluentValidation;
using Studio.Application.Common.Interfaces;
using Studio.Domain.Entities.Help;

namespace Studio.Application.Features.Help;

// ---- Platform admin: write side. Versions are append-only; there is exactly one draft per page. ----

public record SaveHelpDraftCommand(string PageKey, HelpAudience Audience, string Title, string Category, int SortOrder, bool IsActive, HelpContent Content)
    : IRequest<Result<int>>;

public class SaveHelpDraftCommandValidator : AbstractValidator<SaveHelpDraftCommand>
{
    public SaveHelpDraftCommandValidator()
    {
        RuleFor(x => x.PageKey).Matches(HelpRules.PageKeyPattern).WithMessage(HelpRules.PageKeyMessage);
        RuleFor(x => x.Audience).IsInEnum().WithMessage("مخاطب معتبر نیست");
        RuleFor(x => x.Title).NotEmpty().WithMessage("عنوان را وارد کنید").MaximumLength(HelpPage.TitleMaxLength).WithMessage("عنوان بیش از ۲۰۰ نویسه است");
        RuleFor(x => x.Category).NotEmpty().WithMessage("دسته را وارد کنید").MaximumLength(HelpPage.CategoryMaxLength).WithMessage("دسته بیش از ۶۰ نویسه است");
        RuleFor(x => x.SortOrder).InclusiveBetween(0, 100_000).WithMessage("ترتیب معتبر نیست");
        RuleFor(x => x.Content).NotNull().WithMessage("محتوای آموزش خالی است");
    }
}

public class SaveHelpDraftCommandHandler(IStudioUnitOfWork uow, TimeProvider clock, ICurrentUserService user)
    : IRequestHandler<SaveHelpDraftCommand, Result<int>>
{
    public async Task<Result<int>> Handle(SaveHelpDraftCommand request, CancellationToken ct)
    {
        var (content, error) = HelpRules.Normalize(request.Content);
        if (error != null)
            return Result<int>.Invalid(error);
        var json = HelpContentSerializer.Serialize(content);
        var name = await user.GetFullNameAsync(ct);
        var now = clock.GetUtcNow().UtcDateTime;
        var versionNo = 0;

        var saved = await uow.ExecuteInTransactionAsync(async tct =>
        {
            await uow.AcquireExclusiveLockAsync(HelpRules.Lock, tct);
            var page = await uow.HelpPages.FirstOrDefaultAsync(p => p.PageKey == request.PageKey, tct);
            if (page == null)
            {
                page = new HelpPage { PageKey = request.PageKey };
                uow.HelpPages.Add(page);
            }
            page.Audience = request.Audience;
            page.Title = request.Title.Trim();
            page.Category = request.Category.Trim();
            page.SortOrder = request.SortOrder;
            page.IsActive = request.IsActive;
            if (page.Id == 0)
            {
                // Save the new page first so the version references a real id (also keeps the handler independent of EF relationship fix-up).
                var created = await uow.SaveChangesAsync(tct);
                if (!created.Success) return created;
            }

            var draft = page.Id == 0 ? null : await uow.HelpPageVersions.FirstOrDefaultAsync(v => v.HelpPageId == page.Id && v.Status == HelpVersionStatus.Draft, tct);
            if (draft == null)
            {
                var max = page.Id == 0 ? 0 : await uow.HelpPageVersions.Where(v => v.HelpPageId == page.Id).Select(v => (int?)v.VersionNo).MaxAsync(tct) ?? 0;
                draft = new HelpPageVersion { HelpPageId = page.Id, VersionNo = max + 1, Status = HelpVersionStatus.Draft, CreatedAtUtc = now, CreatedByName = name };
                uow.HelpPageVersions.Add(draft);
            }
            draft.ContentJson = json;
            draft.ModifiedAtUtc = now;
            draft.ModifiedByName = name;
            versionNo = draft.VersionNo;
            return await uow.SaveChangesAsync(tct);
        }, ct);

        return saved.Success ? Result<int>.Ok(versionNo) : saved.Failed<int>();
    }
}

public record PublishHelpPageCommand(string PageKey) : IRequest<Result<int>>;

public class PublishHelpPageCommandValidator : AbstractValidator<PublishHelpPageCommand>
{
    public PublishHelpPageCommandValidator() => RuleFor(x => x.PageKey).Matches(HelpRules.PageKeyPattern).WithMessage(HelpRules.PageKeyMessage);
}

public class PublishHelpPageCommandHandler(IStudioUnitOfWork uow, TimeProvider clock, ICurrentUserService user)
    : IRequestHandler<PublishHelpPageCommand, Result<int>>
{
    public async Task<Result<int>> Handle(PublishHelpPageCommand request, CancellationToken ct)
    {
        var name = await user.GetFullNameAsync(ct);
        var now = clock.GetUtcNow().UtcDateTime;
        var versionNo = 0;
        string failure = null;
        var saved = await uow.ExecuteInTransactionAsync(async tct =>
        {
            await uow.AcquireExclusiveLockAsync(HelpRules.Lock, tct);
            var page = await uow.HelpPages.FirstOrDefaultAsync(p => p.PageKey == request.PageKey, tct);
            if (page == null) { failure = "صفحه پیدا نشد"; return Result.Ok(); }
            var versions = await uow.HelpPageVersions.Where(v => v.HelpPageId == page.Id && v.Status != HelpVersionStatus.Archived).ToListAsync(tct);
            var draft = versions.FirstOrDefault(v => v.Status == HelpVersionStatus.Draft);
            if (draft == null) { failure = "پیش‌نویسی برای انتشار وجود ندارد"; return Result.Ok(); }
            var (_, error) = HelpRules.Normalize(HelpContentSerializer.Deserialize(draft.ContentJson));
            if (error != null) { failure = error; return Result.Ok(); }
            foreach (var old in versions.Where(v => v.Status == HelpVersionStatus.Published))
                old.Status = HelpVersionStatus.Archived;
            // The filtered unique index allows one published row: archive first, then publish, in two saves inside one transaction.
            await uow.SaveChangesAsync(tct);
            draft.Status = HelpVersionStatus.Published;
            draft.PublishedAtUtc = now;
            draft.ModifiedAtUtc = now;
            draft.ModifiedByName = name;
            versionNo = draft.VersionNo;
            return await uow.SaveChangesAsync(tct);
        }, ct);
        if (failure != null)
            return Result<int>.Invalid(failure);
        return saved.Success ? Result<int>.Ok(versionNo) : saved.Failed<int>();
    }
}

public record RestoreHelpVersionCommand(string PageKey, int VersionNo) : IRequest<Result<int>>;

public class RestoreHelpVersionCommandValidator : AbstractValidator<RestoreHelpVersionCommand>
{
    public RestoreHelpVersionCommandValidator()
    {
        RuleFor(x => x.PageKey).Matches(HelpRules.PageKeyPattern).WithMessage(HelpRules.PageKeyMessage);
        RuleFor(x => x.VersionNo).GreaterThan(0).WithMessage("شماره نسخه معتبر نیست");
    }
}

/// <summary>Copies an old version into the draft (a new version number); nothing is overwritten, publishing stays a separate step.</summary>
public class RestoreHelpVersionCommandHandler(IStudioUnitOfWork uow, TimeProvider clock, ICurrentUserService user)
    : IRequestHandler<RestoreHelpVersionCommand, Result<int>>
{
    public async Task<Result<int>> Handle(RestoreHelpVersionCommand request, CancellationToken ct)
    {
        var name = await user.GetFullNameAsync(ct);
        var now = clock.GetUtcNow().UtcDateTime;
        var versionNo = 0;
        string failure = null;
        var saved = await uow.ExecuteInTransactionAsync(async tct =>
        {
            await uow.AcquireExclusiveLockAsync(HelpRules.Lock, tct);
            var page = await uow.HelpPages.FirstOrDefaultAsync(p => p.PageKey == request.PageKey, tct);
            if (page == null) { failure = "صفحه پیدا نشد"; return Result.Ok(); }
            var versions = await uow.HelpPageVersions.Where(v => v.HelpPageId == page.Id).ToListAsync(tct);
            var source = versions.FirstOrDefault(v => v.VersionNo == request.VersionNo);
            if (source == null) { failure = "نسخه پیدا نشد"; return Result.Ok(); }
            var draft = versions.FirstOrDefault(v => v.Status == HelpVersionStatus.Draft);
            if (draft == null)
            {
                draft = new HelpPageVersion { HelpPageId = page.Id, VersionNo = versions.Max(v => v.VersionNo) + 1, Status = HelpVersionStatus.Draft, CreatedAtUtc = now, CreatedByName = name };
                uow.HelpPageVersions.Add(draft);
            }
            draft.ContentJson = source.ContentJson;
            draft.RestoredFromVersionNo = source.VersionNo;
            draft.ModifiedAtUtc = now;
            draft.ModifiedByName = name;
            versionNo = draft.VersionNo;
            return await uow.SaveChangesAsync(tct);
        }, ct);
        if (failure != null)
            return Result<int>.Invalid(failure);
        return saved.Success ? Result<int>.Ok(versionNo) : saved.Failed<int>();
    }
}

public record HelpOrderItem(string PageKey, int SortOrder);

public record ReorderHelpPagesCommand(List<HelpOrderItem> Items) : IRequest<Result>;

public class ReorderHelpPagesCommandValidator : AbstractValidator<ReorderHelpPagesCommand>
{
    public ReorderHelpPagesCommandValidator()
    {
        RuleFor(x => x.Items).NotEmpty().WithMessage("موردی برای مرتب‌سازی نیست").Must(x => x == null || x.Count <= 500).WithMessage("تعداد موارد بیش از حد مجاز است");
        RuleForEach(x => x.Items).ChildRules(i =>
        {
            i.RuleFor(y => y.PageKey).Matches(HelpRules.PageKeyPattern).WithMessage(HelpRules.PageKeyMessage);
            i.RuleFor(y => y.SortOrder).InclusiveBetween(0, 100_000).WithMessage("ترتیب معتبر نیست");
        });
    }
}

public class ReorderHelpPagesCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<ReorderHelpPagesCommand, Result>
{
    public async Task<Result> Handle(ReorderHelpPagesCommand request, CancellationToken ct)
    {
        var keys = request.Items.Select(x => x.PageKey).Distinct().ToList();
        var pages = await uow.HelpPages.Where(p => keys.Contains(p.PageKey)).ToListAsync(ct);
        foreach (var p in pages)
            p.SortOrder = request.Items.Last(x => x.PageKey == p.PageKey).SortOrder;
        return await uow.SaveChangesAsync(ct);
    }
}

public record UploadHelpImageCommand(string FileName, byte[] Data) : IRequest<Result<string>>;

public class UploadHelpImageCommandValidator : AbstractValidator<UploadHelpImageCommand>
{
    public UploadHelpImageCommandValidator()
    {
        RuleFor(x => x.Data).NotEmpty().WithMessage("فایل خالی است")
            .Must(d => d == null || d.Length <= HelpImage.MaxBytes).WithMessage("حجم تصویر بیش از ۲ مگابایت است");
        RuleFor(x => x.FileName).MaximumLength(200).WithMessage("نام فایل طولانی است");
    }
}

public class UploadHelpImageCommandHandler(IStudioUnitOfWork uow, TimeProvider clock, ICurrentUserService user)
    : IRequestHandler<UploadHelpImageCommand, Result<string>>
{
    public async Task<Result<string>> Handle(UploadHelpImageCommand request, CancellationToken ct)
    {
        // The type comes from the file's own bytes, never from the name or the client-sent content type.
        var type = Sniff(request.Data);
        if (type == null)
            return Result<string>.Invalid("فقط تصویر PNG یا JPG پذیرفته می‌شود");
        var image = new HelpImage
        {
            FileName = SafeName(request.FileName, type),
            ContentType = type,
            Data = request.Data,
            CreatedAtUtc = clock.GetUtcNow().UtcDateTime,
            CreatedByName = await user.GetFullNameAsync(ct)
        };
        uow.HelpImages.Add(image);
        var saved = await uow.SaveChangesAsync(ct);
        return saved.Success ? Result<string>.Ok(image.Key.ToString("D")) : saved.Failed<string>();
    }

    internal static string Sniff(byte[] d)
    {
        if (d == null || d.Length < 12) return null;
        if (d[0] == 0x89 && d[1] == 0x50 && d[2] == 0x4E && d[3] == 0x47 && d[4] == 0x0D && d[5] == 0x0A && d[6] == 0x1A && d[7] == 0x0A) return "image/png";
        if (d[0] == 0xFF && d[1] == 0xD8 && d[2] == 0xFF) return "image/jpeg";
        return null;
    }

    private static string SafeName(string name, string type)
    {
        var baseName = Path.GetFileNameWithoutExtension(name ?? "") ?? "";
        var clean = new string(baseName.Where(ch => char.IsLetterOrDigit(ch) || ch is '-' or '_').ToArray());
        if (clean.Length == 0) clean = "image";
        if (clean.Length > 80) clean = clean[..80];
        return clean + (type == "image/png" ? ".png" : ".jpg");
    }
}