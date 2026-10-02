using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Transactions.Events;
using Studio.Domain.Entities;
using Studio.Domain.Events;
using Studio.Domain.ValueObjects;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Transactions.Commands.CreatePayment;

public class CreatePaymentCommandHandler(
    IStudioUnitOfWork uow,
    IDomainEventDispatcher domainEventDispatcher,
    ICurrentUserService currentUserService,
    ICurrentTenantService currentTenantService
    ) : IRequestHandler<CreatePaymentCommand, Result<long>>
{
    public async Task<Result<long>> Handle(CreatePaymentCommand request, CancellationToken ct)
    {
        var date = new PersianDate(request.Date);
        if (date.IsValidDate == false)
        {
            return Result<long>.Failed("تاریخ وارد شده معتبر نمی باشد");
        }

        if (!request.FamilyId.HasValue)
        {
            if (request.ProjectId.HasValue)
            {
                request.FamilyId = await uow.Projects
                    .Where(x => x.Id == request.ProjectId)
                    .Select(x => x.FamilyId)
                    .SingleAsync(ct);
            }
            else if (request.InvoiceId.HasValue)
            {
                request.FamilyId = await uow.Invoices
                    .Where(x => x.Id == request.InvoiceId)
                    .Select(x => x.FamilyId)
                    .SingleAsync(ct);
            }
            else
            {
                return Result<long>.Failed("برای دریافت هزینه باید خانواده یا پروژه مشخص باشد");
            }
        }

        var family = await uow.Families
            .Where(x => x.Id == request.FamilyId)
            .Select(x => new
            {
                x.FatherId,
                x.MotherId,
                x.Title,
                FatherMobile = x.Father == null ? "" : x.Father.Mobile,
                MotherMobile = x.Mother == null ? "" : x.Mother.Mobile,
                DebitPrice = x.Transactions.Sum(y => y.BedPrice - y.BesPrice)
            }).SingleAsync(ct);

        var miladiDate = date.MiladiDate.Value.Date + TimeOnly.Parse(request.Time).ToTimeSpan();

        var pay = new Transaction
        {
            FamilyId = request.FamilyId.Value,
            InvoiceId = request.InvoiceId,
            Date = request.Date,
            MiladiDate = miladiDate,
            PayTypeId = request.PayTypeId,
            TrackingCode = request.TrackingCode,
            Description = request.Desc,
            CashBankId = request.CashBankId,
            ProjectId = request.ProjectId,
            BedPrice = 0,
            BesPrice = request.Price,
            ScheduleId = request.ScheduleId,
        };
        if (request.ShortUrlPaymentType == Domain.Enums.ShortUrlPaymentTypes.ScheduleDeposit)
            pay.PayRegard = Domain.Enums.PayRegards.ScheduleDeposit;
        else
            pay.PayRegard = Domain.Enums.PayRegards.CustomerPay;

        uow.Transactions.Add(pay);

        var photoTopicTitle = "";
        if ((pay.ScheduleId ?? 0) > 0)
        {
            photoTopicTitle = await uow.Schedules
               .Where(x => x.Id == request.ScheduleId)
               .Include(x => x.PhotoTopic)
               .Select(x => x.PhotoTopic.Title)
               .SingleAsync(ct);
        }
        var payEvent = new CreateTransactionEvent
        {
            PhotoTopicTitle = photoTopicTitle,
            Date = pay.Date,
            FamilyTitle = family.Title,
            FatherMobile = family.FatherMobile,
            MotherMobile = family.MotherMobile,
            MotherId = family.MotherId,
            FatherId = family.FatherId,
            Price = request.Price.ToFinanPrice(),
            //family.DebitPrice.ToFinanPrice(),
            Time = request.Time,
            PayRegard = pay.PayRegard,
            ScheduleId = pay.ScheduleId,
            InvoiceId = pay.InvoiceId,
            ProjectId = pay.ProjectId,
        };
        if (request.IsCustomerOnlinePayment ?? false)
        {
            payEvent.Receiver = currentTenantService.CurrentTenant.TenantName;
        }
        else
        {
            payEvent.Receiver = await currentUserService.GetFullNameAsync(ct);
        }
        pay.AddDomainEvent(payEvent);

        var result = await uow.SaveChangesAsync(ct);

        if (!result.Success)
        {
            pay.ClearDomainEvents();
            return result.Failed<long>();
        }

        await domainEventDispatcher.DispatchEventsAsync(pay.DomainEvents, ct);
        pay.ClearDomainEvents();
        return Result<long>.Ok(pay.Id);
    }
}
