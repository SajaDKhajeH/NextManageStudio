namespace Studio.Application.Features.Tenants.Queries.GetTenantUsers;

/// <summary>Staff accounts of one tenant, for the platform admin's password reset.</summary>
public record GetTenantUsersQuery(int TenantId) : IRequest<Result<List<TenantUserDto>>>;

/// <summary>Only what is needed to pick the account; never the password hash.</summary>
public sealed record TenantUserDto(
    long Id, string FirstName, string LastName, string UserName, string Mobile, bool Active, List<string> Roles,
    List<TenantUserRoleDto> UserRoles);

/// <summary>A role the support sign-in can open.</summary>
public sealed record TenantUserRoleDto(long UserRoleId, string Title);

public class GetTenantUsersQueryHandler(IStudioUnitOfWork uow)
    : IRequestHandler<GetTenantUsersQuery, Result<List<TenantUserDto>>>
{
    public async Task<Result<List<TenantUserDto>>> Handle(GetTenantUsersQuery request, CancellationToken ct)
    {
        if (!await uow.Tenants.AnyAsync(x => x.Id == request.TenantId, ct))
            return Result<List<TenantUserDto>>.NotFound("مشتری یافت نشد");

        // The request runs on the platform admin's own domain: switch to the chosen tenant.
        uow.UseTenant(request.TenantId);

        var users = await uow.Users
            .AsNoTracking()
            .Where(x => x.TenantId == request.TenantId)
            .OrderByDescending(x => x.Active).ThenBy(x => x.LastName).ThenBy(x => x.FirstName)
            .Select(x => new TenantUserDto(x.Id, x.FirstName, x.LastName, x.UserName, x.Mobile, x.Active,
                x.UserRoles.Where(r => r.Active).Select(r => r.Role.Title).ToList(),
                x.UserRoles.Where(r => r.Active && r.RoleId < Domain.Extentions.RoleExtentions.FirstCustomId).Select(r => new TenantUserRoleDto(r.Id, r.Role.Title)).ToList()))
            .ToListAsync(ct);

        return Result<List<TenantUserDto>>.Ok(users);
    }
}
