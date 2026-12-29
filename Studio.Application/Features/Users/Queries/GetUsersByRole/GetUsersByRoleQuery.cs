using Studio.Application.Dtos;
using Studio.Application.Features.Roles;
using Studio.Application.Features.Users.Queries.GetAllUsers;

namespace Studio.Application.Features.Users.Queries.GetUsersByRole;

/// <summary>Active people of one role, for the team columns of the project form.</summary>
/// <param name="Role"><c>Role.Name</c>; a role the platform admin added has no enum member.</param>
public record GetUsersByRoleQuery(string Role) : IRequest<List<ItemComboBoxDto>>;

public class GetUsersByRoleQueryHandler(IStudioUnitOfWork uow, ISender sender)
    : IRequestHandler<GetUsersByRoleQuery, List<ItemComboBoxDto>>
{
    public async Task<List<ItemComboBoxDto>> Handle(GetUsersByRoleQuery request, CancellationToken ct)
        => (await RoleActivation.AvailableAsync(uow, ct))
            .FirstOrDefault(x => string.Equals(x.Name, request.Role, StringComparison.OrdinalIgnoreCase)) is { } role
            ? await sender.Send(new GetAllUsersQuery { Role = [(Domain.Enums.Roles)role.Id] }, ct)
            : [];
}
