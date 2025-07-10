namespace Studio.Application.Features.BasicInfo.Commands.CreateSubItems;

public class CreateSubItemsCommand : IRequest<Result<Guid>>
{
    public Guid Id { get; set; } 
    public List<CreateSubItemsItemModel> SubItems { get; set; }
}
public class CreateSubItemsItemModel
{
    public Guid? Id { get; set; }
    public string Title { get; set; }
    public bool Active { get; set; }
    public short Priority { get; set; }
}