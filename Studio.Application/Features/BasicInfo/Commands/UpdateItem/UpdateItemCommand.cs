using Studio.Application.Features.BasicInfo.Commands.Shared;
using Studio.Application.Features.Items.Commands.CreateItem;

namespace Studio.Application.Features.BasicInfo.Commands.UpdateItem;

public record UpdateItemCommand(
    Guid Id, 
    string Title,
    short CategoryId,
    bool Active,
    short Priority,
    string Color
) : CreateItemCommand(Title, CategoryId, Active, Priority, Color);