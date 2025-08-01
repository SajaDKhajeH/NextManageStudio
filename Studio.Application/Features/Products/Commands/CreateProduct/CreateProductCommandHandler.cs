using Studio.Application.Features.Products.Events;
using Studio.Domain.Entities;
using Studio.Domain.Enums;
using Studio.Domain.Events;

namespace Studio.Application.Features.Products.Commands.CreateProduct;

public class CreateProductCommandHandler(IStudioUnitOfWork uow, IDomainEventDispatcher domainEventDispatcher) : IRequestHandler<CreateProductCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(CreateProductCommand request, CancellationToken cancellationToken)
    {
        bool duplicateProduct = await uow.Products
            .Where
            (x =>
                x.GroupId == request.GroupId &&
                x.Title == request.Title
            ).AnyAsync(cancellationToken);

        if (duplicateProduct)
        {
            return Result<Guid>.Failed("کالا با این عنوان وجود دارد");
        }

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
        uow.Products.Add(product);
        product.AddDomainEvent(new ProductCreatedEvent(product.Id, "0913", "@gna", 1000, NotificationModes.SMS));
        var result = await uow.SaveChangesAsync(cancellationToken);

        if (!result.Success)
        {
            product.ClearDomainEvents();
            return result.Failed<Guid>();
        }

        await domainEventDispatcher.DispatchEventsAsync(product.DomainEvents);
        product.ClearDomainEvents();

        return Result<Guid>.Ok(product.Id);
    }
}