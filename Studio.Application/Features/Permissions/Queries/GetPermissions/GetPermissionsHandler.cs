namespace Studio.Application.Features.Permissions.Queries.GetPermissions;

public class GetPermissionsHandler(IStudioUnitOfWork uow)
: IRequestHandler<GetPermissionsQuery, List<PermissionsDto>>
{
    public async Task<List<PermissionsDto>> Handle(GetPermissionsQuery request, CancellationToken cancellationToken)
    {
        var permissions = await uow.Pages
            .AsNoTracking()
            // Staff pay is the Admin's alone: there is nothing to grant.
            .Where(x => x.Id != (short)Domain.Enums.Pages.StaffPay && x.Id != (short)Domain.Enums.Pages.StaffPayRates
                        && x.Id != (short)Domain.Enums.Pages.CommissionSettlements)
            .OrderBy(x => x.Priority)
            .Select(x => new PermissionsDto
            {
                Id = x.Id,
                Name = x.Name,
                Title = x.Title,
                HasPermission = x.Permissions.Any(y => y.UserRoleId == request.UserRoleId)
            })
            .ToListAsync(cancellationToken);
        return permissions;
    }
}
