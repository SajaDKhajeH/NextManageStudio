using FluentValidation;
using Studio.Domain.Entities.Help;

namespace Studio.Application.Features.Help;

// ---- Platform admin: list, editor, history ----

public record HelpAdminRowDto(string PageKey, HelpAudience Audience, string Title, string Category, int SortOrder, bool IsActive,
    bool HasDraft, bool HasPublished, int? PublishedVersionNo, int StepCount, int SectionCount, int ExampleCount, int FaqCount,
    List<string> Issues, List<string> Targets, string LastEditedBy, DateTime? LastEditedAtUtc);

public record GetHelpAdminListQuery : IRequest<Result<List<HelpAdminRowDto>>>;

public class GetHelpAdminListQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetHelpAdminListQuery, Result<List<HelpAdminRowDto>>>
{
    public async Task<Result<List<HelpAdminRowDto>>> Handle(GetHelpAdminListQuery request, CancellationToken ct)
    {
        var pages = await uow.HelpPages.AsNoTracking().ToListAsync(ct);
        var versions = await uow.HelpPageVersions.AsNoTracking().Where(v => v.Status != HelpVersionStatus.Archived)
            .Select(v => new { v.HelpPageId, v.Status, v.VersionNo, v.ContentJson, v.ModifiedAtUtc, v.CreatedAtUtc, v.ModifiedByName, v.CreatedByName })
            .ToListAsync(ct);
        var rows = pages.OrderBy(p => p.Category).ThenBy(p => p.SortOrder).ThenBy(p => p.Title).Select(p =>
        {
            var vs = versions.Where(v => v.HelpPageId == p.Id).ToList();
            var draft = vs.FirstOrDefault(v => v.Status == HelpVersionStatus.Draft);
            var pub = vs.FirstOrDefault(v => v.Status == HelpVersionStatus.Published);
            var shown = draft ?? pub;
            var c = shown == null ? new HelpContent() : HelpContentSerializer.Deserialize(shown.ContentJson);
            var issues = new List<string>();
            if (pub == null) issues.Add("منتشر نشده");
            if (string.IsNullOrWhiteSpace(c.Summary)) issues.Add("خلاصه ندارد");
            if (c.Sections.Count == 0) issues.Add("بخش متنی ندارد");
            if (c.Steps.Count == 0) issues.Add("مرحله تور ندارد");
            if (c.Prerequisites.Count == 0) issues.Add("پیش‌نیاز ثبت نشده");
            if (c.Steps.Any(s => !string.IsNullOrEmpty(s.Target) == false && string.IsNullOrWhiteSpace(s.Html))) issues.Add("مرحله خالی دارد");
            var last = shown;
            return new HelpAdminRowDto(p.PageKey, p.Audience, p.Title, p.Category, p.SortOrder, p.IsActive, draft != null, pub != null, pub?.VersionNo,
                c.Steps.Count, c.Sections.Count, c.Examples.Count, c.Faq.Count, issues,
                c.Steps.Select(s => s.Target).Where(x => !string.IsNullOrEmpty(x)).Distinct().ToList(),
                last?.ModifiedByName ?? last?.CreatedByName, last == null ? null : DateTime.SpecifyKind(last.ModifiedAtUtc ?? last.CreatedAtUtc, DateTimeKind.Utc));
        }).ToList();
        return Result<List<HelpAdminRowDto>>.Ok(rows);
    }
}

public record HelpVersionInfoDto(int VersionNo, string Status, string CreatedBy, DateTime CreatedAtUtc, string ModifiedBy, DateTime? ModifiedAtUtc,
    DateTime? PublishedAtUtc, int? RestoredFromVersionNo);

public record HelpEditorDto(string PageKey, HelpAudience Audience, string Title, string Category, int SortOrder, bool IsActive, int? VersionNo, string Status,
    HelpContent Content, List<HelpVersionInfoDto> Versions);

public class GetHelpEditorQuery : IRequest<Result<HelpEditorDto>>
{
    public string PageKey { get; set; }
    /// <summary>A specific version to open (history); omitted = the draft, else the published version.</summary>
    public int? VersionNo { get; set; }
}

public class GetHelpEditorQueryValidator : AbstractValidator<GetHelpEditorQuery>
{
    public GetHelpEditorQueryValidator() => RuleFor(x => x.PageKey).Matches(HelpRules.PageKeyPattern).WithMessage(HelpRules.PageKeyMessage);
}

public class GetHelpEditorQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetHelpEditorQuery, Result<HelpEditorDto>>
{
    public async Task<Result<HelpEditorDto>> Handle(GetHelpEditorQuery request, CancellationToken ct)
    {
        var page = await uow.HelpPages.AsNoTracking().FirstOrDefaultAsync(p => p.PageKey == request.PageKey, ct);
        if (page == null)
            return Result<HelpEditorDto>.NotFound("این صفحه آموزشی ندارد؛ آن را بسازید");
        var versions = await uow.HelpPageVersions.AsNoTracking().Where(v => v.HelpPageId == page.Id).OrderByDescending(v => v.VersionNo).ToListAsync(ct);
        var chosen = request.VersionNo is { } n
            ? versions.FirstOrDefault(v => v.VersionNo == n)
            : versions.FirstOrDefault(v => v.Status == HelpVersionStatus.Draft) ?? versions.FirstOrDefault(v => v.Status == HelpVersionStatus.Published);
        if (request.VersionNo != null && chosen == null)
            return Result<HelpEditorDto>.NotFound("نسخه پیدا نشد");
        var infos = versions.Select(v => new HelpVersionInfoDto(v.VersionNo, v.Status.ToString(), v.CreatedByName, Utc(v.CreatedAtUtc), v.ModifiedByName,
            v.ModifiedAtUtc is { } m ? Utc(m) : null, v.PublishedAtUtc is { } p ? Utc(p) : null, v.RestoredFromVersionNo)).ToList();
        return Result<HelpEditorDto>.Ok(new HelpEditorDto(page.PageKey, page.Audience, page.Title, page.Category, page.SortOrder, page.IsActive,
            chosen?.VersionNo, chosen?.Status.ToString() ?? "None", chosen == null ? new HelpContent() : HelpContentSerializer.Deserialize(chosen.ContentJson), infos));
    }

    private static DateTime Utc(DateTime d) => DateTime.SpecifyKind(d, DateTimeKind.Utc);
}