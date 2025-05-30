namespace Studio.Application.Features.Products.Commands.UpdateProduct
{
    public class UpdateProductCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<UpdateProductCommand, Result<Guid>>
    {
        public async Task<Result<Guid>> Handle(UpdateProductCommand request, CancellationToken cancellationToken)
        {
            var product = await uow.Products.FindAsync(request.Id, cancellationToken);

            if (product == null)
            {
                return Result<Guid>.Failed("Product not found.");
            }
            product.Title = request.Title;
            product.Active = request.Active;
            product.SalePrice = request.SalePrice;
            product.BuyPriceInitialInventory = request.BuyPrice;
            product.InitialInventoryCount = request.InventoryCount;
            product.GroupId = request.GroupId;
            product.Description = request.Desc;
            product.Priority = request.Priority;
            product.CheckInventory = request.CheckInventory;

            uow.Products.Update(product);

            var result = await uow.SaveChangesAsync(cancellationToken);
            if (!result.Success)
            {
                return Result<Guid>.Failed(result.Message);
            }
            return Result<Guid>.Ok(product.Id);
        }
    }
}
