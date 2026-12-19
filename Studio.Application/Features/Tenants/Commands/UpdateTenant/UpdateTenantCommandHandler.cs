using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Tenants;
using Studio.Shared.Tenancy;

namespace Studio.Application.Features.Tenants.Commands.UpdateTenant;

public class UpdateTenantCommandHandler(IStudioUnitOfWork uow, ICurrentTenantService currentTenant, ITenantDirectory directory)
    : IRequestHandler<UpdateTenantCommand, Result<int>>
{
    public async Task<Result<int>> Handle(UpdateTenantCommand request, CancellationToken cancellationToken)
    {
        var host = OriginHost.Normalize(request.DomainName);
        if (host == null)
            return Result<int>.Invalid("دامنه وارد شده معتبر نیست");

        string apiKey = null, previousDomain = null, previousWebsite = null;

        var result = await uow.ExecuteInTransactionAsync(async ct =>
        {
            // Same lock as creation, so the duplicate-domain check cannot race a new tenant.
            await uow.AcquireExclusiveLockAsync("tenant-create", ct);

            var tenant = await uow.Tenants.FirstOrDefaultAsync(x => x.Id == request.Id, ct);
            if (tenant is null)
                return Result<int>.NotFound("مشتری یافت نشد");

            // The panel is being used through this tenant's domain: changing it or switching it off would lock us out.
            if (tenant.Id == currentTenant.CurrentTenant?.TenantId
                && (!request.IsActive || OriginHost.Normalize(tenant.DomainName) != host))
                return Result<int>.Invalid("دامنه و وضعیت مجموعه‌ای که از طریق آن وارد شده‌اید قابل تغییر نیست");

            var otherDomains = await uow.Tenants.Where(x => x.Id != request.Id).Select(x => x.DomainName).ToListAsync(ct);
            if (otherDomains.Any(d => OriginHost.Normalize(d) == host))
                return Result<int>.Conflict("این دامنه قبلاً برای مستأجر دیگری ثبت شده است");

            // Website address and domain are checked only when they change: a legacy duplicate must not lock the other fields.
            var all = (await uow.Tenants.Select(x => new { x.Id, x.DomainName, x.WebsiteUrl }).ToListAsync(ct))
                .Select(x => new TenantAddressRules.Row(x.Id, x.DomainName, x.WebsiteUrl)).ToList();
            var newWebsite = request.WebsiteUrl?.Trim() ?? "";
            if (newWebsite != (tenant.WebsiteUrl?.Trim() ?? ""))
            {
                var refused = TenantAddressRules.CheckWebsite(newWebsite, tenant.Id, all, request.DomainName);
                if (refused is not null)
                    return refused.Failed<int>();
            }
            if (OriginHost.Normalize(tenant.DomainName) != host)
            {
                var refused = TenantAddressRules.CheckDomain(request.DomainName, all);
                if (refused is not null)
                    return refused.Failed<int>();
            }

            apiKey = tenant.ApiKey;
            previousWebsite = tenant.WebsiteUrl;
            previousDomain = tenant.DomainName;

            tenant.FullName = request.FullName.Trim();
            tenant.Mobile = request.Mobile.Trim();
            tenant.DomainName = request.DomainName.Trim();
            tenant.BusinessName = request.BusinessName.Trim();
            tenant.WebsiteUrl = request.WebsiteUrl?.Trim() ?? "";
            tenant.Tel = request.Tel;
            tenant.Address = request.Address;
            tenant.PostalCode = request.PostalCode;
            tenant.State = request.State;
            tenant.City = request.City;
            tenant.Active = request.IsActive;

            var saved = await uow.SaveChangesAsync(ct);
            return saved.Success
                ? Result<int>.Ok(tenant.Id)
                : saved.Failed<int>();
        }, cancellationToken);

        // After the commit: tenant resolution and CORS must see the new domain / active state at once.
        if (result.Success)
            directory.Evict(apiKey, new[] { previousDomain, request.DomainName, previousWebsite, request.WebsiteUrl }
                .Where(x => !WebsiteHost.IsNone(x)).ToArray());

        return result;
    }
}
