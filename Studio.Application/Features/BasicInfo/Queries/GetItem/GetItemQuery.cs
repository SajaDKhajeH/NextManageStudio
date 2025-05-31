namespace Studio.Application.Features.BasicInfo.Queries.GetItem;

public record GetItemQuery(Guid Id) : IRequest<Result<GetItemDto>>;
