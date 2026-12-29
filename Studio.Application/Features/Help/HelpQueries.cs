using FluentValidation;
using Studio.Application.Features.Help.Faq;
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
        // Published versions only; the corpus is small (one row per page), so matching in memory on plain text keeps HTML tags out of hits.
        var rows = await uow.PublishedRows(request.Audience).ToListAsync(ct);
        var parts = rows.Select(Parts).ToList();

        // A question in everyday words («چطور فاکتور ثبت کنم») rarely stands literally in a tutorial, so words are matched, not the phrase.
        var ranked = PersianSearch.Rank(request.Q, parts.Select(p => (IReadOnlyList<SearchField>)p).ToList());

        // Pages that hold the exact words typed are kept even when every word of them is a common one.
        var q = PersianSearch.Normalize(request.Q);
        var found = ranked.Select(x => x.Index).ToHashSet();
        var literal = q.Length < 2 ? [] : Enumerable.Range(0, rows.Count).Where(i => !found.Contains(i))
            .Select(i => (Index: i, Part: parts[i].FindIndex(p => PersianSearch.Normalize(p.Text).Contains(q, StringComparison.Ordinal))))
            .Where(x => x.Part >= 0);

        var hits = ranked.Select(x => (x.Index, Part: x.BestField)).Concat(literal).Take(30)
            .Select(x => new HelpSearchHitDto(rows[x.Index].PageKey, rows[x.Index].Title, rows[x.Index].Category, Snippet(parts[x.Index], x.Part, request.Q)))
            .ToList();
        return Result<List<HelpSearchHitDto>>.Ok(hits);
    }

    /// <summary>Title first, summary second; the title and the questions of a tutorial say more about the page than its body.</summary>
    private static List<SearchField> Parts(PublishedHelpRow r)
    {
        var c = HelpContentSerializer.Deserialize(r.ContentJson);
        var parts = new List<SearchField> { new(r.Title, 1), new(c.Summary ?? "", 0.7) };
        void Add(string head, string body, double weight)
        {
            var text = (head + " " + body).Trim();
            if (text.Length > 0)
                parts.Add(new SearchField(text, weight));
        }
        foreach (var x in c.Faq) Add(x.Question, HelpSanitizer.ToPlainText(x.Html), 0.8);
        foreach (var x in c.Steps) Add(x.Title, HelpSanitizer.ToPlainText(x.Html), 0.75);
        foreach (var x in c.Sections) Add(x.Title, HelpSanitizer.ToPlainText(x.Html), 0.6);
        foreach (var x in c.Examples) Add(x.Title, HelpSanitizer.ToPlainText(x.Html) + " " + x.Result, 0.5);
        foreach (var x in c.Errors) Add(x.Message, x.Meaning + " " + x.Fix, 0.6);
        foreach (var x in c.Prerequisites) Add(x.Text, "", 0.4);
        return parts;
    }

    /// <summary>The matching part around the typed words; a match in the title shows the summary instead.</summary>
    private static string Snippet(List<SearchField> parts, int part, string q)
    {
        var text = parts[part == 0 ? 1 : part].Text;
        var i = Math.Max(0, text.IndexOf(q.Trim(), StringComparison.OrdinalIgnoreCase));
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