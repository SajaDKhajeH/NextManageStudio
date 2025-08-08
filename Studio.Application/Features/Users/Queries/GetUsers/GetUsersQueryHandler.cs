using Studio.Shared.Dtos;

namespace Studio.Application.Features.Users.Queries.GetUsers;

public class GetUsersQueryHandler(IStudioUnitOfWork uow)
: IRequestHandler<GetUsersQuery, PaginatedResultDto<UserDto>>
{
    public async Task<PaginatedResultDto<UserDto>> Handle(GetUsersQuery request,
                                         CancellationToken cancellationToken = default)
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

        return new PaginatedResultDto<UserDto>()
        {
            Items = users,
            TotalCount = totalCount,
            PageIndex = request.PageIndex,
            PageSize = request.PageSize
        };
    }
}
