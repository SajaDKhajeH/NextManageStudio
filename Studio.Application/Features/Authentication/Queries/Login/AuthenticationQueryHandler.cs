using Microsoft.Extensions.Localization;
using Studio.Domain.Entities;

namespace Studio.Application.Features.Authentication.Queries.Login;

public class AuthenticationQueryHandler(IStudioUnitOfWork uow,
    IStringLocalizer<SharedResource> localizer)
    : IRequestHandler<LoginQuery, Result<LoginUserDto>>
{
    public async Task<Result<LoginUserDto>> Handle(LoginQuery request,
                                      CancellationToken cancellationToken = default)
    {
        var selectedRole = (byte)Domain.Enums.Roles.Unknown;
        if (!string.IsNullOrEmpty(request.SelectedRole))
            selectedRole = (byte)Enum.Parse(typeof(Domain.Enums.Roles), request.SelectedRole);
        var user = await uow.Users
            .Include(x => x.UserRoles)
            .ThenInclude(userRole => userRole.Role)
            .Where(x => x.UserName == request.Username
                                             && x.Password == request.Password)
                                  .Select(x => new
                                  {
                                      x.Id,
                                      x.FirstName,
                                      x.LastName,
                                      UserRoles = x.UserRoles
                                        .Where(y => y.Active && (selectedRole == 0 || y.RoleId == selectedRole))
                                        .ToList(),
                                      x.Active
                                  }).FirstOrDefaultAsync(cancellationToken);
        if (user == null)
        {
            return Result<LoginUserDto>.Failed("نام کاربری یا کلمه عبور اشتباه است!");
        }
        if (!user.Active)
        {
            return Result<LoginUserDto>.Failed("حساب کاربری شما غیرفعال شده!");
        }
        if (!user.UserRoles.Any())
        {
            return Result<LoginUserDto>.Failed("هیچ سمتی برای شما در سیستم تعریف نشده!");
        }
        var loginUserDto = new LoginUserDto
        {
            Id = user.Id,
            UserName = request.Username,
            FullName = $"{user.FirstName} {user.LastName}",
            Roles = user.UserRoles.Select(r => new LoginUserRoleDto
            {
                Id = r.RoleId,
                Title = r.Role.Title,
                Name = r.Role.Name,
                UserRoleId = r.Id
            }).ToList()
        };
        return Result<LoginUserDto>.Ok(loginUserDto);
    }
}

