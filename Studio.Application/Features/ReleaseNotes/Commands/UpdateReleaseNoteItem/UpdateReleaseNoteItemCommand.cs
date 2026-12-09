using FluentValidation;
using Microsoft.Extensions.Options;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.ReleaseNotes.Sync;
using Studio.Domain.Entities.ReleaseNotes;
using Studio.Domain.Enums;

namespace Studio.Application.Features.ReleaseNotes.Commands.UpdateReleaseNoteItem;

public record UpdateReleaseNoteItemCommand(int Id, ReleaseNoteCategory Category, string Area, string Title,
    string Description, int SortOrder) : IRequest<Result>;

public class UpdateReleaseNoteItemCommandValidator : AbstractValidator<UpdateReleaseNoteItemCommand>
{
    public UpdateReleaseNoteItemCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);
        RuleFor(x => x.Category).IsInEnum().WithMessage("دسته‌بندی معتبر نیست");
        RuleFor(x => x.Area).NotEmpty().WithMessage("بخش را وارد کنید").MaximumLength(ReleaseNoteItem.AreaMaxLength);
        RuleFor(x => x.Title).NotEmpty().WithMessage("عنوان را وارد کنید").MaximumLength(ReleaseNoteItem.TitleMaxLength);
        RuleFor(x => x.Description).MaximumLength(ReleaseNoteItem.DescriptionMaxLength);
        RuleFor(x => x.SortOrder).InclusiveBetween(0, 10_000).WithMessage("ترتیب معتبر نیست");
    }
}

public class UpdateReleaseNoteItemCommandHandler(IStudioUnitOfWork uow, TimeProvider clock,
    ICurrentUserService currentUser, ICurrentTenantService tenantService, IOptions<ReleaseNoteSyncOptions> sync)
    : IRequestHandler<UpdateReleaseNoteItemCommand, Result>
{
    public async Task<Result> Handle(UpdateReleaseNoteItemCommand request, CancellationToken ct)
    {
        if (sync.Value.IsReplica)
            return Result.Forbidden(ReleaseNoteRules.ReplicaMessage);

        var item = await uow.ReleaseNoteItems.FirstOrDefaultAsync(x => x.Id == request.Id, ct);
        if (item == null)
            return Result.NotFound("مورد پیدا نشد");

        item.Category = request.Category;
        item.Area = request.Area.Trim();
        item.Title = request.Title.Trim();
        item.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        item.SortOrder = request.SortOrder;
        item.ModifiedAtUtc = clock.GetUtcNow().UtcDateTime;
        item.ModifiedByTenantId = tenantService.CurrentTenant?.TenantId;
        item.ModifiedByUserId = currentUser.UserId;

        var saved = await uow.SaveChangesAsync(ct);
        return saved.Success ? Result.Ok("ذخیره شد") : saved;
    }
}
