namespace Studio.Application.Features.Roles.Query.GetAllRoles;

public class GetAllRolesDto
{
    public byte Id { get; set; }
    public string Name { get; set; }
    public string Title { get; set; }
    public bool HasRole { get; set; }
    /// <summary>Its people can be put on the team of a project time in this studio.</summary>
    public bool IsTeamColumn { get; set; }
    /// <summary>The studio may give the role; <c>false</c> only for a role the person still has.</summary>
    public bool Available { get; set; }
    /// <summary>Added by the platform admin: it opens no login by itself.</summary>
    public bool IsCustom { get; set; }
}
