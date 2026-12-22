using FluentValidation;
using Studio.Domain.Entities.Help;

namespace Studio.Application.Features.Help;

// ---- Staff: read published tutorials only ----



internal static class HelpQueryExtensions
{
    /// <summary>Published versions of active pages joined with their page (an explicit join, not a navigation, so it also runs on the in-memory test double).</summary>
    public static IQueryable<PublishedHelpRow> PublishedRows(this IStudioUnitOfWork uow, HelpAudience audience)
        => from v in uow.HelpPageVersions.AsNoTracking()
           join pg in uow.HelpPages.AsNoTracking() on v.HelpPageId equals pg.Id
           where v.Status == HelpVersionStatus.Published && pg.IsActive && pg.Audience == audience
           select new PublishedHelpRow(pg.PageKey, pg.Title, pg.Category, pg.SortOrder, v.ContentJson);
}

public record PublishedHelpRow(string PageKey, string Title, string Category, int SortOrder, string ContentJson);

public record HelpTocItemDto(string PageKey, string Title, string Category, int SortOrder, int StepCount);

/// <summary>Audience is set by the controller from the caller's token, never from the request.</summary>
public record GetHelpTocQuery(HelpAudience Audience) : IRequest<Result<List<HelpTocItemDto>>>;

public class GetHelpTocQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetHelpTocQuery, Result<List<HelpTocItemDto>>>
{
    public async Task<Result<List<HelpTocItemDto>>> Handle(GetHelpTocQuery request, CancellationToken ct)
    {
        var rows = await uow.PublishedRows(request.Audience).ToListAsync(ct);
        var list = rows.OrderBy(x => x.Category).ThenBy(x => x.SortOrder).ThenBy(x => x.Title)
            .Select(x => new HelpTocItemDto(x.PageKey, x.Title, x.Category, x.SortOrder, HelpContentSerializer.Deserialize(x.ContentJson).Steps.Count))
            .ToList();
        return Result<List<HelpTocItemDto>>.Ok(list);
    }
}

public record HelpPageDto(string PageKey, string Title, string Category, int VersionNo, DateTime? PublishedAtUtc, HelpContent Content);

public class GetHelpPageQuery : IRequest<Result<HelpPageDto>>
{
    public string PageKey { get; set; }
    /// <summary>Overwritten by the controller from the caller's token.</summary>
    public HelpAudience Audience { get; set; }
}

public class GetHelpPageQueryValidator : AbstractValidator<GetHelpPageQuery>
{
    public GetHelpPageQueryValidator() => RuleFor(x => x.PageKey).Matches(HelpRules.PageKeyPattern).WithMessage(HelpRules.PageKeyMessage);
}

public class GetHelpPageQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetHelpPageQuery, Result<HelpPageDto>>
{
    public async Task<Result<HelpPageDto>> Handle(GetHelpPageQuery request, CancellationToken ct)
    {
        var row = await (from v in uow.HelpPageVersions.AsNoTracking()
                         join pg in uow.HelpPages.AsNoTracking() on v.HelpPageId equals pg.Id
                         where v.Status == HelpVersionStatus.Published && pg.IsActive && pg.Audience == request.Audience && pg.PageKey == request.PageKey
                         select new { pg.PageKey, pg.Title, pg.Category, v.VersionNo, v.PublishedAtUtc, v.ContentJson })
            .FirstOrDefaultAsync(ct);
        if (row == null)
            return Result<HelpPageDto>.NotFound("برای این صفحه هنوز آموزشی منتشر نشده است");
        return Result<HelpPageDto>.Ok(new HelpPageDto(row.PageKey, row.Title, row.Category, row.VersionNo,
            row.PublishedAtUtc is { } p ? DateTime.SpecifyKind(p, DateTimeKind.Utc) : null, HelpContentSerializer.Deserialize(row.ContentJson)));
    }
}

public record HelpSearchHitDto(string PageKey, string Title, string Category, string Snippet);

public class SearchHelpQuery : IRequest<Result<List<HelpSearchHitDto>>>
{
    public string Q { get; set; }
    /// <summary>Overwritten by the controller from the caller's token.</summary>
    public HelpAudience Audience { get; set; }
}

public class SearchHelpQueryValidator : AbstractValidator<SearchHelpQuery>
{
    public SearchHelpQueryValidator() => RuleFor(x => x.Q).NotEmpty().WithMessage("عبارت جستجو را وارد کنید").MaximumLength(100).WithMessage("عبارت جستجو بیش از ۱۰۰ نویسه است");
}

public class SearchHelpQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<SearchHelpQuery, Result<List<HelpSearchHitDto>>>
{
    public async Task<Result<List<HelpSearchHitDto>>> Handle(SearchHelpQuery request, CancellationToken ct)
    {
        var q = request.Q.Trim();
        // Published versions only; the corpus is small (one row per page), so matching in memory on plain text keeps HTML tags out of hits.
        var rows = await uow.PublishedRows(request.Audience).ToListAsync(ct);
        var hits = new List<(int Rank, HelpSearchHitDto Hit)>();
        foreach (var r in rows)
        {
            var c = HelpContentSerializer.Deserialize(r.ContentJson);
            var parts = new List<string> { c.Summary };
            parts.AddRange(c.Prerequisites.Select(x => x.Text));
            parts.AddRange(c.Sections.Select(x => x.Title + " " + HelpSanitizer.ToPlainText(x.Html)));
            parts.AddRange(c.Steps.Select(x => x.Title + " " + HelpSanitizer.ToPlainText(x.Html)));
            parts.AddRange(c.Examples.Select(x => x.Title + " " + HelpSanitizer.ToPlainText(x.Html) + " " + x.Result));
            parts.AddRange(c.Faq.Select(x => x.Question + " " + HelpSanitizer.ToPlainText(x.Html)));
            parts.AddRange(c.Errors.Select(x => x.Message + " " + x.Meaning + " " + x.Fix));
            var inTitle = r.Title.Contains(q, StringComparison.OrdinalIgnoreCase);
            var part = parts.FirstOrDefault(p => !string.IsNullOrEmpty(p) && p.Contains(q, StringComparison.OrdinalIgnoreCase));
            if (!inTitle && part == null)
                continue;
            hits.Add((inTitle ? 0 : 1, new HelpSearchHitDto(r.PageKey, r.Title, r.Category, Snippet(part ?? c.Summary, q))));
        }
        return Result<List<HelpSearchHitDto>>.Ok(hits.OrderBy(x => x.Rank).ThenBy(x => x.Hit.Title).Take(30).Select(x => x.Hit).ToList());
    }

    private static string Snippet(string text, string q)
    {
        if (string.IsNullOrEmpty(text))
            return "";
        var i = text.IndexOf(q, StringComparison.OrdinalIgnoreCase);
        var start = Math.Max(0, i - 40);
        var s = text.Substring(start, Math.Min(140, text.Length - start));
        return (start > 0 ? "…" : "") + s + (start + s.Length < text.Length ? "…" : "");
    }
}

public record GetHelpImageQuery(Guid Key) : IRequest<Result<HelpImageFile>>;

public record HelpImageFile(byte[] Data, string ContentType);

public class GetHelpImageQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetHelpImageQuery, Result<HelpImageFile>>
{
    public async Task<Result<HelpImageFile>> Handle(GetHelpImageQuery request, CancellationToken ct)
    {
        var img = await uow.HelpImages.AsNoTracking().Where(x => x.Key == request.Key)
            .Select(x => new HelpImageFile(x.Data, x.ContentType)).FirstOrDefaultAsync(ct);
        return img == null ? Result<HelpImageFile>.NotFound("تصویر پیدا نشد") : Result<HelpImageFile>.Ok(img);
    }
}