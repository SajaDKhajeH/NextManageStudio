using Microsoft.Extensions.Localization;

namespace Studio.Application.Features.Authentication.Queries.Login;

public class AuthenticationQueryHandler(IStudioUnitOfWork uow,
    IStringLocalizer<SharedResource> localizer)
    : IRequestHandler<LoginQuery, Result<LoginUserDto>>
{
    public async Task<Result<LoginUserDto>> Handle(LoginQuery request,
                                      CancellationToken cancellationToken = default)
    {
        var user = await uow.Users
            .Include(x => x.UserRoles)
            .ThenInclude(userRole => userRole.Role)
            .Where(x => x.UserRoles.Any(y => y.Active))
            .Where(x => x.UserName == request.Username
                                             && x.Password == request.Password)
                                  .Select(x => new
                                  {
                                      x.Id,
                                      x.FirstName,
                                      x.LastName,
                                      x.UserRoles,
                                      x.Active
                                  }).FirstOrDefaultAsync(cancellationToken);
        if (user == null)
        {
            return Result<LoginUserDto>.Failed(localizer["LoginFailed"]);
        }
        if (!user.Active)
        {
            return Result<LoginUserDto>.Failed(localizer["DeactivateUser"]);
        }
        if (!user.UserRoles.Any())
        {
            return Result<LoginUserDto>.Failed(localizer["UserHasNoRoles"]);
        }
        var loginUserDto = new LoginUserDto
        {
            Id = user.Id,
            FullName = $"{user.FirstName} {user.LastName}",
            Roles = user.UserRoles.Select(r => new LoginUserRoleDto
            {
                Id = r.RoleId,
                Title = r.Role.Title,
                Name = r.Role.Name
            }).ToList()
        };
        return Result<LoginUserDto>.Ok(loginUserDto);
    }
}

