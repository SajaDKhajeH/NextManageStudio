namespace Studio.Domain.Entities;

public class Role
{
    public byte Id { get; set; }
    public string Name { get; set; }
    public string Title { get; set; }
    /// <summary>
    /// Its people can be put on the team of a project time. Only the default: the platform admin may choose otherwise for one
    /// studio (<c>RoleActivation.TeamAsync</c>).
    /// </summary>
    public bool IsTeamColumn { get; set; }
    /// <summary>A studio can give the role only after the platform admin activated it (<c>TenantFeatureKeys.ForRole</c>).</summary>
    public bool RequiresActivation { get; set; }
    /// <summary><c>false</c> = retired: kept only for the history of the people who had it.</summary>
    public bool Active { get; set; } = true;
    public ICollection<UserRole> RoleUsers { get; set; }
}
