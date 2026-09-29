using Studio.Domain.Enums;

namespace Studio.Application.Features.Dashboard.Queries.GetHallsByLocation;

public class HallDto
{
    public long Id { get; set; }
    public string Title { get; set; }
    public string Color { get; set; }
    public int Priority { get; set; }
    public long? DefaultProjectTypeId { get; set; }
    public string DefaultProjectTypeTitle { get; set; }
}

public record GetHallsByLocationQuery(long LocationId) : IRequest<List<HallDto>>;

public class GetHallsByLocationQueryHandler(IStudioUnitOfWork uow)
    : IRequestHandler<GetHallsByLocationQuery, List<HallDto>>
{
    public async Task<List<HallDto>> Handle(GetHallsByLocationQuery request, CancellationToken ct)
    {
        var hallCategory = (short)Categories.Hall;

        return await uow.Items
            .Where(x => x.Active && x.CategoryId == hallCategory && x.ParentId == request.LocationId)
            .OrderBy(x => x.Priority)
            .ThenByDescending(x => x.CreationTime)
            .Select(x => new HallDto
            {
                Id = x.Id,
                Title = x.Title,
                Color = x.Color,
                Priority = x.Priority,
                DefaultProjectTypeId = x.DefaultProjectTypeId,
                DefaultProjectTypeTitle = x.DefaultProjectType != null ? x.DefaultProjectType.Title : null
            }).ToListAsync(ct);
    }
}
