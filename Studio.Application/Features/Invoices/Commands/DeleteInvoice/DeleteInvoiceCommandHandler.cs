namespace Studio.Application.Features.Invoices.Commands.DeleteInvoice;

public class DeleteInvoiceCommandHandler(IStudioUnitOfWork uow, Studio.Application.Common.Interfaces.ICurrentTenantService tenantService)
 : IRequestHandler<DeleteInvoiceCommand, Result>
{
    public async Task<Result> Handle(DeleteInvoiceCommand request, CancellationToken cancellationToken)
        => await uow.ExecuteInTransactionAsync(ct => DeleteAsync(request, ct), cancellationToken);

    private async Task<Result> DeleteAsync(DeleteInvoiceCommand request, CancellationToken cancellationToken)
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

        // Finance V3: what other payments paid on this invoice moves to the project's oldest unpaid invoices, else to the
        // payer's free credit (same rule as an invoice whose amount dropped).
        var session = await Finance.FinanceSession.OpenAsync(uow, tenantService.CurrentTenant.TenantId, invoice.FamilyId, cancellationToken);
        await session.ReleaseInvoiceSurplusAsync(invoice.Id, 0, "حذف فاکتور", cancellationToken);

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