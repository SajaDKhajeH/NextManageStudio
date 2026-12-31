using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Tenants.SeedData;
using Studio.Application.Features.Tenants;
using Studio.Domain.Entities;
using Studio.Shared.Tenancy;

namespace Studio.Application.Features.Tenants.Commands.CreateTenant;

/// <summary>
/// Creates a tenant and its seed data atomically (APP-004): tenant row, first Admin, settings, items, templates and
/// statuses commit together or not at all — a failed seed can no longer leave an empty, active tenant whose domain
/// cannot be reused. Creation is serialized with an application lock, and domains are compared in canonical host form
/// (case, scheme, <c>www.</c>, path ignored), backed by a unique index on <c>DomainName</c>.
/// </summary>
public class CreateTenantCommandHandler(IStudioUnitOfWork uow, IPasswordHasher passwordHasher, ITenantDirectory directory = null)
    : IRequestHandler<CreateTenantCommand, Result<CreateTenantResultDto>>
{
    public async Task<Result<CreateTenantResultDto>> Handle(CreateTenantCommand request, CancellationToken cancellationToken)
    {
        var host = OriginHost.Normalize(request.DomainName);
        if (host == null)
            return Result<CreateTenantResultDto>.Invalid("دامنه وارد شده معتبر نیست");

        TenantCreatedSeedData seed = null;
        Tenant tenant = null;

        var result = await uow.ExecuteInTransactionAsync(async ct =>
        {
            // One tenant creation at a time: the duplicate check below is then race-free.
            await uow.AcquireExclusiveLockAsync("tenant-create", ct);

            var all = (await uow.Tenants.Select(x => new { x.Id, x.DomainName, x.BookingUrl }).ToListAsync(ct))
                .Select(x => new TenantAddressRules.Row(x.Id, x.DomainName, x.BookingUrl)).ToList();
            if (all.Any(r => OriginHost.Normalize(r.DomainName) == host))
                return Result<CreateTenantResultDto>.Conflict("این دامنه قبلاً برای مستأجر دیگری ثبت شده است");
            var refused = TenantAddressRules.CheckDomain(request.DomainName, all) ?? TenantAddressRules.CheckWebsite(request.WebsiteUrl)
                ?? TenantAddressRules.CheckBooking(request.BookingUrl, 0, all, request.DomainName);
            if (refused is not null)
                return refused.Failed<CreateTenantResultDto>();

            tenant = new Tenant
            {
                Active = true,
                // Cryptographically random, unguessable key (was derived from the domain name).
                ApiKey = Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32)),
                BusinessName = request.BusinessName,
                CreationTime = DateTime.Now,
                // Stored as entered (trimmed): an explicit scheme (e.g. http://localhost:57706) is meaningful to lookups.
                DomainName = request.DomainName.Trim(),
                FullName = request.FullName,
                Mobile = request.Mobile,
                WebsiteUrl = request.WebsiteUrl?.Trim() ?? "",
                BookingUrl = request.BookingUrl?.Trim() ?? "",
                Tel = request.Tel,
                Address = request.Address,
                PostalCode = request.PostalCode,
                State = request.State,
                City = request.City,
                BirthDate = TenantBirthDate.Parse(request.BirthDate)
            };
            uow.Tenants.Add(tenant);
            var saved = await uow.SaveChangesAsync(ct);
            if (!saved.Success)
                return saved.Failed<CreateTenantResultDto>();

            // Seed data belongs to the new tenant: scope the unit of work to it (enforced by the tenant integrity interceptor).
            uow.UseTenant(tenant.Id);
            seed = new TenantCreatedSeedData(uow, passwordHasher, tenant.Id, request.IsToman);
            var seeded = await seed.InsertAllAsync(ct);
            return seeded.Success
                ? Result<CreateTenantResultDto>.Ok(new CreateTenantResultDto(tenant.Id, TenantCreatedSeedData.AdminUserName, seed.AdminPassword))
                : seeded.Failed<CreateTenantResultDto>();
        }, cancellationToken);

        // The booking lookup is cached whole: a new studio's booking website must be found at once.
        if (result.Success)
            directory?.Evict(tenant.ApiKey, new[] { request.DomainName, request.WebsiteUrl, request.BookingUrl }.Where(x => !WebsiteHost.IsNone(x)).ToArray());

        // The first Admin's one-time password is shown once to the SystemAdmin who created the tenant; never stored in clear.
        return result;
    }
}
