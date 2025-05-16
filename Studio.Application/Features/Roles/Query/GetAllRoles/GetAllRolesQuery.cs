using Studio.Application.Dtos;

namespace Studio.Application.Features.Roles.Query.GetAllRoles;

public record GetAllRolesQuery : IRequest<List<ItemComboBoxDto<byte>>>;