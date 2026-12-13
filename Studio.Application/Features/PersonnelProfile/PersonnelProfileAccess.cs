using Studio.Application.Common.Interfaces;
using Studio.Domain.Enums;

namespace Studio.Application.Features.PersonnelProfile;

using Roles = Studio.Domain.Enums.Roles;

public sealed record PersonnelRoleInfo(long UserRoleId, byte RoleId, bool Active, string Title)
{
    public string Key => $"legacy_{UserRoleId}";
}

public sealed record PersonnelTarget(long UserId, string FirstName, string LastName, bool Active, string Mobile, string Phone,
    string Address, string BirthDate, List<PersonnelRoleInfo> Roles, bool IsSelf)
{
    public string Id => UserId.ToString();
    public string Name => $"{FirstName} {LastName}".Trim();
}

/// <summary>
/// Resolves whose profile the caller may open. The frontend only hides links; both endpoints go through here, and a
/// non-manager asking for somebody else is refused before anything is read about that person.
/// </summary>
public interface IPersonnelProfileAccess
{
    Task<Result<PersonnelTarget>> ResolveAsync(string id, CancellationToken ct);
}

public sealed class PersonnelProfileAccess(IStudioUnitOfWork uow, ICurrentUserService currentUser) : IPersonnelProfileAccess
{
    public async Task<Result<PersonnelTarget>> ResolveAsync(string id, CancellationToken ct)
    {
        var viewerId = currentUser.UserId;
        var viewerRole = currentUser.Role;
        if (viewerId <= 0 || viewerRole == Roles.Unknown)
            return Result<PersonnelTarget>.Forbidden(PersonnelProfileRules.ForbiddenMessage);

        var targetId = viewerId;
        if (!string.IsNullOrWhiteSpace(id) && (!long.TryParse(id, out targetId) || targetId <= 0))
            return Result<PersonnelTarget>.NotFound(PersonnelProfileRules.NotFoundMessage);

        var isSelf = targetId == viewerId;
        if (!isSelf && viewerRole is not (Roles.Admin or Roles.Secretary))
            return Result<PersonnelTarget>.Forbidden(PersonnelProfileRules.ForbiddenMessage);

        var user = await uow.Users.AsNoTracking().Where(u => u.Id == targetId)
            .Select(u => new { u.Id, u.FirstName, u.LastName, u.Active, u.Mobile, u.Phone, u.Address, u.BirthDate })
            .FirstOrDefaultAsync(ct);
        if (user == null)
            return Result<PersonnelTarget>.NotFound(PersonnelProfileRules.NotFoundMessage);

        // Inactive role rows are kept: history must stay readable under the role it was done in.
        var roles = await uow.UserRoles.AsNoTracking().Where(r => r.UserId == targetId)
            .OrderByDescending(r => r.Active).ThenBy(r => r.RoleId)
            .Select(r => new PersonnelRoleInfo(r.Id, r.RoleId, r.Active, r.Role.Title))
            .ToListAsync(ct);

        var targetIsAdmin = roles.Any(r => r.Active && r.RoleId == (byte)Roles.Admin);
        if (!PersonnelProfileRules.CanViewPerson(viewerRole, isSelf, targetIsAdmin))
            return Result<PersonnelTarget>.Forbidden(PersonnelProfileRules.ForbiddenMessage);

        return Result<PersonnelTarget>.Ok(new PersonnelTarget(user.Id, user.FirstName, user.LastName, user.Active, user.Mobile,
            user.Phone, user.Address, user.BirthDate, roles, isSelf));
    }
}
