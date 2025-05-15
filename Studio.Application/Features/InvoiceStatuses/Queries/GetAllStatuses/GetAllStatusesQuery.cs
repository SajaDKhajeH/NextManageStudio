using Studio.Application.Dtos;

namespace Studio.Application.Features.InvoiceStatuses.Queries.GetAllStatuses;

public record GetAllStatusesQuery : IRequest<List<ItemComboBoxDto<int>>>;
