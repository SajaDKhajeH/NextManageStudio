using Studio.Shared.Dtos;
using Studio.Shared.Requests;

namespace Studio.Application.Features.Users.Queries.GetUsers
{
    public class GetUsersQuery : PaginatedRequestBase, IRequest<PaginatedResultDto<UserDto>>;
}
