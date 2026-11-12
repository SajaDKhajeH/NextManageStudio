using Studio.Application.Common.Interfaces;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Projects;

/// <summary>
/// Project-type access for staff (SEC-P03 / SEC-P04) — one rule for every project command and query.
/// <para>
/// Model: <b>explicit deny</b>. A user-role may not use a project type when it has a <c>DataPermission</c>
/// (category ProjectType) row for that type with <c>CanView = false</c>; Admins are never restricted. A missing row
/// means allowed — the existing product rule, kept on purpose: switching to deny-by-default would remove every
/// non-admin's access to all projects wherever permissions were never configured. (Discount allowances are different:
/// there a missing row means 0%, see <c>InvoiceDiscountPolicy</c>.)
/// </para>
/// </summary>
public interface IProjectAccessService
{
    /// <summary>Project types the current user may not use (empty for Admins).</summary>
    Task<IReadOnlyCollection<long>> DeniedProjectTypeIdsAsync(CancellationToken ct);

    /// <summary><c>Forbidden</c> if any of <paramref name="projectTypeIds"/> is denied.</summary>
    Task<Result> CanUseProjectTypesAsync(IEnumerable<long> projectTypeIds, CancellationToken ct);

    /// <summary><c>NotFound</c> for an unknown project (tenant-filtered); <c>Forbidden</c> if any of its types is denied.</summary>
    Task<Result> CanAccessProjectAsync(long projectId, CancellationToken ct);
}

public sealed class ProjectAccessService(IStudioUnitOfWork uow, ICurrentUserService currentUser) : IProjectAccessService
{
    public const string ForbiddenMessage = "شما به این نوع پروژه دسترسی ندارید";

    private IReadOnlyCollection<long> _denied;

    public async Task<IReadOnlyCollection<long>> DeniedProjectTypeIdsAsync(CancellationToken ct)
    {
        if (_denied != null)
            return _denied;
        if (currentUser.Role == Domain.Enums.Roles.Admin)
            return _denied = [];

        var userRoleId = currentUser.UserRoleId;
        return _denied = await uow.DataPermissions
            .AsNoTracking()
            .Where(x => x.UserRoleId == userRoleId && x.Category == DataPermissionCategories.ProjectType && !x.CanView)
            .Select(x => x.RowId)
            .Distinct()
            .ToListAsync(ct);
    }

    public async Task<Result> CanUseProjectTypesAsync(IEnumerable<long> projectTypeIds, CancellationToken ct)
    {
        var denied = await DeniedProjectTypeIdsAsync(ct);
        return projectTypeIds.Any(denied.Contains) ? Result.Forbidden(ForbiddenMessage) : Result.Ok();
    }

    public async Task<Result> CanAccessProjectAsync(long projectId, CancellationToken ct)
    {
        if (!await uow.Projects.AnyAsync(x => x.Id == projectId, ct))
            return Result.NotFound("پروژه یافت نشد");

        var denied = await DeniedProjectTypeIdsAsync(ct);
        if (denied.Count == 0)
            return Result.Ok();

        var typeIds = await uow.ProjectProjectTypes
            .Where(x => x.ProjectId == projectId)
            .Select(x => x.ProjectTypeId)
            .ToListAsync(ct);
        return typeIds.Any(denied.Contains) ? Result.Forbidden(ForbiddenMessage) : Result.Ok();
    }
}

/// <summary>List filtering for the same rule (translated to SQL).</summary>
public static class ProjectAccessQueryExtensions
{
    public static IQueryable<Project> WhereAccessible(this IQueryable<Project> query, IReadOnlyCollection<long> deniedProjectTypeIds)
        => deniedProjectTypeIds.Count == 0
            ? query
            : query.Where(p => !p.ProjectProjectTypes.Any(t => deniedProjectTypeIds.Contains(t.ProjectTypeId)));
}
