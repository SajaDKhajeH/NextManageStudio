namespace Studio.Application.Features.BasicInfo.Queries.GetItem;

public sealed record GetItemQuery(long Id) : IRequest<Result<GetItemDto>>;
