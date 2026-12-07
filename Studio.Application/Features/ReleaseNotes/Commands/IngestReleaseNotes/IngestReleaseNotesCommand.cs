using System.Text.Json;
using FluentValidation;
using Studio.Domain.Entities.ReleaseNotes;
using Studio.Domain.Enums;

namespace Studio.Application.Features.ReleaseNotes.Commands.IngestReleaseNotes;

public record IngestCommitDto(string Sha, string Subject, string Body);

/// <param name="Visible">False for technical changes the generator wants kept out of the draft (stored as Hidden).</param>
public record IngestItemDto(ReleaseNoteCategory Category, string Area, string Title, string Description,
    List<string> SourceShas, bool Visible = true);

/// <summary>Posted by CI after a successful deploy.</summary>
public record IngestReleaseNotesCommand(string Repo, string FromSha, string ToSha, string Generator,
    List<IngestCommitDto> Commits, List<IngestItemDto> Items) : IRequest<Result<int>>;

public class IngestReleaseNotesCommandValidator : AbstractValidator<IngestReleaseNotesCommand>
{
    private const string Sha = "^[0-9a-f]{40}$";

    public IngestReleaseNotesCommandValidator()
    {
        RuleFor(x => x.Repo).Must(r => ReleaseNoteRules.Repos.Contains(r)).WithMessage("Unknown repository.");
        RuleFor(x => x.ToSha).NotEmpty().Matches(Sha);
        RuleFor(x => x.FromSha).Matches(Sha).When(x => !string.IsNullOrEmpty(x.FromSha));
        RuleFor(x => x.Generator).NotEmpty().MaximumLength(ReleaseNoteBatch.GeneratorMaxLength);
        RuleFor(x => x.Commits).NotNull().Must(c => c == null || c.Count <= 1000);
        RuleFor(x => x.Items).NotNull().Must(c => c == null || c.Count <= 500);
        RuleForEach(x => x.Commits).NotNull().ChildRules(c =>
        {
            c.RuleFor(x => x.Sha).NotEmpty().Matches(Sha);
            c.RuleFor(x => x.Subject).NotEmpty().MaximumLength(1000);
            c.RuleFor(x => x.Body).MaximumLength(8000);
        });
        RuleForEach(x => x.Items).NotNull().ChildRules(i =>
        {
            i.RuleFor(x => x.Category).IsInEnum();
            i.RuleFor(x => x.Area).NotEmpty().MaximumLength(ReleaseNoteItem.AreaMaxLength);
            i.RuleFor(x => x.Title).NotEmpty().MaximumLength(ReleaseNoteItem.TitleMaxLength);
            i.RuleFor(x => x.Description).MaximumLength(ReleaseNoteItem.DescriptionMaxLength);
        });
    }
}

public class IngestReleaseNotesCommandHandler(IStudioUnitOfWork uow, TimeProvider clock)
    : IRequestHandler<IngestReleaseNotesCommand, Result<int>>
{
    public async Task<Result<int>> Handle(IngestReleaseNotesCommand request, CancellationToken ct)
    {
        var added = 0;
        var saved = await uow.ExecuteInTransactionAsync(async tct =>
        {
            await uow.AcquireExclusiveLockAsync(ReleaseNoteRules.Lock, tct);

            var fromSha = request.FromSha ?? "";
            if (await uow.ReleaseNoteBatches.AnyAsync(
                    x => x.Repo == request.Repo && x.ToSha == request.ToSha && x.FromSha == fromSha, tct))
                return Result.Ok(); // re-run of an already processed range

            var now = clock.GetUtcNow();
            uow.ReleaseNoteBatches.Add(new ReleaseNoteBatch
            {
                Repo = request.Repo,
                FromSha = fromSha,
                ToSha = request.ToSha,
                Generator = request.Generator,
                CommitsJson = JsonSerializer.Serialize(request.Commits),
                CreatedAtUtc = now.UtcDateTime
            });

            if (request.Items.Count > 0)
            {
                var date = ReleaseNoteRules.TehranDate(now);
                var note = await uow.ReleaseNotes.FirstOrDefaultAsync(x => x.ReleaseDate == date, tct);
                var order = 0;
                if (note == null)
                {
                    note = new ReleaseNote { ReleaseDate = date };
                    uow.ReleaseNotes.Add(note);
                }
                else
                    order = await uow.ReleaseNoteItems.Where(x => x.ReleaseNoteId == note.Id)
                        .Select(x => (int?)x.SortOrder).MaxAsync(tct) ?? 0;

                var subjects = request.Commits.GroupBy(x => x.Sha).ToDictionary(x => x.Key, x => x.First().Subject);
                foreach (var dto in request.Items)
                {
                    var item = new ReleaseNoteItem
                    {
                        ReleaseNote = note,
                        Category = dto.Category,
                        Area = dto.Area.Trim(),
                        Title = dto.Title.Trim(),
                        Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim(),
                        SortOrder = ++order,
                        SourceCommits = SourceLines(request.Repo, dto.SourceShas, subjects)
                    };
                    if (!dto.Visible)
                        item.SetStatus(ReleaseNoteStatus.Hidden, now.UtcDateTime);
                    uow.ReleaseNoteItems.Add(item);
                    added++;
                }
            }

            return await uow.SaveChangesAsync(tct);
        }, ct);

        return saved.Success ? Result<int>.Ok(added) : saved.Failed<int>();
    }

    private static string SourceLines(string repo, List<string> shas, Dictionary<string, string> subjects)
    {
        var text = string.Join('\n', (shas ?? [])
            .Where(x => x != null && subjects.ContainsKey(x))
            .Select(x => $"{repo} {x[..7]} {subjects[x]}"));
        return text.Length <= ReleaseNoteItem.SourceCommitsMaxLength ? text : text[..ReleaseNoteItem.SourceCommitsMaxLength];
    }
}
