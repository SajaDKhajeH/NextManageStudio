namespace Studio.Application.Features.Items.Commands.CreateItem;

public record CreateItemCommand(
    string Title,
    short CategoryId,
    bool Active,
    short Priority
) : IRequest<Result<Guid>>;