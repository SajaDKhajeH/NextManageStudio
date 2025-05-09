namespace Studio.Application.Features.Products.Commands.DeleteProduct
{
    public class DeleteProductCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<DeleteProductCommand, Result>
    {
        private readonly IStudioUnitOfWork _uow= uow;

        public async Task<Result> Handle(DeleteProductCommand request, CancellationToken cancellationToken)
        {
            // پیدا کردن محصول مورد نظر
            var product = await _uow.Products.FindAsync(request.ProductId, cancellationToken);

            if (product == null)
            {
                return Result.Failed("Product not found."); // اگر محصول وجود نداشت
            }

            // حذف
            _uow.Products.Remove(product);

            var result = await _uow.SaveChangesAsync(cancellationToken);
            return result;
        }
    }
}