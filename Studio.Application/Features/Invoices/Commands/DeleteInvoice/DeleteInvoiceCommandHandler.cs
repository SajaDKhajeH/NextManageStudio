namespace Studio.Application.Features.Invoices.Commands.DeleteInvoice;

public class DeleteInvoiceCommandHandler(IStudioUnitOfWork uow)
 : IRequestHandler<DeleteInvoiceCommand, Result>
{
    public async Task<Result> Handle(DeleteInvoiceCommand request, CancellationToken cancellationToken = default)
    {
        var invoice = await uow.Invoices.FindAsync(request.Id);
        if (invoice == null)
            return Result.Failed("Invoice not found.");

        uow.Invoices.Remove(invoice);

        var result = await uow.SaveChangesAsync(cancellationToken);

        if (!result.Success)
            return Result.Failed(result.Message);

        return Result.Ok();
    }
}