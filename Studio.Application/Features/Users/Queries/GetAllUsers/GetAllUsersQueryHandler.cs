using Studio.Application.Dtos;

namespace Studio.Application.Features.Users.Queries.GetAllUsers;

public class GetAllUsersQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetAllUsersQuery, List<ItemComboBoxDto>>
{
    public async Task<List<ItemComboBoxDto>> Handle(GetAllUsersQuery request, CancellationToken cancellationToken)
    {
        var users = await uow.Users
        .Where(x =>
                    x.Active &&
                    (request.Role == null || x.Roles.Any(y => request.Role.Value.HasFlag((Domain.Enums.Roles)y.Id)))
        ).Select(x => new ItemComboBoxDto
        {
            Id = x.Id,
            Title = $"{x.FirstName} {x.LastName}"
        }).ToListAsync(cancellationToken);

        return users;
    }
}
