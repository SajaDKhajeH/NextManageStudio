using Studio.Application.Common.Interfaces;
using Studio.Domain.Entities.Invoices;

namespace Studio.Application.Features.Invoices.Commands.UpdateDeliveredStatus;

public class UpdateInvoiceDeliveredStatusCommandHandler(IStudioUnitOfWork uow, 
    ICurrentUserService currentUserService)
 : IRequestHandler<UpdateInvoiceDeliveredStatusCommand, Result>
{
    public async Task<Result> Handle(UpdateInvoiceDeliveredStatusCommand request, CancellationToken cancellationToken = default)
    {
        var invoice = await uow.Invoices.FindAsync(request.InvoiceId,cancellationToken);
        if (invoice == null)
        {
            return Result.Failed("فاکتوری با این شناسه یافت نشد");
        }

        if (invoice.Delivered == request.Delivered)
            return Result.Failed("Invoice already has the requested Delivered status.");

        invoice.Delivered = request.Delivered;

        var invoiceChange = new InvoiceChange
        {
            InvoiceId = invoice.Id,
            ChangeText = "request.ChangeText",
            CreationTime = DateTime.UtcNow,
            CreatedById = currentUserService.UserId
        };

        uow.InvoiceChanges.Add(invoiceChange);

        // ذخیره تغییرات
        var result = await uow.SaveChangesAsync(cancellationToken);

        if (!result.Success)
            return Result.Failed(result.Message);

        return Result.Ok();
    }
}