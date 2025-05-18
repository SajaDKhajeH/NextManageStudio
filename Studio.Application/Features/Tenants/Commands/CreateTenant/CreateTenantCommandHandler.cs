using Studio.Application.Features.Tenants.EventHandlers;
using Studio.Domain.Entities;
using Studio.Domain.Events;

namespace Studio.Application.Features.Tenants.Commands.CreateTenant;

public class CreateTenantCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<CreateTenantCommand, Result<int>>
{
    public async Task<Result<int>> Handle(CreateTenantCommand request, CancellationToken cancellationToken)
    {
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

        tenant.AddDomainEvent(new TenantCreatedEvent(tenant.Id, tenant.BusinessName));
        var tenantEvents = tenant.DomainEvents
            .Select(e => new TenantCreatedEventHandler(uow, (TenantCreatedEvent)e))
            .ToList();
        foreach (var domainEvent in tenantEvents)
        {
            await domainEvent.Raise(cancellationToken);
        }
        tenant.ClearDomainEvents();

        return Result<int>.Ok(tenant.Id);
    }
}
