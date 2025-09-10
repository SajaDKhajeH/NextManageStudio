namespace Studio.Application.Features.BasicInfo.Commands.DeleteItem;

public record DeleteItemCommand(long Id) : IRequest<Result>;
