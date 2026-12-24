using Studio.Application.Features.Families.Commands.Shared;
using Studio.Application.Common.Interfaces;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Tags;
using Studio.Domain.ValueObjects;

namespace Studio.Application.Features.Families.Commands.UpdateFamilyWithDetails;

public class UpdateFamilyWithDetailsCommandHandler(IStudioUnitOfWork uow, ICurrentTenantService currentTenantService)
    : IRequestHandler<UpdateFamilyWithDetailsCommand, Result<long>>
{
    public async Task<Result<long>> Handle(UpdateFamilyWithDetailsCommand request, CancellationToken ct)
    {
        await using var transaction = await uow.BeginTransactionAsync(ct);

        // APP-205: canonical mobiles, locked for the check-then-write below.
        if (request.Father != null) request.Father.Mobile = FamilyMobileGuard.Normalize(request.Father.Mobile);
        if (request.Mother != null) request.Mother.Mobile = FamilyMobileGuard.Normalize(request.Mother.Mobile);
        await FamilyMobileGuard.LockAsync(uow, currentTenantService, ct, request.Father?.Mobile, request.Mother?.Mobile);

        // APP-204: no catch-all — infrastructure failures reach the global exception handler (never ex.Message to the
        // client); an exception before the commit rolls the transaction back when it is disposed.

        // APP-206: the family first (NotFound instead of SingleAsync), so parent ids can be checked against it.
        var family = await uow.Families
            .Include(x => x.Father)
            .Include(x => x.Mother)
            .Include(x => x.Children)
            .Include(x => x.FamilyTags).ThenInclude(x => x.Tag)
            .Where(x => x.Id == request.Id)
            .FirstOrDefaultAsync(ct);
        if (family == null)
        {
            return Result<long>.NotFound("خانواده ای با این شناسه یافت نشد");
        }

        // APP-206: a parent id must be THIS family's parent (was: any person of the tenant could be rewritten,
        // re-linked or deleted by id).
        if (request.Father?.Id is { } requestFatherId && requestFatherId != family.FatherId)
        {
            return Result<long>.Invalid("پدر ارسال‌شده متعلق به این خانواده نیست");
        }
        if (request.Mother?.Id is { } requestMotherId && requestMotherId != family.MotherId)
        {
            return Result<long>.Invalid("مادر ارسال‌شده متعلق به این خانواده نیست");
        }

        if (request.Father?.HasData() == true
            && !string.IsNullOrEmpty(request.Father.Mobile)
            && await FamilyMobileGuard.IsUsedByAnotherFamilyAsync(uow, request.Father.Mobile, request.Id, ct))
        {
            // APP-205: any other family, whether or not the parent is new.
            return Result<long>.Conflict("شماره موبایل پدر قبلا در سیستم ذخیره شده!");
        }
        if (request.Mother?.HasData() == true
            && !string.IsNullOrEmpty(request.Mother.Mobile)
            && await FamilyMobileGuard.IsUsedByAnotherFamilyAsync(uow, request.Mother.Mobile, request.Id, ct))
        {
            return Result<long>.Conflict("شماره موبایل مادر قبلا در سیستم ذخیره شده!");
        }

        family.Father = UpsertParent(family.Father, request.Father);
        family.Mother = UpsertParent(family.Mother, request.Mother);

        var marriageDate = new PersianDate(request.MarriageDate);
        family.Title = request.Title;
        family.Description = request.Desc ?? "";   // APP-206: same coalescing as Create
        family.MarriageDate = marriageDate.Date;
        family.MarriageDateMiladi = marriageDate.MiladiDate;
        family.DiscoveryMethodId = request.DiscoveryMethodId;
        family.Tel = request.Phone ?? "";
        family.Address = request.Address ?? "";
        family.Active = request.Active;
        family.RequireSettlementForMediaApproval = request.RequireSettlementForMediaApproval;

        var oldTagIds = family.FamilyTags.Select(x => x.TagId).ToHashSet();
        var newTagIds = (request.TagIds ?? new List<long>()).ToHashSet();

        var tagsToRemove = family.FamilyTags.Where(x => !newTagIds.Contains(x.TagId)).ToList();
        foreach (var pt in tagsToRemove)
        {
            uow.FamilyTags.Remove(pt);
        }

        foreach (var tagId in newTagIds.Where(id => !oldTagIds.Contains(id)))
        {
            uow.FamilyTags.Add(new FamilyTag
            {
                FamilyId = family.Id,
                TagId = tagId
            });
        }

        // APP-206: a missing children list means "no children" (was a NullReferenceException).
        var children = request.Children ?? [];
        var oldChildren = family.Children.ToList();
        var deleteChildren = oldChildren.Where(x => !children.Any(y => y.Id == x.Id)).ToList();
        if (deleteChildren.Any())
            uow.Children.RemoveRange(deleteChildren);

        foreach (var childDto in children)
        {
            var child = oldChildren.SingleOrDefault(x => x.Id == childDto.Id);
            if (child == null)
            {
                child = new Child { FamilyId = family.Id };
                uow.Children.Add(child);
            }

            child.FirstName = childDto.FirstName;
            // null = the client does not know the field (older forms): keep what is stored; "" clears it.
            if (childDto.LastName is not null)
                child.LastName = ChildNames.Clean(childDto.LastName);
            child.Gender = childDto.Gender;
            var childBirthDate = new PersianDate(childDto.BirthDate);
            child.BirthDate = childBirthDate.Date;
            child.BirthDateMiladi = childBirthDate.MiladiDate;
            child.HospitalId = childDto.HospitalId;
        }

        // APP-206: one SaveChanges (new parents are inserted through the navigation).
        var saveResult = await uow.SaveChangesAsync(ct);
        if (!saveResult.Success)
        {
            return saveResult.Failed<long>();
        }

        await transaction.CommitAsync(ct);
        return Result<long>.Ok(family.Id);
    }

    /// <summary>
    /// The family's parent after the update: updated in place, created when the family had none, or unlinked (null)
    /// when the request carries no data for it. <paramref name="current"/> is the family's own parent (checked above).
    /// An unlinked person is kept, not deleted: persons outlive their family anyway (notifications, logins and history
    /// reference them), and only linked parents count for the one-family-per-mobile rule.
    /// </summary>
    private static Person UpsertParent(Person current, Shared.PersonDto dto)
    {
        if (dto == null || !dto.HasData())
            return null;

        var person = current ?? new Person();
        var birthDate = new PersianDate(dto.BirthDate);
        person.FirstName = dto.FirstName ?? "-";
        person.LastName = dto.LastName ?? "-";
        person.Mobile = dto.Mobile;
        person.BirthDate = birthDate.Date;
        person.BirthDateMiladi = birthDate.MiladiDate;
        person.Gender = dto.Gender;
        return person;
    }
}
