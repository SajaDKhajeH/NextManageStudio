namespace Studio.Application.Features.BasicInfo.Commands.UpdateItem;

public record UpdateItemCommand(
    Guid Id,
string Title,
short CategoryId,
bool Active,
short Priority,
string Color
) : IRequest<Result<Guid>>;
