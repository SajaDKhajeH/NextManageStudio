using Studio.Application.Common.Interfaces;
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

        string apiKey = null, previousDomain = null;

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

            apiKey = tenant.ApiKey;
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
            directory.Evict(apiKey, previousDomain, request.DomainName);

        return result;
    }
}
