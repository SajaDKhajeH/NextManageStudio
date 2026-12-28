using Studio.Application.Dtos;
using Studio.Application.Features.Roles;
using Studio.Application.Features.Users.Queries.GetAllUsers;

namespace Studio.Application.Features.Users.Queries.GetUsersByRole;

/// <summary>Active people of one role, for the team columns of the project form.</summary>
public record GetUsersByRoleQuery(Domain.Enums.Roles Role) : IRequest<List<ItemComboBoxDto>>;

public class GetUsersByRoleQueryHandler(IStudioUnitOfWork uow, ISender sender)
    : IRequestHandler<GetUsersByRoleQuery, List<ItemComboBoxDto>>
{
    public async Task<List<ItemComboBoxDto>> Handle(GetUsersByRoleQuery request, CancellationToken ct)
        => await RoleActivation.IsAvailableAsync(uow, request.Role, ct)
            ? await sender.Send(new GetAllUsersQuery { Role = [request.Role] }, ct)
            : [];
}
