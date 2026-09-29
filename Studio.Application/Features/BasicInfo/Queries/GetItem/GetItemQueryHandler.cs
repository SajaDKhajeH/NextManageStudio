namespace Studio.Application.Features.BasicInfo.Queries.GetItem;

public class GetItemQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetItemQuery, Result<GetItemDto>>
{
    public async Task<Result<GetItemDto>> Handle(GetItemQuery request, CancellationToken ct)
    {
        var item = await uow.Items
            .Include(x => x.NotificationTemplate)
            .Where(x => x.Id == request.Id)
            .FirstOrDefaultAsync(ct);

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
            NotificationTemplateText = item.NotificationTemplate?.TemplateText,
            CustomerAgreement = item.CustomerAgreement,
            Color = item.Color,
            ParentId = item.ParentId,
            DefaultProjectTypeId = item.DefaultProjectTypeId
        });
    }
}