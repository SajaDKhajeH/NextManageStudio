namespace Studio.Application.Features.Products.Commands.DeleteProduct;

public class DeleteProductCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<DeleteProductCommand, Result>
{
    public async Task<Result> Handle(DeleteProductCommand request, CancellationToken cancellationToken)
    {
        var product = await uow.Products.FindAsync(request.ProductId, cancellationToken);

        if (product == null)
        {
            return Result.Failed("Product not found.");
        }

        uow.Products.Remove(product);

        var result = await uow.SaveChangesAsync(cancellationToken);
        return result;
    }
}