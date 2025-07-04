using Studio.Application.Features.Tenants.SeedData;
using Studio.Domain.Entities;

namespace Studio.Application.Features.Tenants.Commands.CreateTenant;

public class CreateTenantCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<CreateTenantCommand, Result<int>>
{
    public async Task<Result<int>> Handle(CreateTenantCommand request, CancellationToken cancellationToken)
    {
        if (uow.Tenants.Any(x => x.DomainName == request.DomainName))
        {
            return Result<int>.Failed("Duplicate DomainName");
        }
     
        var tenant = new Tenant
        {
            Active = true,
            ApiKey = $"{Guid.NewGuid()}_{request.DomainName}_{Guid.NewGuid()}",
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

        var seed = new TenantCreatedSeedData(uow, tenant.Id);
        await seed.InsertAllAsync(cancellationToken);

        return Result<int>.Ok(tenant.Id);
    }
}
