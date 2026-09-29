using Studio.Application.Features.Items.Commands.CreateItem;

namespace Studio.Application.Features.BasicInfo.Commands.UpdateItem;

public record UpdateItemCommand(
    long Id,
    string Title,
    short CategoryId,
    bool Active,
    short Priority,
    string Color,
    bool CustomerAgreement,
    long? ParentId = null,
    long? DefaultProjectTypeId = null
) : CreateItemCommand(Title, CategoryId, Active, Priority, Color, CustomerAgreement, ParentId, DefaultProjectTypeId);