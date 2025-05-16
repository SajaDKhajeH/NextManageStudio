namespace Studio.Application.Features.Products.Commands.UpdateProduct
{
    public class UpdateProductCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<UpdateProductCommand, Result<Guid>>
    {
        private readonly IStudioUnitOfWork _uow = uow;

        public async Task<Result<Guid>> Handle(UpdateProductCommand request, CancellationToken cancellationToken)
        {
            var product = await _uow.Products.FindAsync(request.Id, cancellationToken);

            if (product == null)
            {
                return Result<Guid>.Failed("Product not found.");
            }
            // Populate updated properties
            product.Title = request.Title;
            product.Active = request.Active;
            product.SalePrice = request.SalePrice;
            product.BuyPriceInitialInventory = request.BuyPrice;
            product.InitialInventoryCount = request.InventoryCount;
            product.GroupId = request.GroupId;
            product.Description = request.Desc;
            product.Priority = request.Priority;
            product.CheckInventory = request.CheckInventory;

            _uow.Products.Update(product);

            var result = await _uow.SaveChangesAsync(cancellationToken);
            if (!result.Success)
            {
                return Result<Guid>.Failed(result.Message);
            }
            return Result<Guid>.Ok(product.Id);
        }
    }
}
