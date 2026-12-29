using FluentValidation;
using Studio.Application.Common.Interfaces;
using Studio.Domain.Entities.Projects;

namespace Studio.Application.Features.ProjectPhotos;

public class CustomerPhotoDto
{
    public long Id { get; set; }
    public string Code { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    /// <summary><c>none</c> | <c>approved</c> | <c>changes</c></summary>
    public string Decision { get; set; }
    /// <summary>What the customer wrote.</summary>
    public string Note { get; set; }
    public long Version { get; set; }
}

public sealed record CustomerProjectPhotosDto(long ProjectId, List<CustomerPhotoDto> Photos);

/// <summary>The photos of the signed-in customer's own projects. Empty while they must settle first.</summary>
public sealed record GetCustomerPhotosQuery : IRequest<Result<List<CustomerProjectPhotosDto>>>;

public sealed class GetCustomerPhotosQueryHandler(IStudioUnitOfWork uow, IProjectPhotoStore store, ICurrentUserService currentUser)
    : IRequestHandler<GetCustomerPhotosQuery, Result<List<CustomerProjectPhotosDto>>>
{
    public async Task<Result<List<CustomerProjectPhotosDto>>> Handle(GetCustomerPhotosQuery request, CancellationToken ct)
    {
        if (await CustomerPhotoGate.FamilyIdAsync(uow, currentUser.UserId, ct) is not { } familyId
            || await CustomerPhotoGate.IsLockedAsync(uow, familyId, ct))
            return Result<List<CustomerProjectPhotosDto>>.Ok([]);

        return Result<List<CustomerProjectPhotosDto>>.Ok((await store.OfFamilyAsync(familyId, ct))
            .GroupBy(x => x.ProjectId)
            .Select(g => new CustomerProjectPhotosDto(g.Key, g.Select(x => new CustomerPhotoDto
            {
                Id = x.Id, Code = x.Code, Width = x.Width, Height = x.Height, Decision = PhotoDecisionNames.Of(x.Decision),
                Note = x.CustomerNote, Version = ProjectPhotoRules.VersionOf(x)
            }).ToList()))
            .ToList());
    }
}

/// <summary>Checked for every single image: whose photo it is, and whether the family has settled.</summary>
public sealed record GetCustomerPhotoImageQuery(long Id, bool Full) : IRequest<byte[]>;

public sealed class GetCustomerPhotoImageQueryHandler(
    IStudioUnitOfWork uow, IProjectPhotoStore store, ICurrentUserService currentUser, ITenantFileStorage files, IStorageSecretProtector secrets)
    : IRequestHandler<GetCustomerPhotoImageQuery, byte[]>
{
    public async Task<byte[]> Handle(GetCustomerPhotoImageQuery request, CancellationToken ct)
    {
        if (await CustomerPhotoGate.FamilyIdAsync(uow, currentUser.UserId, ct) is not { } familyId
            || await store.FindReadyAsync(request.Id, ct) is not { } photo
            || !await uow.Projects.AnyAsync(x => x.Id == photo.ProjectId && x.FamilyId == familyId, ct)
            || await CustomerPhotoGate.IsLockedAsync(uow, familyId, ct)
            || await StudioStorage.CurrentAsync(store, secrets, ct) is not { } connection)
            return null;
        return await files.ReadAsync(connection, ProjectPhotoRules.PathOf(photo, !request.Full), cache: !request.Full, ct);
    }
}

public sealed record PhotoDecisionItem(long Id, bool Approved, string Note, long Version);

public sealed record SavePhotoDecisionsCommand(long ProjectId, List<PhotoDecisionItem> Items) : IRequest<Result>;

public sealed class SavePhotoDecisionsCommandValidator : AbstractValidator<SavePhotoDecisionsCommand>
{
    public SavePhotoDecisionsCommandValidator()
    {
        RuleFor(x => x.Items).NotEmpty().WithMessage("نظری برای ثبت انتخاب نشده است");
        RuleFor(x => x.Items).Must(x => x == null || x.Count <= 1000 && x.Select(i => i.Id).Distinct().Count() == x.Count)
            .WithMessage("فهرست عکس‌ها معتبر نیست");
        RuleForEach(x => x.Items).ChildRules(item =>
        {
            item.RuleFor(i => i.Note).MaximumLength(ProjectPhotoFile.NoteMaxLength).WithMessage("توضیح حداکثر ۵۰۰ نویسه است");
            item.RuleFor(i => i.Note).Must(n => !string.IsNullOrWhiteSpace(n)).When(i => !i.Approved)
                .WithMessage("برای درخواست اصلاح بنویسید چه چیزی تغییر کند");
        });
    }
}

public sealed class SavePhotoDecisionsCommandHandler(
    IStudioUnitOfWork uow, IProjectPhotoStore store, ICurrentUserService currentUser, TimeProvider clock)
    : IRequestHandler<SavePhotoDecisionsCommand, Result>
{
    public async Task<Result> Handle(SavePhotoDecisionsCommand request, CancellationToken ct)
    {
        // One answer for a foreign, a missing and a locked project, so ids cannot be probed.
        if (await CustomerPhotoGate.FamilyIdAsync(uow, currentUser.UserId, ct) is not { } familyId
            || !await uow.Projects.AnyAsync(x => x.Id == request.ProjectId && x.FamilyId == familyId, ct)
            || await CustomerPhotoGate.IsLockedAsync(uow, familyId, ct))
            return Result.NotFound("عکس‌های این پروژه در دسترس نیست");

        var photos = (await store.OfProjectAsync(request.ProjectId, ct)).ToDictionary(x => x.Id);
        if (request.Items.Any(i => !photos.TryGetValue(i.Id, out var photo) || ProjectPhotoRules.VersionOf(photo) != i.Version))
            return Result.Conflict("آتلیه بعضی از عکس‌ها را عوض کرده است. صفحه را تازه کنید و دوباره نظر بدهید");

        foreach (var item in request.Items)
        {
            var photo = photos[item.Id];
            photo.Decision = item.Approved ? PhotoDecision.Approved : PhotoDecision.ChangesRequested;
            photo.CustomerNote = item.Approved ? null : item.Note.Trim();
            photo.DecidedAtUtc = clock.GetUtcNow().UtcDateTime;
            photo.DecidedById = currentUser.UserId;
        }
        var saved = await uow.SaveChangesAsync(ct);
        return saved.Success ? Result.Ok("نظر شما برای آتلیه ثبت شد") : saved;
    }
}
