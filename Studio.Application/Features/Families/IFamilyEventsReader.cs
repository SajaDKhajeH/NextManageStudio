using Studio.Application.Features.Families.Queries.GetFamilyEvents;

namespace Studio.Application.Features.Families;

public interface IFamilyEventsReader
{
    Task<List<GetFamilyEventsDto>> GetUpcomingEventsAsync(
        int tenantId,
        DateTime fromDate,
        DateTime toDate,
        CancellationToken cancellationToken = default);
}
