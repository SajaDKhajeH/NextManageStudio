namespace Studio.Application.Features.Authentication.Queries.ValidateSession;

/// <summary>
/// True when the staff user behind an access token is still allowed to use it:
/// the user and the user-role are active, not deleted, belong to the current tenant and to each other.
/// </summary>
public sealed record ValidateUserSessionQuery(long UserId, long UserRoleId) : IRequest<bool>;

public sealed class ValidateUserSessionQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<ValidateUserSessionQuery, bool>
{
    public async Task<bool> Handle(ValidateUserSessionQuery request, CancellationToken cancellationToken)
    {
        if (request.UserId <= 0)
            return false;

        if (request.UserRoleId <= 0)
        {
            return await uow.Users
                .AsNoTracking()
                .AnyAsync(u => u.Id == request.UserId && u.Active, cancellationToken);
        }

        // Global query filters (tenant + soft delete) apply to both UserRole and the joined User.
        return await uow.UserRoles
            .AsNoTracking()
            .AnyAsync(r => r.Id == request.UserRoleId
                        && r.UserId == request.UserId
                        && r.Active
                        && r.User.Active, cancellationToken);
    }
}
