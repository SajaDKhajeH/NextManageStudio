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
    long? DefaultProjectTypeId = null,
    bool AppendLast = false // quick-add: the priority is chosen here, after every existing item, so the first (default) choice of a list does not change
) : IItemUpsert, IRequest<Result<long>>;