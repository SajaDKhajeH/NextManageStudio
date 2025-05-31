using Studio.Domain.Entities;

namespace Studio.Application.Features.Items.Commands.CreateItem;

public class CreateItemCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<CreateItemCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(CreateItemCommand request, CancellationToken cancellationToken)
    {
        var item = new Item
        {
            Title = request.Title,
            CategoryId = request.CategoryId,
            Active = request.Active,
            Priority = request.Priority
        };

        uow.Items.Add(item);

        var res = await uow.SaveChangesAsync(cancellationToken);

        if (!res.Success)
            return res.Failed<Guid>();

        return Result<Guid>.Ok(item.Id);
    }
}