using Studio.Application.Common.Interfaces;
using Studio.Application.Features.PersonnelProfile;
using Studio.Shared.Dtos;

namespace Studio.Application.Features.Users.Queries.GetUsers;

public class GetUsersQueryHandler(IStudioUnitOfWork uow, ICurrentUserService currentUser)
: IRequestHandler<GetUsersQuery, PaginatedResultDto<UserDto>>
{
    public async Task<PaginatedResultDto<UserDto>> Handle(GetUsersQuery request,
                                         CancellationToken cancellationToken)
    {
        var filteredUsers = uow.Users
            .Where(x => string.IsNullOrEmpty(request.SearchText) ||
            x.FirstName.Contains(request.SearchText) ||
            x.LastName.Contains(request.SearchText) ||
            (x.Mobile ?? "").Contains(request.SearchText) ||
            (x.UserName ?? "").Contains(request.SearchText));

        var totalCount = await filteredUsers.CountAsync(cancellationToken);
        var users = await filteredUsers
                .OrderByDescending(x => x.CreationTime)
                .Skip(request.PageIndex * request.PageSize)
                .Take(request.PageSize)
            .Select(x => new UserDto
            {
                Id = x.Id,
                FirstName = x.FirstName,
                LastName = x.LastName,
                UserName = x.UserName,
                Mobile = x.Mobile,
                Active = x.Active,
                Roles = x.UserRoles.Where(x => x.Active).Select(x => new UserRoleDto
                {
                    Id = x.Id,
                    RoleId = x.RoleId,
                    UserId = x.UserId,
                    Title = x.Role.Title
                }).ToList()
            }).ToListAsync(cancellationToken);

        foreach (var user in users)
            user.CanViewPersonnelProfile = PersonnelProfileRules.CanViewPerson(currentUser.Role, user.Id == currentUser.UserId,
                user.Roles.Any(r => r.RoleId == (byte)Domain.Enums.Roles.Admin));

        return new PaginatedResultDto<UserDto>()
        {
            Items = users,
            TotalCount = totalCount,
            PageIndex = request.PageIndex,
            PageSize = request.PageSize
        };
    }
}
