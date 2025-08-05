namespace Studio.Application.Features.Users.Queries.UserDataPermissions;

public class UserDataPermissionsDto
{
    public Guid? Id { get; set; }
    public Guid RowId { get; set; }
    public string Title { get; set; }
    public bool CanView { get; set; }
    public bool CanGoNext { get; set; }
    public bool CanGoPre { get; set; }
}
