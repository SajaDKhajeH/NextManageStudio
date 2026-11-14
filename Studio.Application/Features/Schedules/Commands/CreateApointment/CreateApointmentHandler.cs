using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Families.Events;
using Studio.Application.Features.Schedules.Events;
using Studio.Domain.Entities;
using Studio.Domain.Enums;
using Studio.Domain.Events;
using Studio.Domain.ValueObjects;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Schedules.Commands.CreateApointment;

/// <summary>
/// Public (tenant website, <c>x-api-key</c>) booking. SEC-S01: the caller is trusted to book, not to post money — the
/// claimed deposit is recorded on the booking as an unverified note and never written to the ledger; staff confirm
/// payments through the normal Pay flow (or our verified gateway link). Bookings attach to an existing family by mobile
/// without ownership proof, so they are labelled as unverified online bookings.
/// </summary>
public class CreateApointmentHandler(
    IStudioUnitOfWork uow,
    ICurrentTenantService currentTenantService,
    IDomainEventDispatcher domainEventDispatcher
) : IRequestHandler<CreateApointmentCommand, Result<long>>
{

    public async Task<Result<long>> Handle(
        CreateApointmentCommand request,
        CancellationToken ct)
    {
        var persianDate = new PersianDate(request.Date);

        var photoTopicId = await uow.Items
              .Where(x => x.CategoryId == (short)Categories.ProjectType)
              .Where(x => x.Active == true)
              .OrderBy(x => x.Priority)
              .Select(x => x.Id)
              .FirstOrDefaultAsync(ct);

        if (photoTopicId <= 0)
        {
            return Result<long>.Failed("ابتدا باید موضوعات را ثبت نمایید!");
        }

        await using var transaction = await uow.BeginTransactionAsync(ct);
        // CRIT-06: serialize online bookings for this tenant/day (public endpoint, highest concurrency).
        await uow.AcquireExclusiveLockAsync(
            ScheduleBookingLock.For(currentTenantService.CurrentTenant.TenantId, persianDate.Date), ct);

        // APP-205: canonical mobile and the family-mobile lock (same as staff registration) before find-or-create.
        var mobile = Families.FamilyMobileGuard.Normalize(request.Mobile);
        await Families.FamilyMobileGuard.LockAsync(uow, currentTenantService, ct, mobile);

        // APP-204: no catch-all — infrastructure failures reach the global exception handler (never ex.Message to the
        // client); an exception before the commit rolls the transaction back when it is disposed.
        {
            Result saveResult;
            Family family = null;
            //check from family because family delete is checking but person not checks (not delete when family delete)
            if (string.IsNullOrEmpty(mobile))
            {
                family = new Family()
                {
                    Title = request.Title,
                    Active = true,
                    Address = ""
                };
                uow.Families.Add(family);
                saveResult = await uow.SaveChangesAsync(ct);
                if (!saveResult.Success)
                {
                    await transaction.RollbackAsync(ct);
                    return Result<long>.Failed(saveResult.Message);
                }
            }
            else
            {
                // Deterministic when legacy data has several families with this mobile (SingleOrDefault threw).
                family = await uow.Families
                    .Where(x =>
                                x.Father.Mobile == mobile ||
                                x.Mother.Mobile == mobile)
                    .OrderBy(x => x.Id)
                    .FirstOrDefaultAsync(ct);

                if (family == null)
                {
                    var mother = new Person
                    {
                        Mobile = mobile,
                        Gender = Domain.Enums.Gender.Female
                    };
                    uow.Persons.Add(mother);
                    saveResult = await uow.SaveChangesAsync(ct);

                    if (!saveResult.Success)
                    {
                        await transaction.RollbackAsync(ct);
                        return Result<long>.Failed(saveResult.Message);
                    }
                    family = new Family()
                    {
                        Title = request.Title,
                        MotherId = mother.Id,
                        Active = true,
                        Address = "",
                    };
                    uow.Families.Add(family);
                    saveResult = await uow.SaveChangesAsync(ct);
                    if (!saveResult.Success)
                    {
                        await transaction.RollbackAsync(ct);
                        return Result<long>.Failed(saveResult.Message);
                    }


                    family.AddDomainEvent(new FamilyRegisterEvent
                    {
                        FamilyTitle = family.Title,
                        MotherMobile = family.Mother?.Mobile,
                        MotherId = family.MotherId
                    });

                    saveResult = await uow.SaveChangesAsync(ct);
                    if (!saveResult.Success)
                    {
                        await transaction.RollbackAsync(ct);
                        family.ClearDomainEvents();
                        return Result<long>.Failed(saveResult.Message);
                    }
                }
            }

            if (request.Time.HasValue)
            {
                var requestStart = request.Time.Value;
                var requestEnd = requestStart.Add(TimeSpan.FromMinutes(request.Duration));

                var isReserved = await uow.Schedules.IsSlotTakenAsync(persianDate.Date, requestStart, requestEnd, hallId: null, ct);
                if (isReserved)
                {
                    await transaction.RollbackAsync(ct);
                    return Result<long>.Conflict("این تاریخ و ساعت برای خانواده ای دیگری رزرو شده است");
                }

                var hasScheduleInThisTime = await uow.Schedules.FamilyHasOverlapAsync(persianDate.Date, requestStart, requestEnd, family.Id, ct);

                if (hasScheduleInThisTime)
                {
                    await transaction.RollbackAsync(ct);
                    return Result<long>.Conflict("برای این خانواده در این بازه زمانی، نوبت دیگری ثبت شده!");
                }

                // APP-203: the tenant's work hours / slot interval apply to online bookings too (no hall → no shifts).
                var workingTime = await ScheduleAvailability.ValidateWorkingTimeAsync(
                    uow, currentTenantService.CurrentTenant.TenantId, hallId: null, persianDate.MiladiDateOnly,
                    requestStart, requestEnd, request.Duration, ct);
                if (!workingTime.Success)
                {
                    await transaction.RollbackAsync(ct);
                    return workingTime.Failed<long>();
                }
            }


            var schedule = new Schedule
            {
                Date = persianDate.Date,
                MiladiDate = persianDate.MiladiDate.Value,
                Description = OnlineBookingNote.Describe(request.Desc, request.DepositPrice),
                Duration = request.Duration,
                FamilyId = family.Id,
                Time = request.Time,
                CreatedById = Constants.SeedConstants.AdminId,
                PhotoTopicId = photoTopicId
            };
            uow.Schedules.Add(schedule);

            saveResult = await uow.SaveChangesAsync(ct);
            if (!saveResult.Success)
            {
                await transaction.RollbackAsync(ct);
                return Result<long>.Failed(saveResult.Message);
            }

            await transaction.CommitAsync(ct);

            schedule.AddDomainEvent(new CreateScheduleEvent
            {
                ScheduleId = schedule.Id,
                Date = schedule.Date,
                Time = schedule.Time?.ToTime(),
                FamilyTitle = family.Title,
                MotherMobile = family.Mother?.Mobile,
                FatherMobile = family.Father?.Mobile,
                MotherId = family.MotherId,
                FatherId = family.FatherId,
                IsTimeChangeEvent = false
            });


            #region Dispatch events
            await domainEventDispatcher.DispatchEventsAsync(family.DomainEvents, ct);
            family.ClearDomainEvents();

            await domainEventDispatcher.DispatchEventsAsync(schedule.DomainEvents, ct);
            schedule.ClearDomainEvents();
            #endregion


            return Result<long>.Ok(schedule.Id);

        }
    }
}