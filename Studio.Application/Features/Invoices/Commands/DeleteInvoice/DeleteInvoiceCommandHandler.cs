namespace Studio.Application.Features.Invoices.Commands.DeleteInvoice;

public class DeleteInvoiceCommandHandler(IStudioUnitOfWork applicationUnitOfWork)
 : IRequestHandler<DeleteInvoiceCommand, Result>
{
    private readonly IStudioUnitOfWork _uow = applicationUnitOfWork;

    public async Task<Result> Handle(DeleteInvoiceCommand request, CancellationToken cancellationToken = default)
    {
        // دریافت فاکتور با استفاده از ID
        var invoice = await _uow.Invoices.FindAsync(request.InvoiceId);
        if (invoice == null)
            return Result.Failed("Invoice not found.");

        _uow.Invoices.Remove(invoice);

        // ذخیره تغییرات در دیتابیس
        var result = await _uow.SaveChangesAsync(cancellationToken);

        if (!result.Success)
            return Result.Failed(result.Message);

        return Result.Ok();
    }
}