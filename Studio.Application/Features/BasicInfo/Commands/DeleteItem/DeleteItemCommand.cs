namespace Studio.Application.Features.BasicInfo.Commands.DeleteItem;

public record DeleteItemCommand(Guid Id) : IRequest<Result>;
