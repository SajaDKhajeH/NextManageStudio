using FluentValidation;
using Studio.Domain.Enums;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.ReleaseNotes.Queries.GetPublishedReleaseNotes;

/// <summary>Published items grouped by release day, newest first. Paging counts days, not items.</summary>
public class GetPublishedReleaseNotesQuery : IRequest<Result<PublishedReleaseNotesDto>>
{
    public int PageIndex { get; set; }
    public int PageSize { get; set; } = 10;
    public ReleaseNoteCategory? Category { get; set; }
    public string Area { get; set; }
    public string Search { get; set; }
    /// <summary>Jalali yyyy/MM/dd, for a direct link to one release.</summary>
    public string Date { get; set; }
}

public class PublishedReleaseNotesDto
{
    public List<PublishedReleaseDto> Releases { get; set; }
    public List<string> Areas { get; set; }
    public int TotalCount { get; set; }
    public bool HasNextPage { get; set; }
    /// <summary>When something was last published (UTC); drives the "new" mark in the header.</summary>
    public DateTime? LatestPublishedAtUtc { get; set; }
}

public record PublishedReleaseDto(string Date, List<PublishedItemDto> Items);

public record PublishedItemDto(int Id, ReleaseNoteCategory Category, string Area, string Title, string Description);

public class GetPublishedReleaseNotesQueryValidator : AbstractValidator<GetPublishedReleaseNotesQuery>
{
    public GetPublishedReleaseNotesQueryValidator()
    {
        RuleFor(x => x.PageIndex).InclusiveBetween(0, 10_000);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 50);
        RuleFor(x => x.Category).IsInEnum().When(x => x.Category.HasValue);
        RuleFor(x => x.Search).MaximumLength(100);
        RuleFor(x => x.Date).Matches(@"^1[34]\d{2}/(0[1-9]|1[0-2])/(0[1-9]|[12]\d|3[01])$")
            .When(x => !string.IsNullOrEmpty(x.Date)).WithMessage("تاریخ معتبر نیست");
    }
}

public class GetPublishedReleaseNotesQueryHandler(IStudioUnitOfWork uow)
    : IRequestHandler<GetPublishedReleaseNotesQuery, Result<PublishedReleaseNotesDto>>
{
    public async Task<Result<PublishedReleaseNotesDto>> Handle(GetPublishedReleaseNotesQuery request, CancellationToken ct)
    {
        var published = uow.ReleaseNoteItems.AsNoTracking().Where(x => x.Status == ReleaseNoteStatus.Published);

        var areas = await published.Select(x => x.Area).Distinct().OrderBy(x => x).ToListAsync(ct);
        var latest = await published.Select(x => x.PublishedAtUtc).MaxAsync(ct);

        var query = published;
        if (request.Category is { } category)
            query = query.Where(x => x.Category == category);
        if (!string.IsNullOrWhiteSpace(request.Area))
            query = query.Where(x => x.Area == request.Area);
        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var search = request.Search.Trim();
            query = query.Where(x => x.Title.Contains(search) || (x.Description != null && x.Description.Contains(search)));
        }
        if (!string.IsNullOrEmpty(request.Date))
        {
            DateTime date;
            try { date = request.Date.ToMiladi(); }
            catch (ArgumentOutOfRangeException) { return Result<PublishedReleaseNotesDto>.Invalid("تاریخ معتبر نیست"); }
            query = query.Where(x => x.ReleaseNote.ReleaseDate == date);
        }

        var days = query.Select(x => x.ReleaseNote.ReleaseDate).Distinct();
        var total = await days.CountAsync(ct);
        var page = await days.OrderByDescending(x => x)
            .Skip(request.PageIndex * request.PageSize).Take(request.PageSize)
            .ToListAsync(ct);

        var rows = await query.Where(x => page.Contains(x.ReleaseNote.ReleaseDate))
            .OrderBy(x => x.Category).ThenBy(x => x.SortOrder).ThenBy(x => x.Id)
            .Select(x => new { x.ReleaseNote.ReleaseDate, Item = new PublishedItemDto(x.Id, x.Category, x.Area, x.Title, x.Description) })
            .ToListAsync(ct);

        return Result<PublishedReleaseNotesDto>.Ok(new PublishedReleaseNotesDto
        {
            Releases = page.Select(day => new PublishedReleaseDto(day.ToShamsi(),
                rows.Where(x => x.ReleaseDate == day).Select(x => x.Item).ToList())).ToList(),
            Areas = areas,
            TotalCount = total,
            HasNextPage = (request.PageIndex + 1) * request.PageSize < total,
            LatestPublishedAtUtc = latest is { } value ? DateTime.SpecifyKind(value, DateTimeKind.Utc) : null
        });
    }
}
