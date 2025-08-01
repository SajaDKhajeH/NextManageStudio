namespace Studio.Application.Features.Items.Commands.CreateItem;

public record CreateItemCommand(
    string Title,
    short CategoryId,
    bool Active,
    short Priority,
    string Color
) : IRequest<Result<Guid>>;