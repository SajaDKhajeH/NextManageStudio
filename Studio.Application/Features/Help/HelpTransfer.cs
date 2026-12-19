using FluentValidation;
using Studio.Application.Common.Interfaces;
using Studio.Domain.Entities.Help;

namespace Studio.Application.Features.Help;

// ---- Export / import: backup and moving tutorials between servers (stage → production). ----

public class HelpExportPage
{
    public string PageKey { get; set; }
    public HelpAudience Audience { get; set; }
    public string Title { get; set; }
    public string Category { get; set; }
    public int SortOrder { get; set; }
    public bool IsActive { get; set; }
    /// <summary>Published content when there is one, otherwise the draft.</summary>
    public HelpContent Content { get; set; }
    public bool Published { get; set; }
}

public class HelpExportImage
{
    public string Key { get; set; }
    public string FileName { get; set; }
    public string ContentType { get; set; }
    public string DataBase64 { get; set; }
}

public class HelpExportFile
{
    public int Format { get; set; } = 1;
    public List<HelpExportPage> Pages { get; set; } = [];
    public List<HelpExportImage> Images { get; set; } = [];
}

public record ExportHelpQuery : IRequest<Result<HelpExportFile>>;

public class ExportHelpQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<ExportHelpQuery, Result<HelpExportFile>>
{
    public async Task<Result<HelpExportFile>> Handle(ExportHelpQuery request, CancellationToken ct)
    {
        var pages = await uow.HelpPages.AsNoTracking().OrderBy(p => p.Category).ThenBy(p => p.SortOrder).ToListAsync(ct);
        var versions = await uow.HelpPageVersions.AsNoTracking().Where(v => v.Status != HelpVersionStatus.Archived).ToListAsync(ct);
        var file = new HelpExportFile();
        var used = new HashSet<string>();
        foreach (var p in pages)
        {
            var v = versions.FirstOrDefault(x => x.HelpPageId == p.Id && x.Status == HelpVersionStatus.Published)
                    ?? versions.FirstOrDefault(x => x.HelpPageId == p.Id && x.Status == HelpVersionStatus.Draft);
            if (v == null) continue;
            var content = HelpContentSerializer.Deserialize(v.ContentJson);
            foreach (var s in content.Steps.Where(s => !string.IsNullOrEmpty(s.ImageKey))) used.Add(s.ImageKey);
            file.Pages.Add(new HelpExportPage { PageKey = p.PageKey, Audience = p.Audience, Title = p.Title, Category = p.Category, SortOrder = p.SortOrder, IsActive = p.IsActive, Content = content, Published = v.Status == HelpVersionStatus.Published });
        }
        var keys = used.Select(k => Guid.TryParse(k, out var g) ? g : (Guid?)null).Where(g => g != null).Select(g => g.Value).ToList();
        var images = await uow.HelpImages.AsNoTracking().Where(i => keys.Contains(i.Key)).ToListAsync(ct);
        file.Images = images.Select(i => new HelpExportImage { Key = i.Key.ToString("D"), FileName = i.FileName, ContentType = i.ContentType, DataBase64 = Convert.ToBase64String(i.Data) }).ToList();
        return Result<HelpExportFile>.Ok(file);
    }
}

/// <summary>Import never publishes by itself unless <c>Publish</c> is set; it never deletes pages that are not in the file.</summary>
public record ImportHelpCommand(HelpExportFile File, bool Publish) : IRequest<Result<ImportHelpSummary>>;

public record ImportHelpSummary(int Pages, int Images, int Published);

public class ImportHelpCommandValidator : AbstractValidator<ImportHelpCommand>
{
    public ImportHelpCommandValidator()
    {
        RuleFor(x => x.File).NotNull().WithMessage("فایل خالی است");
        RuleFor(x => x.File.Format).Equal(1).When(x => x.File != null).WithMessage("نسخهٔ فایل پشتیبانی نمی‌شود");
        RuleFor(x => x.File.Pages).Must(p => p != null && p.Count is > 0 and <= 500).When(x => x.File != null).WithMessage("تعداد صفحه‌های فایل معتبر نیست");
    }
}

public class ImportHelpCommandHandler(IStudioUnitOfWork uow, TimeProvider clock, ICurrentUserService user)
    : IRequestHandler<ImportHelpCommand, Result<ImportHelpSummary>>
{
    public async Task<Result<ImportHelpSummary>> Handle(ImportHelpCommand request, CancellationToken ct)
    {
        var file = request.File;
        file.Images ??= [];
        if (file.Pages.Any(p => !HelpRules.PageKeyPattern.IsMatch(p.PageKey ?? "") || string.IsNullOrWhiteSpace(p.Title) || string.IsNullOrWhiteSpace(p.Category)
                                 || p.Title.Length > HelpPage.TitleMaxLength || p.Category.Length > HelpPage.CategoryMaxLength))
            return Result<ImportHelpSummary>.Invalid("کلید، عنوان یا دستهٔ یکی از صفحه‌های فایل معتبر نیست");
        if (file.Pages.Select(p => p.PageKey).Distinct().Count() != file.Pages.Count)
            return Result<ImportHelpSummary>.Invalid("کلید صفحه در فایل تکراری است");

        var cleaned = new List<(HelpExportPage Page, HelpContent Content)>();
        foreach (var p in file.Pages)
        {
            var (content, error) = HelpRules.Normalize(p.Content);
            if (error != null)
                return Result<ImportHelpSummary>.Invalid($"«{p.PageKey}»: {error}");
            cleaned.Add((p, content));
        }
        var imageRows = new List<HelpImage>();
        foreach (var i in file.Images)
        {
            if (!Guid.TryParse(i.Key, out var key)) return Result<ImportHelpSummary>.Invalid("شناسهٔ یکی از تصویرها معتبر نیست");
            byte[] data;
            try { data = Convert.FromBase64String(i.DataBase64 ?? ""); }
            catch (FormatException) { return Result<ImportHelpSummary>.Invalid("داده یکی از تصویرها معتبر نیست"); }
            if (data.Length > HelpImage.MaxBytes) return Result<ImportHelpSummary>.Invalid("حجم یکی از تصویرها بیش از ۲ مگابایت است");
            var type = UploadHelpImageCommandHandler.Sniff(data);
            if (type == null) return Result<ImportHelpSummary>.Invalid("فقط تصویر PNG یا JPG پذیرفته می‌شود");
            imageRows.Add(new HelpImage { Key = key, FileName = Path.GetFileName(i.FileName ?? "image").Replace('/', '_').Replace('\\', '_'), ContentType = type, Data = data });
        }

        var name = await user.GetFullNameAsync(ct);
        var now = clock.GetUtcNow().UtcDateTime;
        var publishedCount = 0;
        var saved = await uow.ExecuteInTransactionAsync(async tct =>
        {
            await uow.AcquireExclusiveLockAsync(HelpRules.Lock, tct);
            var keys = imageRows.Select(x => x.Key).ToList();
            var existingImages = (await uow.HelpImages.AsNoTracking().Where(x => keys.Contains(x.Key)).Select(x => x.Key).ToListAsync(tct)).ToHashSet();
            foreach (var img in imageRows.Where(x => !existingImages.Contains(x.Key)))
            {
                img.CreatedAtUtc = now; img.CreatedByName = name;
                uow.HelpImages.Add(img);
            }
            var pageKeys = cleaned.Select(x => x.Page.PageKey).ToList();
            var pages = await uow.HelpPages.Where(p => pageKeys.Contains(p.PageKey)).ToListAsync(tct);
            var ids = pages.Select(p => p.Id).ToList();
            var versions = await uow.HelpPageVersions.Where(v => ids.Contains(v.HelpPageId) && v.Status != HelpVersionStatus.Archived).ToListAsync(tct);
            var allNos = await uow.HelpPageVersions.Where(v => ids.Contains(v.HelpPageId)).Select(v => new { v.HelpPageId, v.VersionNo }).ToListAsync(tct);

            foreach (var (p, content) in cleaned)
            {
                var page = pages.FirstOrDefault(x => x.PageKey == p.PageKey);
                var next = 1;
                if (page == null) { page = new HelpPage { PageKey = p.PageKey }; uow.HelpPages.Add(page); }
                else next = (allNos.Where(x => x.HelpPageId == page.Id).Select(x => x.VersionNo).DefaultIfEmpty(0).Max()) + 1;
                page.Audience = Enum.IsDefined(p.Audience) ? p.Audience : HelpAudience.Staff; page.Title = p.Title.Trim(); page.Category = p.Category.Trim(); page.SortOrder = Math.Clamp(p.SortOrder, 0, 100_000); page.IsActive = p.IsActive;
                var draft = page.Id == 0 ? null : versions.FirstOrDefault(v => v.HelpPageId == page.Id && v.Status == HelpVersionStatus.Draft);
                if (draft == null)
                {
                    draft = new HelpPageVersion { HelpPage = page, VersionNo = next, Status = HelpVersionStatus.Draft, CreatedAtUtc = now, CreatedByName = name };
                    uow.HelpPageVersions.Add(draft);
                }
                draft.ContentJson = HelpContentSerializer.Serialize(content);
                draft.ModifiedAtUtc = now; draft.ModifiedByName = name;
            }
            var first = await uow.SaveChangesAsync(tct);
            if (!first.Success || !request.Publish) return first;

            foreach (var (p, _) in cleaned)
            {
                var page = await uow.HelpPages.FirstAsync(x => x.PageKey == p.PageKey, tct);
                var vs = await uow.HelpPageVersions.Where(v => v.HelpPageId == page.Id && v.Status != HelpVersionStatus.Archived).ToListAsync(tct);
                var draft = vs.FirstOrDefault(v => v.Status == HelpVersionStatus.Draft);
                if (draft == null) continue;
                foreach (var old in vs.Where(v => v.Status == HelpVersionStatus.Published)) old.Status = HelpVersionStatus.Archived;
                await uow.SaveChangesAsync(tct);
                draft.Status = HelpVersionStatus.Published; draft.PublishedAtUtc = now;
                await uow.SaveChangesAsync(tct);
                publishedCount++;
            }
            return Result.Ok();
        }, ct);
        return saved.Success ? Result<ImportHelpSummary>.Ok(new ImportHelpSummary(cleaned.Count, imageRows.Count, publishedCount)) : saved.Failed<ImportHelpSummary>();
    }
}