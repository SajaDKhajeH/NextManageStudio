namespace Studio.Application.Features.Invoices.Commands.DeleteInvoice;

public class DeleteInvoiceCommandHandler(IStudioUnitOfWork uow)
 : IRequestHandler<DeleteInvoiceCommand, Result>
{
    private readonly IStudioUnitOfWork _uow = uow;

    public async Task<Result> Handle(DeleteInvoiceCommand request, CancellationToken cancellationToken = default)
    {
        var invoice = await _uow.Invoices.FindAsync(request.Id);
        if (invoice == null)
            return Result.Failed("Invoice not found.");

        _uow.Invoices.Remove(invoice);

        var result = await _uow.SaveChangesAsync(cancellationToken);

        if (!result.Success)
            return Result.Failed(result.Message);

        return Result.Ok();
    }
}