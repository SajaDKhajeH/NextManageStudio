namespace Studio.Domain.Entities;

public class Holiday : BaseEntity
{
    /// <summary>
    /// تاریخ تعطیلی به صورت شمسی مثل 1405/04/15
    /// </summary>
    public string Date { get; set; }
    public string Description { get; set; }
}
