using Studio.Application.Dtos;
using Studio.Application.Features.Items.Queries.GetAllItems;

namespace Studio.Application.Features.Users.Queries.GetAllUsers
{
    public class GetAllUsersQueryHandler(IStudioUnitOfWork unitOfWork) : IRequestHandler<GetAllUsersQuery, List<ItemComboBoxDto>>
    {
        private readonly IStudioUnitOfWork _uow = unitOfWork;
        public async Task<List<ItemComboBoxDto>> Handle(GetAllUsersQuery request, CancellationToken cancellationToken)
        {
            var users = await _uow.Users
            .Where(x => 
                        x.Active &&
                        (request.Role == null || x.Roles.Any(y => y.RoleId == (byte)request.Role))
            ).AsNoTracking()
            .Select(x => new ItemComboBoxDto
            {
                Id = x.Id,
                Title = $"{x.FirstName} {x.LastName}"
            }).ToListAsync(cancellationToken);

            return users;
        }
    }
}
