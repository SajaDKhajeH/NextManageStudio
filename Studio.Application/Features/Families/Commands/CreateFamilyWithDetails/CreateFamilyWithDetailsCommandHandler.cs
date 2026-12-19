using Studio.Application.Features.Families.Commands.Shared;
using Studio.Application.Features.Families.Events;
using Studio.Application.Features.Loyalty;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Loyalty;
using Studio.Domain.Entities.Tags;
using Studio.Domain.Events;
using Studio.Domain.Repositories;
using Studio.Domain.ValueObjects;
using Studio.Shared.Constants;
using Studio.Shared.Dtos.SettingJsons;

namespace Studio.Application.Features.Families.Commands.CreateFamilyWithDetails;

public class CreateFamilyWithDetailsCommandHandler(
    ISettingRepo settingRepo,
    IStudioUnitOfWork uow,
    IDomainEventDispatcher domainEventDispatcher,
    Studio.Application.Common.Interfaces.ICurrentTenantService currentTenantService
) : IRequestHandler<CreateFamilyWithDetailsCommand, Result<long>>
{
    public async Task<Result<long>> Handle(CreateFamilyWithDetailsCommand request, CancellationToken ct)
    {
        await using var transaction = await uow.BeginTransactionAsync(ct);

        // APP-205: canonical mobiles, locked so two concurrent registrations cannot both pass the duplicate check.
        if (request.Father != null) request.Father.Mobile = FamilyMobileGuard.Normalize(request.Father.Mobile);
        if (request.Mother != null) request.Mother.Mobile = FamilyMobileGuard.Normalize(request.Mother.Mobile);
        await FamilyMobileGuard.LockAsync(uow, currentTenantService, ct, request.Father?.Mobile, request.Mother?.Mobile);

        // Loyalty club: validate the referrer before anything is written (an early return rolls the transaction back).
        if (request.ReferredByFamilyId.HasValue)
        {
            if (!await LoyaltyRules.IsEnabledAsync(uow, currentTenantService.CurrentTenant.TenantId, ct))
                return Result<long>.Forbidden(LoyaltyRules.DisabledMessage);
            if (!await uow.Families.AnyAsync(x => x.Id == request.ReferredByFamilyId.Value, ct))
                return Result<long>.Invalid("معرف انتخاب‌شده پیدا نشد");
        }

        // APP-204: no catch-all — infrastructure failures reach the global exception handler (never ex.Message to the
        // client); an exception before the commit rolls the transaction back when it is disposed.
        {
            Result saveResult;

            long? fatherId = null;
            if (request.Father.HasData())
            {
                if (!string.IsNullOrEmpty(request.Father.Mobile)
                    && await FamilyMobileGuard.IsUsedByAnotherFamilyAsync(uow, request.Father.Mobile, null, ct))
                {
                    return Result<long>.Conflict("شماره موبایل پدر قبلا در سیستم ذخیره شده!");
                }
                var fatherBirthDate = new PersianDate(request.Father.BirthDate);
                fatherId = 0;
                var father = new Person
                {
                    FirstName = request.Father.FirstName ?? "-",
                    LastName = request.Father.LastName ?? "-",
                    Mobile = request.Father.Mobile,
                    BirthDate = fatherBirthDate.Date,
                    BirthDateMiladi = fatherBirthDate.MiladiDate,
                    Gender = request.Father.Gender,
                };
                uow.Persons.Add(father);
                saveResult = await uow.SaveChangesAsync(ct);
                if (saveResult.Success)
                {
                    fatherId = father.Id;
                }
                else
                {
                    return Result<long>.Failed(saveResult.Message);
                }
            }

            long? motherId = null;
            if (request.Mother.HasData())
            {
                if (!string.IsNullOrEmpty(request.Mother.Mobile)
                    && await FamilyMobileGuard.IsUsedByAnotherFamilyAsync(uow, request.Mother.Mobile, null, ct))
                {
                    return Result<long>.Conflict("شماره موبایل مادر قبلا در سیستم ذخیره شده!");
                }
                var motherBirthDate = new PersianDate(request.Mother.BirthDate);
                motherId = 0;
                var mother = new Person
                {
                    FirstName = request.Mother.FirstName ?? "-",
                    LastName = request.Mother.LastName ?? "-",
                    Mobile = request.Mother.Mobile,
                    BirthDate = motherBirthDate.Date,
                    BirthDateMiladi = motherBirthDate.MiladiDate,
                    Gender = request.Mother.Gender,
                };
                uow.Persons.Add(mother);
                saveResult = await uow.SaveChangesAsync(ct);
                if (saveResult.Success)
                {
                    motherId = mother.Id;
                }
                else
                {
                    return Result<long>.Failed(saveResult.Message);
                }
            }
            string familyTitle = null;
            if (request.IsFromFastRegister)
            {
                var key = SettingKeys.CustomerFastRegisterPriority;
                var fastRegisterConfig = await settingRepo.GetJsonSettingAsync<FastRegisterJsonModel[]>(key, ct);
                if (fastRegisterConfig != null && fastRegisterConfig.Any())
                {
                    #region Child
                    var firstConfig = fastRegisterConfig.OrderBy(x => x.Priority).First();
                    if (firstConfig.Name.ToLower() == SettingKeys.JsonKeys.FastRegister.Child)
                    {
                        var firstChild = request.Children?.FirstOrDefault();
                        familyTitle = firstChild?.FirstName;
                        if (!string.IsNullOrEmpty(firstChild?.LastName))
                        {
                            if (familyTitle == null)
                                familyTitle = firstChild.LastName;
                            else
                                familyTitle += $" {firstChild.LastName}";
                        }
                    }
                    #endregion
                    #region Mother
                    else if (firstConfig.Name.ToLower() == SettingKeys.JsonKeys.FastRegister.Mother)
                    {
                        familyTitle = request.Mother?.FirstName;
                        if (!string.IsNullOrEmpty(request.Mother?.LastName))
                        {
                            if (familyTitle == null)
                                familyTitle = request.Mother.LastName;
                            else
                                familyTitle += $" {request.Mother.LastName}";
                        }
                    }
                    #endregion
                    #region Father
                    else if (firstConfig.Name.ToLower() == SettingKeys.JsonKeys.FastRegister.Father)
                    {
                        familyTitle = request.Father?.FirstName;
                        if (!string.IsNullOrEmpty(request.Father?.LastName))
                        {
                            if (familyTitle == null)
                                familyTitle = request.Father.LastName;
                            else
                                familyTitle += $" {request.Father.LastName}";
                        }
                    }
                    #endregion
                }
            }

            var marriageDate = new PersianDate(request.MarriageDate);
            var family = new Family
            {
                Title = familyTitle ?? request.Title,
                FatherId = fatherId,
                MotherId = motherId,
                Description = request.Desc ?? "",
                DiscoveryMethodId = request.DiscoveryMethodId,
                MarriageDate = marriageDate.Date,
                MarriageDateMiladi = marriageDate.MiladiDate,
                Tel = request.Phone ?? "",
                Address = request.Address ?? "",
                Active = request.Active,
                RequireSettlementForMediaApproval = request.RequireSettlementForMediaApproval,

                FamilyTags = new List<FamilyTag>()
            };

            if (request.TagIds?.Any() ?? false)
            {
                foreach (var tagId in request.TagIds)
                {
                    family.FamilyTags.Add(new FamilyTag { TagId = tagId });
                }
            }

            uow.Families.Add(family);
            saveResult = await uow.SaveChangesAsync(ct);
            if (!saveResult.Success)
            {
                return Result<long>.Failed(saveResult.Message);
            }

            if (request.Children != null)
            {
                foreach (var childDto in request.Children)
                {
                    var childBirthDate = new PersianDate(childDto.BirthDate);
                    var child = new Child
                    {
                        FamilyId = family.Id,
                        FirstName = childDto.FirstName,
                        LastName = ChildNames.Clean(childDto.LastName),
                        Gender = childDto.Gender,
                        BirthDate = childBirthDate.Date,
                        BirthDateMiladi = childBirthDate.MiladiDate,
                        HospitalId = childDto.HospitalId
                    };
                    uow.Children.Add(child);
                }
            }

            if (request.ReferredByFamilyId.HasValue)
            {
                uow.LoyaltyReferrals.Add(new LoyaltyReferral
                {
                    ReferrerFamilyId = request.ReferredByFamilyId.Value,
                    ReferredFamilyId = family.Id
                });
            }

            family.AddDomainEvent(new FamilyRegisterEvent
            {
                FamilyTitle = family.Title,
                FatherMobile = request.Father?.Mobile,
                MotherMobile = request.Mother?.Mobile,
                FatherId = family?.FatherId,
                MotherId = family?.MotherId
            });

            saveResult = await uow.SaveChangesAsync(ct);
            if (!saveResult.Success)
            {
                family.ClearDomainEvents();
                return Result<long>.Failed(saveResult.Message);
            }

            await transaction.CommitAsync(ct);

            await domainEventDispatcher.DispatchEventsAsync(family.DomainEvents, ct);
            family.ClearDomainEvents();

            return Result<long>.Ok(family.Id);
        }
    }
}