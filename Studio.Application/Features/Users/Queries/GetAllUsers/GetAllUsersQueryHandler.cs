using Studio.Application.Dtos;

namespace Studio.Application.Features.Users.Queries.GetAllUsers;

public class GetAllUsersQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetAllUsersQuery, List<ItemComboBoxDto>>
{
    private readonly IStudioUnitOfWork _uow = uow;
    public async Task<List<ItemComboBoxDto>> Handle(GetAllUsersQuery request, CancellationToken cancellationToken)
    {
        var users = await _uow.Users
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
