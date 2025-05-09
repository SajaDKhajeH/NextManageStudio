using Studio.Domain.Entities;

namespace Studio.Application.Features.Items.Commands.CreateItem;

public class CreateItemCommandHandler : IRequestHandler<CreateItemCommand, Result<Guid>>
{
    private readonly IStudioUnitOfWork _uow;

    public CreateItemCommandHandler(IStudioUnitOfWork applicationUnitOfWork)
    {
        _uow = applicationUnitOfWork;
    }

    public async Task<Result<Guid>> Handle(CreateItemCommand request, CancellationToken cancellationToken)
    {
        var item = new Item
        {
            Title = request.Title,
            CategoryId = request.CategoryId,
            Active = request.Active,
            Priority = request.Priority
        };

        _uow.Items.Add(item);

        var res = await _uow.SaveChangesAsync(cancellationToken);

        if (!res.Success)
            return res.Failed<Guid>();

        return Result<Guid>.Ok(item.Id);
    }
}