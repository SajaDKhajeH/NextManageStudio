namespace Studio.Application.Features.BasicInfo.Queries.GetItem;

public record GetItemQuery(long Id) : IRequest<Result<GetItemDto>>;
