namespace Studio.Domain.Entities;

/// <summary>City and address of a branch (<see cref="Item"/> of category Location) as customers see them on the booking website.</summary>
public class LocationProfile : ITenantOwned
{
    public const int CityMaxLength = 59;
    public const int AddressMaxLength = 500;

    public long Id { get; set; }
    public int TenantId { get; set; }
    /// <summary>The branch. One profile per branch.</summary>
    public long ItemId { get; set; }
    public string City { get; set; }
    public string Address { get; set; }
}
