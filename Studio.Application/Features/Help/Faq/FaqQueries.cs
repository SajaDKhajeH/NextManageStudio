using FluentValidation;

namespace Studio.Application.Features.Help.Faq;

// ---- Staff: active questions of active categories ----

public sealed record FaqItemDto(int Id, int CategoryId, string Question, string Answer, List<FaqLink> Links, bool IsPopular);

public sealed record FaqCategoryDto(int Id, string Title);

public sealed record FaqListDto(List<FaqCategoryDto> Categories, List<FaqItemDto> Items);

public sealed record GetFaqListQuery : IRequest<Result<FaqListDto>>;

public sealed class GetFaqListQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetFaqListQuery, Result<FaqListDto>>
{
    public async Task<Result<FaqListDto>> Handle(GetFaqListQuery request, CancellationToken ct)
    {
        var categories = await uow.FaqCategories.AsNoTracking().Where(x => x.IsActive)
            .OrderBy(x => x.SortOrder).ThenBy(x => x.Id)
            .Select(x => new FaqCategoryDto(x.Id, x.Title)).ToListAsync(ct);
        var rows = await uow.FaqItems.AsNoTracking().Where(x => x.IsActive)
            .OrderBy(x => x.SortOrder).ThenBy(x => x.Id)
            .Select(x => new { x.Id, x.CategoryId, x.Question, x.Answer, x.LinksJson, x.IsPopular }).ToListAsync(ct);

        var order = categories.Select((x, i) => (x.Id, i)).ToDictionary(x => x.Id, x => x.i);
        var items = rows.Where(x => order.ContainsKey(x.CategoryId))
            .OrderBy(x => order[x.CategoryId])
            .Select(x => new FaqItemDto(x.Id, x.CategoryId, x.Question, x.Answer, FaqRules.Links(x.LinksJson), x.IsPopular))
            .ToList();
        return Result<FaqListDto>.Ok(new FaqListDto(categories.Where(c => items.Any(i => i.CategoryId == c.Id)).ToList(), items));
    }
}

/// <summary>Ids of the matching questions, best first; the browser already has their texts from the list.</summary>
public sealed record SearchFaqQuery(string Q) : IRequest<Result<List<int>>>;

public sealed class SearchFaqQueryValidator : AbstractValidator<SearchFaqQuery>
{
    public SearchFaqQueryValidator() => RuleFor(x => x.Q).NotEmpty().WithMessage("سوالتان را بنویسید")
        .MaximumLength(200).WithMessage("سوال بیش از ۲۰۰ نویسه است");
}

public sealed class SearchFaqQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<SearchFaqQuery, Result<List<int>>>
{
    public async Task<Result<List<int>>> Handle(SearchFaqQuery request, CancellationToken ct)
    {
        var rows = await (from i in uow.FaqItems.AsNoTracking()
                          join c in uow.FaqCategories.AsNoTracking() on i.CategoryId equals c.Id
                          where i.IsActive && c.IsActive
                          select new { i.Id, i.Question, i.Keywords, i.Answer, i.IsPopular }).ToListAsync(ct);
        var hits = PersianSearch.Rank(request.Q, rows.Select(x => FaqRules.SearchFields(x.Question, x.Keywords, x.Answer)).ToList());
        // Between near-equal matches («بیعانه») the question more people ask comes first; matches far behind the best one are noise.
        var ranked = hits.Select(x => (rows[x.Index].Id, Score: x.Score + (rows[x.Index].IsPopular ? 0.03 : 0))).OrderByDescending(x => x.Score).ToList();
        return Result<List<int>>.Ok(ranked.Where(x => x.Score >= ranked[0].Score / 2).Take(8).Select(x => x.Id).ToList());
    }
}

// ---- Platform admin ----

public sealed record FaqAdminItemDto(int Id, int CategoryId, string Question, string Answer, string Keywords, List<FaqLink> Links,
    bool IsPopular, bool IsActive, DateTime UpdatedUtc, string UpdatedBy);

public sealed record FaqAdminCategoryDto(int Id, string Title, bool IsActive);

public sealed record FaqAdminDto(List<FaqAdminCategoryDto> Categories, List<FaqAdminItemDto> Items);

public sealed record GetFaqAdminQuery : IRequest<Result<FaqAdminDto>>;

public sealed class GetFaqAdminQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetFaqAdminQuery, Result<FaqAdminDto>>
{
    public async Task<Result<FaqAdminDto>> Handle(GetFaqAdminQuery request, CancellationToken ct)
    {
        var categories = await uow.FaqCategories.AsNoTracking().OrderBy(x => x.SortOrder).ThenBy(x => x.Id)
            .Select(x => new FaqAdminCategoryDto(x.Id, x.Title, x.IsActive)).ToListAsync(ct);
        var items = await uow.FaqItems.AsNoTracking().OrderBy(x => x.SortOrder).ThenBy(x => x.Id).ToListAsync(ct);
        return Result<FaqAdminDto>.Ok(new FaqAdminDto(categories, items.Select(x => new FaqAdminItemDto(x.Id, x.CategoryId, x.Question,
            x.Answer, x.Keywords, FaqRules.Links(x.LinksJson), x.IsPopular, x.IsActive, x.UpdatedUtc, x.UpdatedBy)).ToList()));
    }
}
