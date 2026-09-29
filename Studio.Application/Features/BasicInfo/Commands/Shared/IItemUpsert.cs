namespace Studio.Application.Features.BasicInfo.Commands.Shared;

public interface IItemUpsert
{
    public string Title { get; }
    public short CategoryId { get; }
    public bool Active { get; }
    public short Priority { get; }
    public string Color { get; }
    public long? ParentId { get; }
    public long? DefaultProjectTypeId { get; }
}
