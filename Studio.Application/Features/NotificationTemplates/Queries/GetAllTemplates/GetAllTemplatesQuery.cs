using Studio.Application.Dtos;

namespace Studio.Application.Features.NotificationTemplates.Queries.GetAllTemplates;

public sealed record GetAllTemplatesQuery(string[] Keys) : IRequest<List<ItemComboBoxDto>>;
