using Studio.Application.Common.Interfaces;
using Studio.Domain.Events;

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
        // Shared with cheque clearing (FE-HIGH-06), so a cleared cheque is recorded exactly like a direct payment.
        var built = await PaymentBuilder.BuildAsync(uow, currentUserService, currentTenantService, request, ct);
        if (!built.Success)
            return built.Failed<long>();
        var pay = built.Data;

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
