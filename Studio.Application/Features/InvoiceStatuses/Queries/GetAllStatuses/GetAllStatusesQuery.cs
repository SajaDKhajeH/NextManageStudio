namespace Studio.Application.Features.InvoiceStatuses.Queries.GetAllStatuses;

public record GetAllStatusesQuery : IRequest<List<InvoiceStatusDto>>;
