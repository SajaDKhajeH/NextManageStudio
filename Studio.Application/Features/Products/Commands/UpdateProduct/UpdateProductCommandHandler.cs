namespace Studio.Application.Features.Products.Commands.UpdateProduct
{
    public class UpdateProductCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<UpdateProductCommand, Result<Guid>>
    {
        public async Task<Result<Guid>> Handle(UpdateProductCommand request, CancellationToken cancellationToken)
        {
            bool duplicateProduct = await uow.Products
                    .Where
                    (x =>
                        x.GroupId == request.GroupId &&
                        x.Title == request.Title &&
                        x.Id  != request.Id
                    ).AnyAsync(cancellationToken);

            if (duplicateProduct)
            {
                return Result<Guid>.Failed("کالا با این عنوان وجود دارد");
            }

            var product = await uow.Products.FindAsync(request.Id, cancellationToken);

            if (product == null)
            {
                return Result<Guid>.Failed("کالایی با این شناسه یافت نشد!");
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
