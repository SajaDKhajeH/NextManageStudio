using Microsoft.Extensions.Localization;

namespace Studio.Application.Features.Authentication.Queries.Login;

public class AuthenticationQueryHandler(IStudioUnitOfWork uow, 
    IStringLocalizer<SharedResource> localizer)
    : IRequestHandler<LoginQuery, Result<LoginUserDto>>
{
    public async Task<Result<LoginUserDto>> Handle(LoginQuery request,
                                      CancellationToken cancellationToken = default)
    {
        var user = await uow.Users.Where(x => x.UserName == request.Username
                                             && x.Password == request.Password)
                                  .Select(x => new
                                  {
                                      x.Id,
                                      x.FirstName,
                                      x.LastName,
                                      x.Roles,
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
        if (!user.Roles.Any())
        {
            return Result<LoginUserDto>.Failed(localizer["UserHasNoRoles"]);
        }
        var loginUserDto = new LoginUserDto
        {
            Id = user.Id,
            FullName = $"{user.FirstName} {user.LastName}",
            RoleIds = user.Roles.Select(x => x.Id).ToArray(),
            Roles = user.Roles.Select(r => r.Name).ToArray(),
        };
        return Result<LoginUserDto>.Ok(loginUserDto);
    }
}

