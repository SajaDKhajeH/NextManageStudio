using Microsoft.Extensions.Localization;

namespace Studio.Application.Features.Authentication.Queries.Login;

public class AuthenticationQueryHandler(IStudioUnitOfWork unitOfWork, IStringLocalizer<SharedResource> localizer)
    : IRequestHandler<LoginQuery, Result<LoginUserDto>>
{
    private readonly IStudioUnitOfWork _uow = unitOfWork;

    public async Task<Result<LoginUserDto>> Handle(LoginQuery request,
                                      CancellationToken cancellationToken = default)
    {
        var user = await _uow.Users.Where(x => x.UserName == request.Username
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
            return Result<LoginUserDto>.Failure(localizer["LoginFailed"]);
        }
        if (!user.Active)
        {
            return Result<LoginUserDto>.Failure(localizer["DeactivateUser"]);
        }
        if (!user.Roles.Any())
        {
            return Result<LoginUserDto>.Failure(localizer["UserHasNoRoles"]);
        }
        var loginUserDto = new LoginUserDto
        {
            Id = user.Id,
            FullName = $"{user.FirstName} {user.LastName}",
            RoleIds = user.Roles.Select(x => x.RoleId).ToArray(),
            Roles = user.Roles.Select(r => ((Domain.Enums.Roles)r.RoleId).ToString()).ToArray(),
        };
        return Result<LoginUserDto>.Ok(loginUserDto);
    }
}

