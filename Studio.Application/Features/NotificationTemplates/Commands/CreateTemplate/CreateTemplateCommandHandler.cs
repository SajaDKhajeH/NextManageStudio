using Studio.Application.Common;
using Studio.Domain.Entities;

namespace Studio.Application.Features.NotificationTemplates.Commands.CreateTemplate;

public class CreateTemplateCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<CreateTemplateCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(CreateTemplateCommand request, CancellationToken cancellationToken)
    {
        return Result<Guid>.Failed("not implemmented");
        //bool duplicateProduct = await uow.Products
        //    .Where
        //    (x =>
        //        x.GroupId == request.GroupId &&
        //        x.Title == request.Title
        //    ).AnyAsync(cancellationToken);

        //if (duplicateProduct)
        //{
        //    return Result<Guid>.Failed("کالا با این عنوان وجود دارد");
        //}

        //var product = new Product
        //{
        //    Title = request.Title,
        //    Active = request.Active,
        //    SalePrice = request.SalePrice,
        //    BuyPriceInitialInventory = request.BuyPrice,
        //    InitialInventoryCount = request.InventoryCount,
        //    GroupId = request.GroupId,
        //    Description = request.Desc,
        //    Priority = request.Priority,
        //    CheckInventory = request.CheckInventory
        //};
        //uow.Products.Add(product);
        //var result = await uow.SaveChangesAsync(cancellationToken);

        //if (!result.Success)
        //    return result.Failed<Guid>();

        //return Result<Guid>.Ok(product.Id);
    }
}
