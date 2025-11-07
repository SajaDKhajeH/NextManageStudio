namespace Studio.Application.Features.BasicInfo.Queries.GetItem;

public class GetItemQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetItemQuery, Result<GetItemDto>>
{
    public async Task<Result<GetItemDto>> Handle(GetItemQuery request, CancellationToken ct)
    {
        var item = await uow.Items
        .FirstOrDefaultAsync(x => x.Id == request.Id, ct);

        if (item == null)
        {
            return Result<GetItemDto>.Failed("Record with ID {request.Id} not found.");
        }
        return Result<GetItemDto>.Ok(new GetItemDto
        {
            Id = item.Id,
            Title = item.Title,
            Priority = item.Priority,
            Active = item.Active,
            Desc = item.Desc,
            NotificationTemplateText = item.NotificationTemplate?.TemplateText
        });
    }
}
