namespace Studio.Application.Features.Invoices.Commands.DeleteInvoice;

public class DeleteInvoiceCommandHandler(IStudioUnitOfWork uow)
 : IRequestHandler<DeleteInvoiceCommand, Result>
{
    public async Task<Result> Handle(DeleteInvoiceCommand request, CancellationToken cancellationToken)
    {
        var invoice = await uow.Invoices.FindAsync(request.Id, cancellationToken);
        if (invoice == null)
            return Result.Failed("Invoice not found.");

        var payments = await uow.Transactions
            .Where(x => x.InvoiceId == request.Id)
            .ToListAsync(cancellationToken);

        if (payments.Any(x => x.PayRegard != Domain.Enums.PayRegards.InvoiceDiscount && x.PayRegard != Domain.Enums.PayRegards.InvoicePrice))
        {
            return Result.Failed("برای این فاکتور پرداختی ثبت شده و امکان حذف آن وجود ندارد");
        }

        foreach (var pay in payments)
        {
            uow.Transactions.Remove(pay);
        }

        uow.Invoices.Remove(invoice);

        var result = await uow.SaveChangesAsync(cancellationToken);

        if (!result.Success)
            return Result.Failed(result.Message);

        return Result.Ok();
    }
}