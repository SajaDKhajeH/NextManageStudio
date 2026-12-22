using Studio.Application.Common.Interfaces;
using Studio.Domain.Events;
using Studio.Domain.Entities;
using Studio.Application.Features.Schedules.Notifications;
using Studio.Application.Features.Finance;

namespace Studio.Application.Features.Transactions.Commands.CreatePayment;

public class CreatePaymentCommandHandler(
    IStudioUnitOfWork uow,
    IDomainEventDispatcher domainEventDispatcher,
    ICurrentUserService currentUserService,
    ICurrentTenantService currentTenantService,
    IScheduleNotifications appointmentNotifications
    ) : IRequestHandler<CreatePaymentCommand, Result<long>>
{
    public async Task<Result<long>> Handle(CreatePaymentCommand request, CancellationToken ct)
    {
        var operationId = Guid.NewGuid();
        Transaction pay = null;
        var result = await uow.ExecuteInTransactionAsync(async tct =>
        {
            await uow.AcquireExclusiveLockAsync(
                ScheduleNotificationLock.For(currentTenantService.CurrentTenant.TenantId), tct);
            long[] scheduleIds = request.ScheduleId is > 0 ? [request.ScheduleId.Value] : [];
            var before = await appointmentNotifications.CaptureSchedulesAsync(scheduleIds, tct);

            var built = await PaymentBuilder.BuildAsync(uow, currentUserService, currentTenantService, request, tct);
            if (!built.Success)
                return built.Failed<long>();
            pay = built.Data;

            // Finance V3: split the amount across invoices under the customer's lock (taken after the schedule lock).
            var session = await FinanceSession.OpenAsync(uow, currentTenantService.CurrentTenant.TenantId, pay.FamilyId, tct);
            var allocated = session.AllocateReceipt(pay, request.Allocation, strict: request.Allocation != null);
            if (!allocated.Success)
                return allocated.Failed<long>();

            var saved = await uow.SaveChangesAsync(tct);
            if (!saved.Success)
                return saved.Failed<long>();

            var after = await appointmentNotifications.CaptureSchedulesAsync(scheduleIds, tct);
            await appointmentNotifications.StageAsync(before, after, operationId, tct);
            saved = await uow.SaveChangesAsync(tct);
            return saved.Success ? Result<long>.Ok(pay.Id) : saved.Failed<long>();
        }, ct);
        if (!result.Success)
        {
            pay?.ClearDomainEvents();
            return result;
        }

        await domainEventDispatcher.DispatchEventsAsync(pay.DomainEvents, ct);
        pay.ClearDomainEvents();
        return result;
    }
}
