using FluentValidation;
using Studio.Domain.Entities.ReleaseNotes;
using Studio.Domain.Enums;

namespace Studio.Application.Features.ReleaseNotes.Commands.MergeReleaseNoteItems;

/// <summary>Keeps the target's text, moves the others' source commits into it and hides them.</summary>
public record MergeReleaseNoteItemsCommand(int TargetId, List<int> SourceIds) : IRequest<Result>;

public class MergeReleaseNoteItemsCommandValidator : AbstractValidator<MergeReleaseNoteItemsCommand>
{
    public MergeReleaseNoteItemsCommandValidator()
    {
        RuleFor(x => x.TargetId).GreaterThan(0);
        RuleFor(x => x.SourceIds).NotEmpty().WithMessage("حداقل دو مورد را انتخاب کنید");
        RuleFor(x => x).Must(x => x.SourceIds == null || !x.SourceIds.Contains(x.TargetId))
            .WithMessage("مورد مقصد نمی‌تواند در موارد ادغامی باشد");
    }
}

public class MergeReleaseNoteItemsCommandHandler(IStudioUnitOfWork uow, TimeProvider clock)
    : IRequestHandler<MergeReleaseNoteItemsCommand, Result>
{
    public async Task<Result> Handle(MergeReleaseNoteItemsCommand request, CancellationToken ct)
    {
        var ids = request.SourceIds.Append(request.TargetId).Distinct().ToList();
        var items = await uow.ReleaseNoteItems.Where(x => ids.Contains(x.Id)).ToListAsync(ct);
        if (items.Count != ids.Count)
            return Result.NotFound("برخی موارد پیدا نشدند؛ صفحه را مجدداً بارگذاری کنید");

        var target = items.Single(x => x.Id == request.TargetId);
        if (items.Any(x => x.ReleaseNoteId != target.ReleaseNoteId))
            return Result.Invalid("فقط موارد یک روز قابل ادغام هستند");

        var sources = items.Where(x => x != target).OrderBy(x => x.SortOrder).ToList();
        var commits = string.Join('\n', new[] { target }.Concat(sources)
            .Select(x => x.SourceCommits).Where(x => !string.IsNullOrEmpty(x)));
        target.SourceCommits = commits.Length <= ReleaseNoteItem.SourceCommitsMaxLength
            ? commits : commits[..ReleaseNoteItem.SourceCommitsMaxLength];

        var now = clock.GetUtcNow().UtcDateTime;
        foreach (var source in sources)
        {
            source.SetStatus(ReleaseNoteStatus.Hidden, now);
            source.ModifiedAtUtc = now;
        }
        target.ModifiedAtUtc = now;

        var saved = await uow.SaveChangesAsync(ct);
        return saved.Success ? Result.Ok("موارد ادغام شدند") : saved;
    }
}
