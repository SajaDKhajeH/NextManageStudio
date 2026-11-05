using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Families.Events;
using Studio.Application.Features.Schedules.Events;
using Studio.Application.Features.Transactions.Events;
using Studio.Domain.Entities;
using Studio.Domain.Enums;
using Studio.Domain.Events;
using Studio.Domain.ValueObjects;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Schedules.Commands.CreateApointment;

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

        try
        {
            Result saveResult;
            Family family = null;
            //check from family because family delete is checking but person not checks (not delete when family delete)
            if (string.IsNullOrEmpty(request.Mobile))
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
                family = await uow.Families
                    .Where(x =>
                                x.Father.Mobile == request.Mobile ||
                                x.Mother.Mobile == request.Mobile)
                    .SingleOrDefaultAsync(ct);

                if (family == null)
                {
                    var mother = new Person
                    {
                        Mobile = request.Mobile,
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

                var isReservedQuery = uow.Schedules
                  .Where(x => x.IsCanceled == false)
                  .Where(x => x.Date == persianDate.Date)
                  .Where(x => x.Time < requestEnd && x.EndTime > requestStart);

                var isReserved = await isReservedQuery.AnyAsync(ct);
                if (isReserved)
                {
                    await transaction.RollbackAsync(ct);
                    return Result<long>.Conflict("این تاریخ و ساعت برای خانواده ای دیگری رزرو شده است");
                }

                var hasScheduleInThisTime = await uow.Schedules
                    .Where(x => x.IsCanceled == false)
                    .Where(x => x.Date == persianDate.Date)
                    .Where(x => x.Time < requestEnd && x.EndTime > requestStart)
                    .Where(x => x.FamilyId == family.Id)
                    .AnyAsync(ct);

                if (hasScheduleInThisTime)
                {
                    await transaction.RollbackAsync(ct);
                    return Result<long>.Conflict("برای این خانواده در این بازه زمانی، نوبت دیگری ثبت شده!");
                }
            }


            var schedule = new Schedule
            {
                Date = persianDate.Date,
                MiladiDate = persianDate.MiladiDate.Value,
                Description = request.Desc ?? "",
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

            var pay = new Transaction
            {
                FamilyId = family.Id,
                ScheduleId = schedule.Id,
                BesPrice = request.DepositPrice,
                Date = DateTime.Now.ToShamsi(),
                MiladiDate = DateTime.Now,
                PayRegard = Domain.Enums.PayRegards.ScheduleDeposit,
                CreatedById = Constants.SeedConstants.AdminId,
                Description = "ثبت خودکار از طریق وب سایت "
            };

            uow.Transactions.Add(pay);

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


            var payEvent = new CreateTransactionEvent
            {
                Date = pay.Date,
                FamilyTitle = family.Title,
                MotherMobile = request.Mobile,
                MotherId = family.MotherId,
                FatherId = family.FatherId,
                Price = request.DepositPrice.ToFinanPrice(),
                //family.DebitPrice.ToFinanPrice(),
                Time = pay.MiladiDate.TimeOfDay.ToTime(),
                PayRegard = pay.PayRegard,
                ScheduleId = pay.ScheduleId,
                InvoiceId = pay.InvoiceId,
                ProjectId = pay.ProjectId,
            };
            //if (request.IsCustomerOnlinePayment ?? false)
            //{
            //    payEvent.Receiver = currentTenantService.CurrentTenant.TenantName;
            //}
            //else
            //{
            //    payEvent.Receiver = await currentUserService.GetFullNameAsync(ct);
            //}
            pay.AddDomainEvent(payEvent);

            #region Dispatch events
            await domainEventDispatcher.DispatchEventsAsync(family.DomainEvents, ct);
            family.ClearDomainEvents();

            await domainEventDispatcher.DispatchEventsAsync(pay.DomainEvents, ct);
            pay.ClearDomainEvents();

            await domainEventDispatcher.DispatchEventsAsync(schedule.DomainEvents, ct);
            schedule.ClearDomainEvents();
            #endregion


            return Result<long>.Ok(schedule.Id);

        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync(ct);
            return Result<long>.Failed(ex.Message);
        }
    }
}