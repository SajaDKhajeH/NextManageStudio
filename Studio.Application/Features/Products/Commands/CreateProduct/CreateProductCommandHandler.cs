using Studio.Domain.Entities;

namespace Studio.Application.Features.Products.Commands.CreateProduct;

public class CreateProductCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<CreateProductCommand, Result<Guid>>
{
    private readonly IStudioUnitOfWork _uow = uow;

    public async Task<Result<Guid>> Handle(CreateProductCommand request, CancellationToken cancellationToken)
    {
        var product = new Product
        {
            Title = request.Title,
            Active = request.Active,
            SalePrice = request.SalePrice,
            BuyPriceInitialInventory = request.BuyPrice,
            InitialInventoryCount = request.InventoryCount,
            GroupId = request.GroupId,
            Description = request.Desc,
            Priority = request.Priority,
            CheckInventory = request.CheckInventory
        };
        _uow.Products.Add(product);
        var result = await _uow.SaveChangesAsync(cancellationToken);

        if (!result.Success)
            return result.Failed<Guid>();

        return Result<Guid>.Ok(product.Id);
    }
}