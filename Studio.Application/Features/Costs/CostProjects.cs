using FluentValidation;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Costs;

/// <summary>The optional project of an expense: is it one of this studio's, and what is it called.</summary>
public static class CostProjects
{
    public const string NotFoundMessage = "پروژهٔ انتخاب‌شده پیدا نشد. دوباره انتخابش کنید یا خالی بگذارید";

    public static async Task<bool> ExistsAsync(IStudioUnitOfWork uow, long? projectId, CancellationToken ct)
        => projectId == null || await uow.Projects.AnyAsync(x => x.Id == projectId, ct);

    public static async Task<Dictionary<long, string>> TitlesAsync(IStudioUnitOfWork uow, IReadOnlyCollection<long> ids, CancellationToken ct)
        => ids.Count == 0 ? [] : (await uow.Projects.AsNoTracking().Where(x => ids.Contains(x.Id))
            .Select(x => new { x.Id, Family = x.Family.Title, x.Code }).ToListAsync(ct)).ToDictionary(x => x.Id, x => Title(x.Family, x.Code));

    public static string Title(string family, string code) => string.IsNullOrWhiteSpace(code) ? family : $"{family}، کد {code}";
}

/// <param name="Types">Project types, for telling two projects of one customer apart.</param>
public sealed record CostProjectDto(long Id, string Title, string Types, string CreatedOn);

/// <summary>The newest projects whose customer or code matches; without a search, the newest of all.</summary>
public record FindCostProjectsQuery(string Search) : IRequest<Result<List<CostProjectDto>>>;

public class FindCostProjectsQueryValidator : AbstractValidator<FindCostProjectsQuery>
{
    public FindCostProjectsQueryValidator() => RuleFor(x => x.Search).MaximumLength(100).WithMessage("متن جستجو خیلی بلند است");
}

public class FindCostProjectsQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<FindCostProjectsQuery, Result<List<CostProjectDto>>>
{
    private const int Limit = 20;

    public async Task<Result<List<CostProjectDto>>> Handle(FindCostProjectsQuery request, CancellationToken ct)
    {
        var projects = uow.Projects.AsNoTracking();
        var search = request.Search?.Trim().ToEnglishNumber();
        if (!string.IsNullOrEmpty(search))
            projects = projects.Where(x => x.Family.Title.Contains(search) || x.Code.Contains(search));
        var rows = await projects.OrderByDescending(x => x.Id).Take(Limit)
            .Select(x => new { x.Id, Family = x.Family.Title, x.Code, x.CreationTime, Types = x.ProjectProjectTypes.Select(t => t.ProjectType.Title).ToList() })
            .ToListAsync(ct);
        return Result<List<CostProjectDto>>.Ok([.. rows.Select(x =>
            new CostProjectDto(x.Id, CostProjects.Title(x.Family, x.Code), string.Join("، ", x.Types), x.CreationTime.ToShamsi()))]);
    }
}
