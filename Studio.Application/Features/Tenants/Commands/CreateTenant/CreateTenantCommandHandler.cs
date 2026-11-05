using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Tenants.SeedData;
using Studio.Domain.Entities;

namespace Studio.Application.Features.Tenants.Commands.CreateTenant;

public class CreateTenantCommandHandler(IStudioUnitOfWork uow, IPasswordHasher passwordHasher) : IRequestHandler<CreateTenantCommand, Result<int>>
{
    public async Task<Result<int>> Handle(CreateTenantCommand request, CancellationToken cancellationToken)
    {
        if (await uow.Tenants.AnyAsync(x => x.DomainName == request.DomainName, cancellationToken))
        {
            return Result<int>.Failed("Duplicate DomainName");
        }
     
        var tenant = new Tenant
        {
            Active = true,
            // Cryptographically random, unguessable key (was derived from the domain name).
            ApiKey = Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32)),
            BusinessName = request.BusinessName,
            CreationTime = DateTime.Now,
            DomainName = request.DomainName,
            FullName = request.FullName,
            Mobile = request.Mobile,
            WebsiteUrl = request.WebsiteUrl
        };
        uow.Tenants.Add(tenant);
        var result = await uow.SaveChangesAsync(cancellationToken);

        if (!result.Success)
            return result.Failed<int>();

        // Seed data belongs to the new tenant: scope the unit of work to it (enforced by the tenant integrity interceptor).
        uow.UseTenant(tenant.Id);
        var seed = new TenantCreatedSeedData(uow, passwordHasher, tenant.Id);
        await seed.InsertAllAsync(cancellationToken);

        return Result<int>.Ok(tenant.Id);
    }
}
