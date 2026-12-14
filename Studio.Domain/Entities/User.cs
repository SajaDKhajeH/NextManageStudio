namespace Studio.Domain.Entities;

public class User : Person
{
    public string UserName { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    /// <summary>
    /// The password was chosen or issued by someone else (or predates hashing). Recorded always; enforced at sign-in only
    /// with <c>Authentication:Passwords:LifecycleEnabled</c>.
    /// </summary>
    public bool MustChangePassword { get; set; }
    public bool Active { get; set; }
    public int? MaxDiscountPriceAllow { get; set; }
    public string Phone { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public ICollection<UserRole> UserRoles { get; set; }
    public ICollection<NotificationTemplate> NotificationTemplates { get; set; }
}