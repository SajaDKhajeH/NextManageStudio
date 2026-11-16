using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Transactions.Events;
using Studio.Domain.Entities;
using Studio.Domain.ValueObjects;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Transactions.Commands.CreatePayment;

/// <summary>
/// Builds a customer payment (<see cref="Transaction"/> credit) exactly as <c>Pay/Create</c> records it, including its
/// <see cref="CreateTransactionEvent"/> (payment SMS). The transaction is added to the unit of work but <b>not saved</b>:
/// the caller saves it together with its own changes (e.g. a cleared cheque) and dispatches
/// <c>payment.DomainEvents</c> only after the commit succeeded.
/// </summary>
public static class PaymentBuilder
{
    public static async Task<Result<Transaction>> BuildAsync(
        IStudioUnitOfWork uow,
        ICurrentUserService currentUserService,
        ICurrentTenantService currentTenantService,
        CreatePaymentCommand request,
        CancellationToken ct)
    {
        var date = new PersianDate(request.Date);
        if (date.IsValidDate == false)
            return Result<Transaction>.Invalid("تاریخ وارد شده معتبر نمی باشد");
        if (!TimeOnly.TryParse(request.Time, out var time))
            return Result<Transaction>.Invalid("ساعت وارد شده معتبر نمی باشد");

        var familyId = request.FamilyId;
        if (!familyId.HasValue)
        {
            if (request.ProjectId.HasValue)
            {
                familyId = await uow.Projects
                    .Where(x => x.Id == request.ProjectId)
                    .Select(x => (long?)x.FamilyId)
                    .SingleOrDefaultAsync(ct);
            }
            else if (request.InvoiceId.HasValue)
            {
                familyId = await uow.Invoices
                    .Where(x => x.Id == request.InvoiceId)
                    .Select(x => (long?)x.FamilyId)
                    .SingleOrDefaultAsync(ct);
            }
            if (!familyId.HasValue)
                return Result<Transaction>.Invalid("برای دریافت هزینه باید خانواده یا پروژه مشخص باشد");
        }

        var family = await uow.Families
            .Where(x => x.Id == familyId)
            .Select(x => new
            {
                x.FatherId,
                x.MotherId,
                x.Title,
                FatherMobile = x.Father == null ? "" : x.Father.Mobile,
                MotherMobile = x.Mother == null ? "" : x.Mother.Mobile
            }).SingleOrDefaultAsync(ct);
        if (family == null)
            return Result<Transaction>.NotFound("مشتری یافت نشد");

        var pay = new Transaction
        {
            FamilyId = familyId.Value,
            InvoiceId = request.InvoiceId,
            Date = request.Date,
            MiladiDate = date.MiladiDate.Value.Date + time.ToTimeSpan(),
            PayTypeId = request.PayTypeId,
            TrackingCode = request.TrackingCode,
            Description = request.Desc,
            CashBankId = request.CashBankId,
            ProjectId = request.ProjectId,
            BedPrice = 0,
            BesPrice = request.Price,
            ScheduleId = request.ScheduleId,
            PayRegard = request.ShortUrlPaymentType == Domain.Enums.ShortUrlPaymentTypes.ScheduleDeposit
                ? Domain.Enums.PayRegards.ScheduleDeposit
                : Domain.Enums.PayRegards.CustomerPay
        };
        uow.Transactions.Add(pay);

        var photoTopicTitle = "";
        if ((pay.ScheduleId ?? 0) > 0)
        {
            photoTopicTitle = await uow.Schedules
               .Where(x => x.Id == request.ScheduleId)
               .Select(x => x.PhotoTopic.Title)
               .SingleOrDefaultAsync(ct) ?? "";
        }

        pay.AddDomainEvent(new CreateTransactionEvent
        {
            PhotoTopicTitle = photoTopicTitle,
            Date = pay.Date,
            FamilyTitle = family.Title,
            FatherMobile = family.FatherMobile,
            MotherMobile = family.MotherMobile,
            MotherId = family.MotherId,
            FatherId = family.FatherId,
            Price = request.Price.ToFinanPrice(),
            Time = request.Time,
            PayRegard = pay.PayRegard,
            ScheduleId = pay.ScheduleId,
            InvoiceId = pay.InvoiceId,
            ProjectId = pay.ProjectId,
            Receiver = (request.IsCustomerOnlinePayment ?? false)
                ? currentTenantService.CurrentTenant.TenantName
                : await currentUserService.GetFullNameAsync(ct)
        });

        return Result<Transaction>.Ok(pay);
    }
}
