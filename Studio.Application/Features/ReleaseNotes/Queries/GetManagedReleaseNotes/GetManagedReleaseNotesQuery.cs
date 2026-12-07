using FluentValidation;
using Studio.Domain.Enums;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.ReleaseNotes.Queries.GetManagedReleaseNotes;

/// <summary>Editor list: release days that have an item in <see cref="Status"/> (all days when null), with every item of the day.</summary>
public class GetManagedReleaseNotesQuery : IRequest<Result<ManagedReleaseNotesDto>>
{
    public int PageIndex { get; set; }
    public int PageSize { get; set; } = 10;
    public ReleaseNoteStatus? Status { get; set; }
}

public record ManagedReleaseNotesDto(List<ManagedReleaseDto> Releases, int TotalCount, bool HasNextPage);

public record ManagedReleaseDto(string Date, List<ManagedItemDto> Items);

public record ManagedItemDto(int Id, ReleaseNoteCategory Category, string Area, string Title, string Description,
    ReleaseNoteStatus Status, int SortOrder, string SourceCommits);

public class GetManagedReleaseNotesQueryValidator : AbstractValidator<GetManagedReleaseNotesQuery>
{
    public GetManagedReleaseNotesQueryValidator()
    {
        RuleFor(x => x.PageIndex).InclusiveBetween(0, 10_000);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 50);
        RuleFor(x => x.Status).IsInEnum().When(x => x.Status.HasValue);
    }
}

public class GetManagedReleaseNotesQueryHandler(IStudioUnitOfWork uow)
    : IRequestHandler<GetManagedReleaseNotesQuery, Result<ManagedReleaseNotesDto>>
{
    public async Task<Result<ManagedReleaseNotesDto>> Handle(GetManagedReleaseNotesQuery request, CancellationToken ct)
    {
        var items = uow.ReleaseNoteItems.AsNoTracking();
        var matching = request.Status is { } status ? items.Where(x => x.Status == status) : items;

        var days = matching.Select(x => x.ReleaseNote.ReleaseDate).Distinct();
        var total = await days.CountAsync(ct);
        var page = await days.OrderByDescending(x => x)
            .Skip(request.PageIndex * request.PageSize).Take(request.PageSize)
            .ToListAsync(ct);

        var rows = await items.Where(x => page.Contains(x.ReleaseNote.ReleaseDate))
            .OrderBy(x => x.SortOrder).ThenBy(x => x.Id)
            .Select(x => new
            {
                x.ReleaseNote.ReleaseDate,
                Item = new ManagedItemDto(x.Id, x.Category, x.Area, x.Title, x.Description, x.Status, x.SortOrder, x.SourceCommits)
            })
            .ToListAsync(ct);

        return Result<ManagedReleaseNotesDto>.Ok(new ManagedReleaseNotesDto(
            page.Select(day => new ManagedReleaseDto(day.ToShamsi(),
                rows.Where(x => x.ReleaseDate == day).Select(x => x.Item).ToList())).ToList(),
            total,
            (request.PageIndex + 1) * request.PageSize < total));
    }
}
