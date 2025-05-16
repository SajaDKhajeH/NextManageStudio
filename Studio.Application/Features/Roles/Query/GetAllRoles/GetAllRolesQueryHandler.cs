using Studio.Application.Dtos;

namespace Studio.Application.Features.Roles.Query.GetAllRoles;

public class GetAllRolesQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetAllRolesQuery, List<ItemComboBoxDto<byte>>>
{
    private readonly IStudioUnitOfWork _uow = uow;
    public async Task<List<ItemComboBoxDto<byte>>> Handle(GetAllRolesQuery request, CancellationToken cancellationToken)
    {
        return await _uow.Roles.Select(x => new ItemComboBoxDto<byte>
        {
            Title = x.Title,
            Id = x.Id
        }).ToListAsync(cancellationToken);
    }
}
