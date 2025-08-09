namespace Studio.Domain.Entities;

public class Family : BaseEntity<Guid>
{
    public Guid? FatherId { get; set; }
    public Person Father { get; set; }
    public Guid? MotherId { get; set; }
    public Person Mother { get; set; }
    public Guid? DiscoveryMethodId { get; set; }
    public string Title { get; set; }
    public bool Active { get; set; }
    public string MarriageDate { get; set; }
    public DateTime? MarriageDateMiladi { get; set; }
    public string Address { get; set; }
    public string Tel { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public ICollection<Child> Children { get; set; }
    public ICollection<Pay> Payments { get; set; }
}
