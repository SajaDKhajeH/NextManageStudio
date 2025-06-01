namespace Studio.Application.Features.Payments.Commands.DeletePayment;

public class DeletePaymentCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<DeletePaymentCommand, Result>
{
    public async Task<Result> Handle(DeletePaymentCommand request, CancellationToken cancellationToken)
    {
        var pay = await uow.Payments.FindAsync(request.Id, cancellationToken);

        if (pay == null)
        {
            return Result.Failed("Pay not found.");
        }

        uow.Payments.Remove(pay);

        var result = await uow.SaveChangesAsync(cancellationToken);
        return result;
    }
}