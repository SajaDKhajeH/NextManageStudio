using FluentValidation;
using Microsoft.Extensions.Logging;
using Studio.Application.Features.StaffPay;
using Studio.Domain.Entities;
using Studio.Domain.Extentions;
using Studio.Shared.Constants;

namespace Studio.Application.Features.Roles.Platform;

// The platform admin's staff roles: which exist, and which studio has which. Studios never see this list.

/// <param name="ForAll">Every studio has it; <c>false</c> = only the studios of <paramref name="TenantIds"/>.</param>
/// <param name="UsedByTenantIds">Studios where somebody has the role now.</param>
/// <param name="People">How many people have it, in all studios.</param>
/// <param name="CanDelete">An added role nobody ever had; a used one can only be retired.</param>
public sealed record PlatformRoleDto(byte Id, string Title, bool IsCustom, bool IsTeamColumn, bool ForAll, bool Active, int People,
    List<int> TenantIds, List<int> UsedByTenantIds, bool CanDelete);

public sealed record PlatformRoleTenantDto(int Id, string Title, bool Active);
public sealed record PlatformRolesDto(List<PlatformRoleDto> Roles, List<PlatformRoleTenantDto> Tenants);

public record GetPlatformRolesQuery : IRequest<Result<PlatformRolesDto>>;

public class GetPlatformRolesQueryHandler(IStudioUnitOfWork uow, IStaffPayStore pay) : IRequestHandler<GetPlatformRolesQuery, Result<PlatformRolesDto>>
{
    public async Task<Result<PlatformRolesDto>> Handle(GetPlatformRolesQuery request, CancellationToken ct)
    {
        var tenants = await uow.Tenants.AsNoTracking().OrderBy(x => x.BusinessName).ThenBy(x => x.Id)
            .Select(x => new PlatformRoleTenantDto(x.Id, x.BusinessName ?? x.FullName, x.Active)).ToListAsync(ct);
        var given = (await PlatformRoleRules.GivenAsync(uow, ct)).ToLookup(x => x.Key, x => x.TenantId);
        // Every studio on purpose: the platform admin decides for all of them. Counts only, nobody's name.
        var holders = (await uow.UserRoles.IgnoreQueryFilters().AsNoTracking()
                .GroupBy(x => new { x.RoleId, x.TenantId })
                .Select(g => new { g.Key.RoleId, g.Key.TenantId, People = g.Count(x => x.Active && !x.Deleted && x.User.Active) }).ToListAsync(ct))
            .ToLookup(x => x.RoleId);

        var roles = new List<PlatformRoleDto>();
        foreach (var x in PlatformRoleRules.Listed(await uow.Roles.AsNoTracking().OrderBy(x => x.Id).ToListAsync(ct)))
        {
            var custom = PlatformRoleRules.IsCustom(x);
            roles.Add(new PlatformRoleDto(x.Id, x.Title, custom, x.IsTeamColumn, !x.RequiresActivation, x.Active, holders[x.Id].Sum(h => h.People),
                [.. given[TenantFeatureKeys.ForRole(x.Name)].Order()], [.. holders[x.Id].Where(h => h.People > 0).Select(h => h.TenantId).Order()],
                custom && !holders[x.Id].Any() && !await pay.IsRoleUsedInAnyStudioAsync(x.Id, ct)));
        }
        return Result<PlatformRolesDto>.Ok(new(roles, tenants));
    }
}

/// <param name="Id">Null adds a role. Of a built-in role only the studios can be changed.</param>
/// <param name="TenantIds">The studios that have it, when it is not for all.</param>
public record SavePlatformRoleCommand(byte? Id, string Title, bool IsTeamColumn, bool ForAll, bool Active, List<int> TenantIds) : IRequest<Result<byte>>;

public class SavePlatformRoleCommandValidator : AbstractValidator<SavePlatformRoleCommand>
{
    public SavePlatformRoleCommandValidator()
    {
        RuleFor(x => x.Title).Must(x => !string.IsNullOrWhiteSpace(x)).WithMessage("عنوان نقش را وارد کنید");
        RuleFor(x => x.Title).Must(x => x == null || x.Trim().Length <= 59).WithMessage("عنوان نقش حداکثر ۵۹ نویسه است");
        RuleFor(x => x.TenantIds).NotNull().When(x => !x.ForAll).WithMessage("مشتری‌ها را انتخاب کنید");
    }
}

public class SavePlatformRoleCommandHandler(IStudioUnitOfWork uow, ILogger<SavePlatformRoleCommandHandler> logger)
    : IRequestHandler<SavePlatformRoleCommand, Result<byte>>
{
    public Task<Result<byte>> Handle(SavePlatformRoleCommand request, CancellationToken cancellationToken) => uow.ExecuteInTransactionAsync(async ct =>
    {
        await uow.AcquireExclusiveLockAsync(PlatformRoleRules.Lock, ct);
        var all = await uow.Roles.OrderBy(x => x.Id).ToListAsync(ct);
        Role role;
        if (request.Id == null)
        {
            // Ids are never handed out twice while a row exists; a deleted role was never used.
            var id = Math.Max(RoleExtentions.FirstCustomId, all.Max(x => x.Id) + 1);
            if (id > byte.MaxValue)
                return Result<byte>.Conflict("تعداد نقش‌ها به سقف رسیده است");
            role = new Role { Id = (byte)id, Name = $"{RoleExtentions.CustomNamePrefix}{id}", Active = true };
            uow.Roles.Add(role);
        }
        else
        {
            role = PlatformRoleRules.Listed(all).FirstOrDefault(x => x.Id == request.Id);
            if (role == null)
                return Result<byte>.NotFound("این نقش پیدا نشد؛ صفحه را تازه کنید");
        }

        if (PlatformRoleRules.IsCustom(role))
        {
            var title = request.Title.Trim();
            if (all.Any(x => x.Id != role.Id && x.Active && string.Equals(x.Title?.Trim(), title, StringComparison.OrdinalIgnoreCase)))
                return Result<byte>.Conflict($"نقشی با عنوان «{title}» وجود دارد");
            (role.Title, role.IsTeamColumn, role.RequiresActivation, role.Active) = (title, request.IsTeamColumn, !request.ForAll, request.Active);
        }
        else if (!role.RequiresActivation)
            return Result<byte>.Invalid("این نقش برای همهٔ مشتری‌ها است و تغییر نمی‌کند");

        var saved = await uow.SaveChangesAsync(ct);
        if (saved.Success && role.RequiresActivation)
            saved = await GiveAsync(role, request.TenantIds ?? [], ct);
        if (!saved.Success)
            return Result<byte>.Failed(saved.ErrorType, saved.Message);
        logger.LogInformation("Staff role {RoleId} was saved by a platform admin (for all studios: {ForAll}, active: {Active})",
            role.Id, !role.RequiresActivation, role.Active);
        return Result<byte>.Ok(role.Id);
    }, cancellationToken);

    /// <summary>Makes <paramref name="wanted"/> the studios that have the role, writing only the ones that change.</summary>
    private async Task<Result> GiveAsync(Role role, List<int> wanted, CancellationToken ct)
    {
        var known = (await uow.Tenants.AsNoTracking().Select(x => x.Id).ToListAsync(ct)).ToHashSet();
        if (wanted.Any(x => !known.Contains(x)))
            return Result.NotFound("یکی از مشتری‌ها پیدا نشد؛ صفحه را تازه کنید");
        var key = TenantFeatureKeys.ForRole(role.Name);
        var given = (await PlatformRoleRules.GivenAsync(uow, ct)).Where(x => x.Key == key).Select(x => x.TenantId).ToHashSet();
        foreach (var tenantId in given.Where(x => !wanted.Contains(x)).Concat(wanted.Distinct().Where(x => !given.Contains(x))).Order())
        {
            var saved = await PlatformRoleRules.SetAsync(uow, tenantId, key, !given.Contains(tenantId), ct);
            if (!saved.Success)
                return saved;
        }
        return Result.Ok();
    }
}

public record DeletePlatformRoleCommand(byte Id) : IRequest<Result>;

public class DeletePlatformRoleCommandHandler(IStudioUnitOfWork uow, IStaffPayStore pay, ILogger<DeletePlatformRoleCommandHandler> logger)
    : IRequestHandler<DeletePlatformRoleCommand, Result>
{
    public Task<Result> Handle(DeletePlatformRoleCommand request, CancellationToken cancellationToken) => uow.ExecuteInTransactionAsync(async ct =>
    {
        await uow.AcquireExclusiveLockAsync(PlatformRoleRules.Lock, ct);
        var role = await uow.Roles.FirstOrDefaultAsync(x => x.Id == request.Id && x.Id >= RoleExtentions.FirstCustomId, ct);
        if (role == null)
            return Result.NotFound("این نقش پیدا نشد؛ صفحه را تازه کنید");
        if (await uow.UserRoles.IgnoreQueryFilters().AnyAsync(x => x.RoleId == role.Id, ct) || await pay.IsRoleUsedInAnyStudioAsync(role.Id, ct))
            return Result.Conflict("این نقش استفاده شده است و حذف نمی‌شود؛ می‌توانید آن را کنار بگذارید");

        // The studios' choices about it go too: the id may be given to another role later.
        string[] keys = [TenantFeatureKeys.ForRole(role.Name), TenantFeatureKeys.ForTeam(role.Name)];
        foreach (var tenantId in await uow.TenantFeatures.IgnoreQueryFilters().Where(x => keys.Contains(x.Key)).Select(x => x.TenantId).Distinct().ToListAsync(ct))
        {
            uow.UseTenant(tenantId);
            uow.TenantFeatures.RemoveRange(await uow.TenantFeatures.Where(x => keys.Contains(x.Key)).ToListAsync(ct));
            var cleared = await uow.SaveChangesAsync(ct);
            if (!cleared.Success)
                return cleared;
        }
        uow.Roles.Remove(role);
        var saved = await uow.SaveChangesAsync(ct);
        if (saved.Success)
            logger.LogInformation("Staff role {RoleId} was deleted by a platform admin", role.Id);
        return saved;
    }, cancellationToken);
}

/// <param name="ForAll">Not a choice for this studio: every studio has it.</param>
/// <param name="InTeam">A column of the project team here, as long as the studio has the role.</param>
public sealed record TenantRoleDto(byte Id, string Title, bool IsCustom, bool ForAll, bool Enabled, int People, bool InTeam);

/// <summary>The roles of one studio, for its own window.</summary>
public record GetTenantRolesQuery(int TenantId) : IRequest<Result<List<TenantRoleDto>>>;

public class GetTenantRolesQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetTenantRolesQuery, Result<List<TenantRoleDto>>>
{
    public async Task<Result<List<TenantRoleDto>>> Handle(GetTenantRolesQuery request, CancellationToken ct)
    {
        if (!await uow.Tenants.AnyAsync(x => x.Id == request.TenantId, ct))
            return Result<List<TenantRoleDto>>.NotFound("مشتری یافت نشد");

        // The request runs on the platform admin's own domain: switch to the chosen tenant.
        uow.UseTenant(request.TenantId);
        var enabled = await TenantFeatures.TenantFeatureStore.EnabledKeysAsync(uow, ct);
        var team = await RoleActivation.TeamChoicesAsync(uow, ct);
        var people = await uow.UserRoles.AsNoTracking().Where(x => x.Active && x.User.Active).GroupBy(x => x.RoleId)
            .Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count, ct);
        var roles = PlatformRoleRules.Listed(await uow.Roles.AsNoTracking().Where(x => x.Active).OrderBy(x => x.Id).ToListAsync(ct));
        return Result<List<TenantRoleDto>>.Ok(roles.Select(x => new TenantRoleDto(x.Id, x.Title, PlatformRoleRules.IsCustom(x), !x.RequiresActivation,
            RoleActivation.IsAvailable(x, enabled), people.GetValueOrDefault(x.Id), RoleActivation.IsInTeam(x, team))).ToList());
    }
}

public record SetTenantRoleCommand(int TenantId, byte RoleId, bool Enabled) : IRequest<Result>;

public class SetTenantRoleCommandHandler(IStudioUnitOfWork uow, ILogger<SetTenantRoleCommandHandler> logger) : IRequestHandler<SetTenantRoleCommand, Result>
{
    public Task<Result> Handle(SetTenantRoleCommand request, CancellationToken cancellationToken) => uow.ExecuteInTransactionAsync(async ct =>
    {
        await uow.AcquireExclusiveLockAsync(PlatformRoleRules.Lock, ct);
        if (!await uow.Tenants.AnyAsync(x => x.Id == request.TenantId, ct))
            return Result.NotFound("مشتری یافت نشد");
        var role = await uow.Roles.AsNoTracking().FirstOrDefaultAsync(x => x.Id == request.RoleId && x.Active, ct);
        if (role == null)
            return Result.NotFound("این نقش پیدا نشد؛ صفحه را تازه کنید");
        if (!role.RequiresActivation)
            return Result.Invalid("این نقش برای همهٔ مشتری‌ها است");

        var saved = await PlatformRoleRules.SetAsync(uow, request.TenantId, TenantFeatureKeys.ForRole(role.Name), request.Enabled, ct);
        if (saved.Success)
            logger.LogInformation("Staff role {RoleId} of tenant {TenantId} was set to {Enabled} by a platform admin", role.Id, request.TenantId, request.Enabled);
        return saved;
    }, cancellationToken);
}

/// <summary>Shows or hides a role's column in the project team of one studio. People who are on a team already stay there.</summary>
public record SetTenantTeamRoleCommand(int TenantId, byte RoleId, bool Shown) : IRequest<Result>;

public class SetTenantTeamRoleCommandHandler(IStudioUnitOfWork uow, ILogger<SetTenantTeamRoleCommandHandler> logger) : IRequestHandler<SetTenantTeamRoleCommand, Result>
{
    public Task<Result> Handle(SetTenantTeamRoleCommand request, CancellationToken cancellationToken) => uow.ExecuteInTransactionAsync(async ct =>
    {
        await uow.AcquireExclusiveLockAsync(PlatformRoleRules.Lock, ct);
        if (!await uow.Tenants.AnyAsync(x => x.Id == request.TenantId, ct))
            return Result.NotFound("مشتری یافت نشد");
        uow.UseTenant(request.TenantId);
        var role = (await RoleActivation.AvailableAsync(uow, ct)).FirstOrDefault(x => x.Id == request.RoleId);
        if (role == null)
            return Result.Invalid("این مشتری این نقش را ندارد؛ اول خود نقش را برایش روشن کنید");

        var saved = await PlatformRoleRules.SetAsync(uow, request.TenantId, TenantFeatureKeys.ForTeam(role.Name), request.Shown, ct);
        if (saved.Success)
            logger.LogInformation("Team column of role {RoleId} of tenant {TenantId} was set to {Shown} by a platform admin", role.Id, request.TenantId, request.Shown);
        return saved;
    }, cancellationToken);
}

internal static class PlatformRoleRules
{
    /// <summary>One lock for the whole catalog: it is changed rarely, and ids and titles must stay unique.</summary>
    public const string Lock = "platform-roles";

    public static bool IsCustom(Role role) => ((Domain.Enums.Roles)role.Id).IsCustom();

    /// <summary>Without the retired built-in roles, which nobody can bring back.</summary>
    public static IEnumerable<Role> Listed(IEnumerable<Role> roles) => roles.Where(x => x.Active || IsCustom(x));

    /// <summary>Every role that is switched on, of every studio.</summary>
    public static async Task<List<(int TenantId, string Key)>> GivenAsync(IStudioUnitOfWork uow, CancellationToken ct)
        => (await uow.TenantFeatures.IgnoreQueryFilters().AsNoTracking().Where(x => x.Enabled && x.Key.StartsWith("role."))
            .Select(x => new { x.TenantId, x.Key }).ToListAsync(ct)).Select(x => (x.TenantId, x.Key)).ToList();

    /// <summary>Scopes <paramref name="uow"/> to the studio and writes its row. The caller holds <see cref="Lock"/>.</summary>
    public static async Task<Result> SetAsync(IStudioUnitOfWork uow, int tenantId, string key, bool enabled, CancellationToken ct)
    {
        uow.UseTenant(tenantId);
        var row = await uow.TenantFeatures.FirstOrDefaultAsync(x => x.Key == key, ct);
        if (row == null)
            uow.TenantFeatures.Add(row = new TenantFeature { TenantId = tenantId, Key = key });
        row.Enabled = enabled;
        row.UpdatedAtUtc = DateTime.UtcNow;
        return await uow.SaveChangesAsync(ct);
    }
}
