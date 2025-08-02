using Studio.Application.Dtos;

namespace Studio.Application.Features.Users.Queries.GetAllUsers;

public class GetAllUsersQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetAllUsersQuery, List<ItemComboBoxDto>>
{
    public async Task<List<ItemComboBoxDto>> Handle(GetAllUsersQuery request, CancellationToken cancellationToken)
    {
        var users = await uow.Users
            .Include(x => x.UserRoles)
            .Where(x =>
                x.Active &&
                (request.Role == null || x.UserRoles.Any(y => request.Role.Contains((Domain.Enums.Roles)y.RoleId)))
         ).Select(x => new ItemComboBoxDto
        {
            Id = x.Id,
            Title = $"{x.FirstName} {x.LastName}"
        }).ToListAsync(cancellationToken);

        return users;
    }
}
