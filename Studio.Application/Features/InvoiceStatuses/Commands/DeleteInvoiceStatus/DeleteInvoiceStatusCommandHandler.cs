namespace Studio.Application.Features.InvoiceStatuses.Commands.DeleteInvoiceStatus;

public class DeleteInvoiceStatusCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<DeleteInvoiceStatusCommand, Result>
{
    private readonly IStudioUnitOfWork _uow = uow;

    public async Task<Result> Handle(DeleteInvoiceStatusCommand request, CancellationToken cancellationToken)
    {
        var item = await _uow.InvoiceStatuses.FindAsync(request.Id, cancellationToken);

        if (item == null)
        {
            return Result.Failed("InvoiceStatus not found.");
        }

        _uow.InvoiceStatuses.Remove(item);

        var result = await _uow.SaveChangesAsync(cancellationToken);
        return result;
    }
}

