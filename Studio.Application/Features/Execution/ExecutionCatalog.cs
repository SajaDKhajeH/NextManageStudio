using Studio.Application.Common.Interfaces;
using Studio.Application.Dtos;
using Studio.Domain.Entities.Execution;
using Studio.Domain.Enums;
using System.Security.Cryptography;
using System.Text;

namespace Studio.Application.Features.Execution;

// Catalog, personnel eligibility and status mappings (Admin only — enforced by the controller).

public record ExecutionRoleItem(long Id, string Title, int DisplayOrder, bool Active, bool Required, bool Visible,
    bool CommissionEligible, List<long> ProjectTypeIds, List<long> EligiblePersonnelIds, int Version);

public record ExecutionRoleLookups(List<ItemComboBoxDto> ProjectTypes, List<ItemComboBoxDto> People, List<ItemComboBoxDto> Statuses);

public record ExecutionRolePermissions(bool CanView, bool CanManage, bool CanMap);

public record ExecutionRoleListDto(List<ExecutionRoleItem> Items, int TotalCount, ExecutionRoleLookups Lookups,
    ExecutionRolePermissions Permissions);

public record ExecutionRoleSavedDto(long Id, int Version);

public record GetExecutionRolesQuery(int PageIndex = 1, int PageSize = 100) : IRequest<Result<ExecutionRoleListDto>>;

public record SaveExecutionRoleCommand(long? Id, int? Version, string Title, int DisplayOrder, bool Active, bool Required,
    bool Visible, bool CommissionEligible, List<long> ProjectTypeIds, List<long> EligiblePersonnelIds)
    : IRequest<Result<ExecutionRoleSavedDto>>;

public record PersonnelEligibilityDto(long PersonnelId, string PersonnelTitle, List<ItemComboBoxDto> Roles, List<long> RoleIds,
    bool CanManage, string Version);

public record VersionDto(string Version);

public record GetPersonnelEligibilityQuery(long UserId) : IRequest<Result<PersonnelEligibilityDto>>;

public record SavePersonnelEligibilityCommand(long PersonnelId, List<long> RoleIds, string Version) : IRequest<Result<VersionDto>>;

public record StatusMappingDto(long RoleId, bool Required, List<long> ProjectTypeIds);

public record StatusMappingsDto(string Version, List<ItemComboBoxDto> Roles, List<StatusMappingDto> Mappings);

public record GetStatusMappingsQuery(long StatusId) : IRequest<Result<StatusMappingsDto>>;

public record SaveStatusMappingsCommand(long StatusId, string Version, List<StatusMappingDto> Mappings) : IRequest<Result<VersionDto>>;

public static class ExecutionCatalog
{
    public const string ConflictMessage = "این اطلاعات در این فاصله توسط کاربر دیگری تغییر کرده است. دوباره باز کنید.";

    public static string Fingerprint(IEnumerable<string> parts)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join(";", parts.Order(StringComparer.Ordinal)))))[..16];

    public static string LockName(int tenantId) => $"execution-catalog:{tenantId}";

    public static Task<List<ItemComboBoxDto>> ProjectTypesAsync(IStudioUnitOfWork uow, CancellationToken ct)
        => uow.Items.AsNoTracking().Where(x => x.CategoryId == (short)Categories.ProjectType && x.Active)
            .OrderBy(x => x.Priority)
            .Select(x => new ItemComboBoxDto { Id = x.Id, Title = x.Title }).ToListAsync(ct);

    /// <summary>Statuses that can mean completed work: active and not the failed one.</summary>
    public static Task<List<ItemComboBoxDto>> StatusesAsync(IStudioUnitOfWork uow, CancellationToken ct)
        => uow.ProjectStatuses.AsNoTracking()
            .Where(x => x.Active && x.StepKey != Domain.Enums.ProjectStatuses.FailedFinished)
            .OrderBy(x => x.Priority)
            .Select(x => new ItemComboBoxDto { Id = x.Id, Title = x.Title }).ToListAsync(ct);
}

public class GetExecutionRolesQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetExecutionRolesQuery, Result<ExecutionRoleListDto>>
{
    public async Task<Result<ExecutionRoleListDto>> Handle(GetExecutionRolesQuery request, CancellationToken ct)
    {
        var page = Math.Max(1, request.PageIndex);
        var size = Math.Clamp(request.PageSize, 1, 200);
        var total = await uow.ExecutionRoles.CountAsync(ct);
        var roles = await uow.ExecutionRoles.AsNoTracking().OrderBy(x => x.DisplayOrder).ThenBy(x => x.Id)
            .Skip((page - 1) * size).Take(size).ToListAsync(ct);
        var eligibility = await uow.ExecutionRoleEligibilities.AsNoTracking().ToListAsync(ct);

        return Result<ExecutionRoleListDto>.Ok(new ExecutionRoleListDto(
            roles.Select(x => new ExecutionRoleItem(x.Id, x.Title, x.DisplayOrder, x.Active, x.Required, x.Visible,
                x.CommissionEligible, ExecutionRules.Ids(x.ProjectTypeIds),
                eligibility.Where(e => e.ExecutionRoleId == x.Id).Select(e => e.UserId).ToList(), x.Version)).ToList(),
            total,
            new ExecutionRoleLookups(await ExecutionCatalog.ProjectTypesAsync(uow, ct), await ExecutionPeople.ActiveAsync(uow, ct),
                await ExecutionCatalog.StatusesAsync(uow, ct)),
            new ExecutionRolePermissions(true, true, true)));
    }
}

public class SaveExecutionRoleCommandHandler(IStudioUnitOfWork uow, ICurrentTenantService tenantService)
    : IRequestHandler<SaveExecutionRoleCommand, Result<ExecutionRoleSavedDto>>
{
    public async Task<Result<ExecutionRoleSavedDto>> Handle(SaveExecutionRoleCommand request, CancellationToken ct)
    {
        var tenantId = tenantService.CurrentTenant.TenantId;
        var title = request.Title?.Trim();
        if (string.IsNullOrEmpty(title) || title.Length > 100 || request.DisplayOrder < 0)
            return Result<ExecutionRoleSavedDto>.Invalid("عنوان و ترتیب نقش را درست وارد کنید");
        if (request.Required && !request.Visible)
            return Result<ExecutionRoleSavedDto>.Invalid("نقش الزامی باید در تیم اجرایی نمایش داده شود");

        ExecutionRole saved = null;
        var result = await uow.ExecuteInTransactionAsync<Result>(async txCt =>
        {
            await uow.AcquireExclusiveLockAsync(ExecutionCatalog.LockName(tenantId), txCt);

            var role = request.Id is > 0 ? await uow.ExecutionRoles.FirstOrDefaultAsync(x => x.Id == request.Id, txCt) : null;
            if (request.Id is > 0 && role == null)
                return Result.NotFound("نقش اجرایی یافت نشد");
            if (role != null && role.Version != request.Version)
                return Result.Conflict(ExecutionCatalog.ConflictMessage);
            var currentId = request.Id ?? 0;
            if (await uow.ExecutionRoles.AnyAsync(x => x.Title == title && x.Id != currentId, txCt))
                return Result.Conflict("نقشی با این عنوان وجود دارد");

            var typeIds = (request.ProjectTypeIds ?? []).Distinct().ToList();
            var known = ExecutionRules.Ids(role?.ProjectTypeIds);
            var newTypes = typeIds.Except(known).ToList();
            if (newTypes.Count > 0 && await uow.Items.CountAsync(x => newTypes.Contains(x.Id)
                    && x.CategoryId == (short)Categories.ProjectType, txCt) != newTypes.Count)
                return Result.Invalid("نوع پروژه انتخاب‌شده معتبر نیست");

            var current = role == null
                ? []
                : await uow.ExecutionRoleEligibilities.Where(x => x.ExecutionRoleId == role.Id).ToListAsync(txCt);
            var people = (request.EligiblePersonnelIds ?? []).Distinct().ToList();
            var added = people.Where(id => current.All(x => x.UserId != id)).ToList();
            if (added.Count > 0 && await uow.Users.CountAsync(x => added.Contains(x.Id) && x.Active, txCt) != added.Count)
                return Result.Invalid("پرسنل انتخاب‌شده معتبر یا فعال نیست");

            if (role == null)
            {
                role = new ExecutionRole { TenantId = tenantId };
                uow.ExecutionRoles.Add(role);
            }
            else
                role.Version++;
            role.Title = title;
            role.DisplayOrder = request.DisplayOrder;
            role.Active = request.Active;
            role.Required = request.Required;
            role.Visible = request.Visible;
            role.CommissionEligible = request.CommissionEligible;
            role.ProjectTypeIds = ExecutionRules.Csv(typeIds);

            var first = await uow.SaveChangesAsync(txCt); // the role id for the eligibility rows
            if (!first.Success)
                return first;
            uow.ExecutionRoleEligibilities.RemoveRange(current.Where(x => !people.Contains(x.UserId)));
            uow.ExecutionRoleEligibilities.AddRange(added.Select(id => new ExecutionRoleEligibility
            {
                TenantId = tenantId,
                ExecutionRoleId = role.Id,
                UserId = id
            }));
            saved = role;
            return await uow.SaveChangesAsync(txCt);
        }, ct);

        return result.Success
            ? Result<ExecutionRoleSavedDto>.Ok(new ExecutionRoleSavedDto(saved.Id, saved.Version))
            : result.Failed<ExecutionRoleSavedDto>();
    }
}

public class GetPersonnelEligibilityQueryHandler(IStudioUnitOfWork uow)
    : IRequestHandler<GetPersonnelEligibilityQuery, Result<PersonnelEligibilityDto>>
{
    public async Task<Result<PersonnelEligibilityDto>> Handle(GetPersonnelEligibilityQuery request, CancellationToken ct)
    {
        var names = await ExecutionPeople.NamesAsync(uow, [request.UserId], ct);
        if (!names.TryGetValue(request.UserId, out var name))
            return Result<PersonnelEligibilityDto>.NotFound("پرسنل یافت نشد");
        var roleIds = await uow.ExecutionRoleEligibilities.AsNoTracking().Where(x => x.UserId == request.UserId)
            .Select(x => x.ExecutionRoleId).ToListAsync(ct);
        var roles = (await uow.ExecutionRoles.AsNoTracking().OrderBy(x => x.DisplayOrder).ToListAsync(ct))
            .Where(x => x.Active || roleIds.Contains(x.Id))
            .Select(x => new ItemComboBoxDto { Id = x.Id, Title = x.Active ? x.Title : x.Title + " (غیرفعال)" }).ToList();
        // Inactive roles are listed only while the person still has them, so an Admin can prepare them after activating.
        if (roles.Count == 0)
            roles = (await uow.ExecutionRoles.AsNoTracking().OrderBy(x => x.DisplayOrder).ToListAsync(ct))
                .Select(x => new ItemComboBoxDto { Id = x.Id, Title = x.Title + " (غیرفعال)" }).ToList();
        return Result<PersonnelEligibilityDto>.Ok(new PersonnelEligibilityDto(request.UserId, name, roles, roleIds, true,
            ExecutionCatalog.Fingerprint(roleIds.Select(x => x.ToString()))));
    }
}

public class SavePersonnelEligibilityCommandHandler(IStudioUnitOfWork uow, ICurrentTenantService tenantService)
    : IRequestHandler<SavePersonnelEligibilityCommand, Result<VersionDto>>
{
    public async Task<Result<VersionDto>> Handle(SavePersonnelEligibilityCommand request, CancellationToken ct)
    {
        var tenantId = tenantService.CurrentTenant.TenantId;
        var wanted = (request.RoleIds ?? []).Distinct().ToList();

        var result = await uow.ExecuteInTransactionAsync<Result>(async txCt =>
        {
            await uow.AcquireExclusiveLockAsync(ExecutionCatalog.LockName(tenantId), txCt);
            if (!await uow.Users.AnyAsync(x => x.Id == request.PersonnelId, txCt))
                return Result.NotFound("پرسنل یافت نشد");
            var current = await uow.ExecutionRoleEligibilities.Where(x => x.UserId == request.PersonnelId).ToListAsync(txCt);
            if (ExecutionCatalog.Fingerprint(current.Select(x => x.ExecutionRoleId.ToString())) != request.Version)
                return Result.Conflict(ExecutionCatalog.ConflictMessage);
            var added = wanted.Where(id => current.All(x => x.ExecutionRoleId != id)).ToList();
            if (added.Count > 0 && await uow.ExecutionRoles.CountAsync(x => added.Contains(x.Id), txCt) != added.Count)
                return Result.Invalid("نقش اجرایی انتخاب‌شده معتبر نیست");

            uow.ExecutionRoleEligibilities.RemoveRange(current.Where(x => !wanted.Contains(x.ExecutionRoleId)));
            uow.ExecutionRoleEligibilities.AddRange(added.Select(id => new ExecutionRoleEligibility
            {
                TenantId = tenantId,
                ExecutionRoleId = id,
                UserId = request.PersonnelId
            }));
            return await uow.SaveChangesAsync(txCt);
        }, ct);

        return result.Success
            ? Result<VersionDto>.Ok(new VersionDto(ExecutionCatalog.Fingerprint(wanted.Select(x => x.ToString()))))
            : result.Failed<VersionDto>();
    }
}

internal static class StatusMappingVersion
{
    public static string Of(IEnumerable<ExecutionStatusMapping> rows)
        => ExecutionCatalog.Fingerprint(rows.Select(x => $"{x.ExecutionRoleId}:{x.Required}:{x.ProjectTypeIds}"));
}

public class GetStatusMappingsQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetStatusMappingsQuery, Result<StatusMappingsDto>>
{
    public async Task<Result<StatusMappingsDto>> Handle(GetStatusMappingsQuery request, CancellationToken ct)
    {
        if ((await ExecutionCatalog.StatusesAsync(uow, ct)).All(x => x.Id != request.StatusId))
            return Result<StatusMappingsDto>.Invalid("این وضعیت برای تأیید فعالیت قابل استفاده نیست");
        var rows = await uow.ExecutionStatusMappings.AsNoTracking().Where(x => x.ProjectStatusId == request.StatusId).ToListAsync(ct);
        var mapped = rows.Select(x => x.ExecutionRoleId).ToList();
        var roles = (await uow.ExecutionRoles.AsNoTracking().OrderBy(x => x.DisplayOrder).ToListAsync(ct))
            .Where(x => x.Active || mapped.Contains(x.Id))
            .Select(x => new ItemComboBoxDto { Id = x.Id, Title = x.Title }).ToList();
        return Result<StatusMappingsDto>.Ok(new StatusMappingsDto(StatusMappingVersion.Of(rows), roles,
            rows.Select(x => new StatusMappingDto(x.ExecutionRoleId, x.Required, ExecutionRules.Ids(x.ProjectTypeIds))).ToList()));
    }
}

public class SaveStatusMappingsCommandHandler(IStudioUnitOfWork uow, ICurrentTenantService tenantService)
    : IRequestHandler<SaveStatusMappingsCommand, Result<VersionDto>>
{
    public async Task<Result<VersionDto>> Handle(SaveStatusMappingsCommand request, CancellationToken ct)
    {
        var tenantId = tenantService.CurrentTenant.TenantId;
        var wanted = request.Mappings ?? [];
        if (wanted.Any(x => x == null) || wanted.Select(x => x.RoleId).Distinct().Count() != wanted.Count)
            return Result<VersionDto>.Invalid("برای هر نقش فقط یک ردیف ثبت کنید");
        string version = null;

        var result = await uow.ExecuteInTransactionAsync<Result>(async txCt =>
        {
            await uow.AcquireExclusiveLockAsync(ExecutionCatalog.LockName(tenantId), txCt);
            if ((await ExecutionCatalog.StatusesAsync(uow, txCt)).All(x => x.Id != request.StatusId))
                return Result.Invalid("این وضعیت برای تأیید فعالیت قابل استفاده نیست");
            var current = await uow.ExecutionStatusMappings.Where(x => x.ProjectStatusId == request.StatusId).ToListAsync(txCt);
            if (StatusMappingVersion.Of(current) != request.Version)
                return Result.Conflict(ExecutionCatalog.ConflictMessage);
            var roleIds = wanted.Select(x => x.RoleId).ToList();
            if (roleIds.Count > 0 && await uow.ExecutionRoles.CountAsync(x => roleIds.Contains(x.Id), txCt) != roleIds.Count)
                return Result.Invalid("نقش اجرایی انتخاب‌شده معتبر نیست");

            var removed = current.Where(x => !roleIds.Contains(x.ExecutionRoleId)).ToList();
            uow.ExecutionStatusMappings.RemoveRange(removed);
            var kept = current.Except(removed).ToList();
            foreach (var mapping in wanted)
            {
                var row = kept.FirstOrDefault(x => x.ExecutionRoleId == mapping.RoleId);
                if (row == null)
                {
                    row = new ExecutionStatusMapping { TenantId = tenantId, ProjectStatusId = request.StatusId, ExecutionRoleId = mapping.RoleId };
                    uow.ExecutionStatusMappings.Add(row);
                    kept.Add(row);
                }
                row.Required = mapping.Required;
                row.ProjectTypeIds = ExecutionRules.Csv(mapping.ProjectTypeIds);
            }
            version = StatusMappingVersion.Of(kept);
            return await uow.SaveChangesAsync(txCt);
        }, ct);

        return result.Success ? Result<VersionDto>.Ok(new VersionDto(version)) : result.Failed<VersionDto>();
    }
}
