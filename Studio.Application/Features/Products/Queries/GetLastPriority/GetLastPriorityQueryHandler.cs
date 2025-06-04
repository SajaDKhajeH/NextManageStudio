namespace Studio.Application.Features.Products.Queries.GetLastPriority;

public class GetLastPriorityQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetLastPriorityQuery, Result<int>>
{
    public async Task<Result<int>> Handle(GetLastPriorityQuery request, CancellationToken cancellationToken)
    {
        var hasProduct = await uow.Products.Where(x => x.GroupId == request.GroupId).AnyAsync(cancellationToken);
        if (!hasProduct)
            return Result<int>.Ok(0);

        var lastPriority = await uow.Products
        .Where(x => x.GroupId == request.GroupId)
        .Select(x => x.Priority)
        .MaxAsync(cancellationToken);

        return Result<int>.Ok(lastPriority);
    }
}
