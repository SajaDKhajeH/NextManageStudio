using Studio.Domain.Enums;
using Studio.Shared.Dtos;

namespace Studio.Application.Features.Users.Queries.GetUsers
{
    public class GetUsersQueryHandler(IStudioUnitOfWork applicationUnitOfWork)
    : IRequestHandler<GetUsersQuery, PaginatedResultDto<UserDto>>
    {
        private readonly IStudioUnitOfWork _uow = applicationUnitOfWork;

        public async Task<PaginatedResultDto<UserDto>> Handle(GetUsersQuery request,
                                             CancellationToken cancellationToken = default)
        {
            var filteredUsers = _uow.Users
                .Where(x => string.IsNullOrEmpty(request.SearchTerm) ||
                x.FirstName.Contains(request.SearchTerm) ||
                x.LastName.Contains(request.SearchTerm));

            var totalCount = await filteredUsers.CountAsync(cancellationToken);
            var users = await filteredUsers
                    .Skip(request.PageIndex * request.PageSize) // Pagination
                    .Take(request.PageSize)
                .Select(x => new UserDto
                {
                    Id = x.Id,
                    FirstName = x.FirstName,
                    LastName = x.LastName,
                    UserName = x.UserName,
                    Mobile = x.Mobile,
                    Active = x.Active,
                    Roles = string.Join("-", x.Roles.Select(r => ((Domain.Enums.Roles)r.RoleId).ToString()))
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
}
