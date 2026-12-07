using FluentValidation;

namespace Studio.Application.Features.ReleaseNotes.Queries.GetReleaseNoteWatermark;

/// <summary>Last processed commit of a repository; null before the first batch.</summary>
public record GetReleaseNoteWatermarkQuery(string Repo) : IRequest<Result<ReleaseNoteWatermarkDto>>;

public record ReleaseNoteWatermarkDto(string Sha);

public class GetReleaseNoteWatermarkQueryValidator : AbstractValidator<GetReleaseNoteWatermarkQuery>
{
    public GetReleaseNoteWatermarkQueryValidator()
        => RuleFor(x => x.Repo).Must(r => ReleaseNoteRules.Repos.Contains(r)).WithMessage("Unknown repository.");
}

public class GetReleaseNoteWatermarkQueryHandler(IStudioUnitOfWork uow)
    : IRequestHandler<GetReleaseNoteWatermarkQuery, Result<ReleaseNoteWatermarkDto>>
{
    public async Task<Result<ReleaseNoteWatermarkDto>> Handle(GetReleaseNoteWatermarkQuery request, CancellationToken ct)
    {
        var sha = await uow.ReleaseNoteBatches.AsNoTracking()
            .Where(x => x.Repo == request.Repo)
            .OrderByDescending(x => x.Id)
            .Select(x => x.ToSha)
            .FirstOrDefaultAsync(ct);
        return Result<ReleaseNoteWatermarkDto>.Ok(new ReleaseNoteWatermarkDto(sha));
    }
}
