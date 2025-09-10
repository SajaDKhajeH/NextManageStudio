using Studio.Application.Dtos;

namespace Studio.Application.Features.Users.Queries.GetAllUsersRoles;

public class GetAllUsersRolesQuery : IRequest<List<ItemComboBoxDto>>
{
    public Domain.Enums.Roles[] ShowRoles { get; set; }
    public Domain.Enums.Roles[] SkipRoles { get; set; }
}