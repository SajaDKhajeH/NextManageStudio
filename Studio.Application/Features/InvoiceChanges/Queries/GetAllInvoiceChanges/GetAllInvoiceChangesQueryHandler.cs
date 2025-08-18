using Studio.Application.Common.Interfaces;
using Studio.Application.Dtos;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.InvoiceChanges.Queries.GetAllInvoiceChanges;

public class GetAllInvoiceChangesQueryHandler(
    IStudioUnitOfWork uow,
    ICurrentTenantService tenantService) : IRequestHandler<GetAllInvoiceChangesQuery, List<ItemComboBoxDto>>
{
    public async Task<List<ItemComboBoxDto>> Handle(GetAllInvoiceChangesQuery request, CancellationToken cancellationToken)
    {
        var invoiceExists = await uow.Invoices.Where
            (x =>
                x.Id == request.InvoiceId &&
                x.TenantId == tenantService.CurrentTenant.TenantId
            ).AnyAsync(cancellationToken);
        if (!invoiceExists)
        {
            return new List<ItemComboBoxDto>();
        }
        var changes = await uow.InvoiceChanges
        .Where(x => x.InvoiceId == request.InvoiceId)
        .Select(x => new
        {
            x.CreationTime,
            x.ChangeText
        }).ToListAsync(cancellationToken);

        return changes
            .Select(x => new ItemComboBoxDto
            {
                Title = $"{x.ChangeText} تاریخ: {x.CreationTime.Date.ToShamsi()} ساعت {x.CreationTime.TimeOfDay.ToTime()}"
            }).ToList();
    }
}
