using FluentValidation;
using Microsoft.Extensions.Options;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.ReleaseNotes.Sync;
using Studio.Domain.Entities.ReleaseNotes;
using Studio.Domain.Enums;

namespace Studio.Application.Features.ReleaseNotes.Commands.CreateReleaseNoteItem;

/// <summary>A platform admin writes one item; it belongs to today's release (Tehran calendar day).</summary>
public record CreateReleaseNoteItemCommand(ReleaseNoteCategory Category, string Area, string Title,
    string Description, bool Publish) : IRequest<Result<int>>;

public class CreateReleaseNoteItemCommandValidator : AbstractValidator<CreateReleaseNoteItemCommand>
{
    public CreateReleaseNoteItemCommandValidator()
    {
        RuleFor(x => x.Category).IsInEnum().WithMessage("دسته‌بندی معتبر نیست");
        RuleFor(x => x.Area).NotEmpty().WithMessage("بخش را وارد کنید").MaximumLength(ReleaseNoteItem.AreaMaxLength);
        RuleFor(x => x.Title).NotEmpty().WithMessage("عنوان را وارد کنید").MaximumLength(ReleaseNoteItem.TitleMaxLength);
        RuleFor(x => x.Description).MaximumLength(ReleaseNoteItem.DescriptionMaxLength);
    }
}

public class CreateReleaseNoteItemCommandHandler(IStudioUnitOfWork uow, TimeProvider clock,
    ICurrentUserService currentUser, ICurrentTenantService tenantService, IOptions<ReleaseNoteSyncOptions> sync)
    : IRequestHandler<CreateReleaseNoteItemCommand, Result<int>>
{
    public async Task<Result<int>> Handle(CreateReleaseNoteItemCommand request, CancellationToken ct)
    {
        if (sync.Value.IsReplica)
            return Result.Forbidden(ReleaseNoteRules.ReplicaMessage).Failed<int>();

        ReleaseNoteItem item = null;
        var saved = await uow.ExecuteInTransactionAsync(async tct =>
        {
            // One writer at a time: two first items of a day must not both create the day (unique date).
            await uow.AcquireExclusiveLockAsync(ReleaseNoteRules.Lock, tct);

            var now = clock.GetUtcNow();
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

            item = new ReleaseNoteItem
            {
                ReleaseNote = note,
                Category = request.Category,
                Area = request.Area.Trim(),
                Title = request.Title.Trim(),
                Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
                SortOrder = order + 1,
                ModifiedAtUtc = now.UtcDateTime,
                ModifiedByTenantId = tenantService.CurrentTenant?.TenantId,
                ModifiedByUserId = currentUser.UserId
            };
            if (request.Publish)
                item.SetStatus(ReleaseNoteStatus.Published, now.UtcDateTime);
            uow.ReleaseNoteItems.Add(item);

            return await uow.SaveChangesAsync(tct);
        }, ct);

        return saved.Success ? Result<int>.Ok(item.Id) : saved.Failed<int>();
    }
}
