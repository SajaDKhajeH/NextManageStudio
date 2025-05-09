using Studio.Application.Dtos;

namespace Studio.Application.Features.Users.Queries.GetAllUsers
{
    public record GetAllUsersQuery : IRequest<List<ItemComboBoxDto>>
    {
        public Domain.Enums.Roles? Role { get; set; }
    }
}
