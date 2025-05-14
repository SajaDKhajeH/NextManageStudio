namespace Studio.Domain.Entities;

public class Notification : BaseEntity<Guid>, ICloneable
{
    public Guid PersonId { get; set; }
    public Person Person { get; set; }
    public string Text { get; set; }
    public DateTime SentAt { get; set; }
    public bool IsSms { get; set; }
    public bool IsEmail { get; set; }

    public object Clone()
    {
        return MemberwiseClone();
    }
}
