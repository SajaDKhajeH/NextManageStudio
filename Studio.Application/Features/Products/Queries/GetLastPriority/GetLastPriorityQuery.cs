namespace Studio.Application.Features.Products.Queries.GetLastPriority;

public record GetLastPriorityQuery(int GroupId) : IRequest<Result<int>>;
