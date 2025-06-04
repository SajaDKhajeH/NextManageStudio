namespace Studio.Application.Features.Products.Commands.DeleteProduct;

public class DeleteProductCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<DeleteProductCommand, Result>
{
    public async Task<Result> Handle(DeleteProductCommand request, CancellationToken cancellationToken)
    {
        bool hasInvoice = await uow.InvoiceDetails.AnyAsync(x => x.ProductId == request.ProductId, cancellationToken);
        if (hasInvoice)
        {
            return Result.Failed("برای این کالا فاکتور ثبت شده است اجازه حذف وجود ندارد");
        }

        var product = await uow.Products.FindAsync(request.ProductId, cancellationToken);

        if (product == null)
        {
            return Result.Failed("کالایی با این شناسه یافت نشد!");
        }

        uow.Products.Remove(product);

        var result = await uow.SaveChangesAsync(cancellationToken);
        return result;
    }
}