using Studio.Domain.Entities.Invoices;
using System.ComponentModel.DataAnnotations.Schema;

namespace Studio.Domain.Entities;

public class Family : BaseEntity<long>
{
    public Guid Guid { get; set; }
    public long? FatherId { get; set; }
    public Person Father { get; set; }
    public long? MotherId { get; set; }
    public Person Mother { get; set; }
    public long? DiscoveryMethodId { get; set; }
    public string Title { get; set; }
    public bool Active { get; set; }
    public string MarriageDate { get; set; }
    public DateTime? MarriageDateMiladi { get; set; }
    public string Address { get; set; }
    public string Tel { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    public virtual ICollection<Invoice> Invoices { get; set; }
    public virtual ICollection<Child> Children { get; set; }
    public virtual ICollection<Pay> Payments { get; set; }
}
