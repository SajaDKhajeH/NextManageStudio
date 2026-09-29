using Studio.Application.Features.BasicInfo.Commands.Shared;

namespace Studio.Application.Features.Items.Commands.CreateItem;

public record CreateItemCommand(
    string Title,
    short CategoryId,
    bool Active,
    short Priority,
    string Color,
    bool CustomerAgreement,
    long? ParentId = null,
    long? DefaultProjectTypeId = null
) : IItemUpsert, IRequest<Result<long>>;