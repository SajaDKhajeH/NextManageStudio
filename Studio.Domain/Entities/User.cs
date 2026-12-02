namespace Studio.Domain.Entities;

public class User : Person
{
    public string UserName { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public bool Active { get; set; }
    public int? MaxDiscountPriceAllow { get; set; }
    public string Phone { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public ICollection<UserRole> UserRoles { get; set; }
    public ICollection<NotificationTemplate> NotificationTemplates { get; set; }
}