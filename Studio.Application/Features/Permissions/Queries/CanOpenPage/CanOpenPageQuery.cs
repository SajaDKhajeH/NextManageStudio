using Studio.Application.Common.Interfaces;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Permissions.Queries.CanOpenPage;

/// <summary>Whether the current user was granted <paramref name="Page"/>: an Admin always, anyone else by the page grant of their role.</summary>
public record CanOpenPageQuery(Pages Page) : IRequest<bool>;

public class CanOpenPageQueryHandler(IStudioUnitOfWork uow, ICurrentUserService currentUser) : IRequestHandler<CanOpenPageQuery, bool>
{
    public async Task<bool> Handle(CanOpenPageQuery request, CancellationToken ct)
    {
        if (currentUser.Role == Domain.Enums.Roles.Admin)
            return true;

        var userRoleId = currentUser.UserRoleId;
        var pageId = (short)request.Page;
        return await uow.Permissions.AsNoTracking()
            .AnyAsync(x => x.UserRoleId == userRoleId && x.PageId == pageId, ct);
    }
}
