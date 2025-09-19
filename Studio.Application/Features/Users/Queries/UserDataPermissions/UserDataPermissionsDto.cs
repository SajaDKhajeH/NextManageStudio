namespace Studio.Application.Features.Users.Queries.UserDataPermissions;

public class UserDataPermissionsDto
{
    public long? Id { get; set; }
    public long RowId { get; set; }
    public string Title { get; set; }
    public bool CanView { get; set; }
    public bool CanGoNext { get; set; }
    public bool CanGoPre { get; set; }
    public decimal? DiscountPercent { get; set; }
}
