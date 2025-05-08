using Studio.Application.Common;
using Studio.Domain.Entities;

namespace Studio.Application.Features.Invoices.Commands.UpdateDeliveredStatus;

public class UpdateInvoiceDeliveredStatusCommandHandler(IStudioUnitOfWork applicationUnitOfWork)
 : IRequestHandler<UpdateInvoiceDeliveredStatusCommand, Result>
{
    private readonly IStudioUnitOfWork _uow = applicationUnitOfWork;

    public async Task<Result> Handle(UpdateInvoiceDeliveredStatusCommand request, CancellationToken cancellationToken = default)
    {
        // دریافت فاکتور با استفاده از ID
        var invoice = await _uow.Invoices.FindAsync(request.InvoiceId);
        if (invoice == null)
            return Result.Failed( "Invoice not found.");

        // اگر فاکتور قبلاً وضعیت موردنظر را داشته باشد، نیازی به تغییر نیست
        if (invoice.Delivered == request.Delivered)
            return Result.Failed("Invoice already has the requested Delivered status.");

        // تغییر وضعیت Delivered
        invoice.Delivered = request.Delivered;

        // ایجاد رکورد جدید در InvoiceChange
        var invoiceChange = new InvoiceChange
        {
            Id = Guid.NewGuid(),
            InvoiceId = invoice.Id,
            ChangeText = "request.ChangeText",
            CreationTime = DateTime.UtcNow,
            CreatedBy = 1 //TODO // در اینجا باید آی‌دی کاربر فعلی که تغییر را اعمال کرده است درج شود.
        };

        _uow.InvoiceChanges.Add(invoiceChange);

        // ذخیره تغییرات
        var result = await _uow.SaveChangesAsync(cancellationToken);

        if (!result.Success)
            return Result.Failed(result.Message);

        return Result.Ok();
    }
}