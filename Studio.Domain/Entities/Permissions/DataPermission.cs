namespace Studio.Domain.Entities.Permissions;

public class DataPermission : BaseEntity
{
    public long RowId { get; set; }
    public DataPermissionCategories Category { get; set; }
    public long UserRoleId { get; set; }
    public UserRole UserRole { get; set; }
    public bool CanView { get; set; }
    /// <summary>Not read since 2026-12-30, like <see cref="CanGoPre"/>: who sees a step also moves cards from it (<c>StepAccess</c>).</summary>
    public bool CanGoNext { get; set; }
    public bool CanGoPre { get; set; }
    public decimal? DiscountPercent { get; set; }
}
