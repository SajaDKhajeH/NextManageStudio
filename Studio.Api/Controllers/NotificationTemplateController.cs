using Microsoft.AspNetCore.Mvc;
using Studio.Application.Common;
using Studio.Application.Features.NotificationTemplates.Commands.UpdateTemplate;
using Studio.Application.Features.NotificationTemplates.Queries.GetAllTemplates;
using Studio.Application.Features.NotificationTemplates.Queries.GetTemplate;
using Studio.Application.Features.NotificationTemplates.Queries.GetTemplates;
using Studio.Shared.Dtos;

namespace Studio.Api.Controllers;

public class NotificationTemplateController : BaseController
{
    [HttpGet]
    public async Task<ActionResult<List<TemplateDto>>> GetAll([FromQuery] GetAllTemplatesQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);
    [HttpGet]
    public async Task<ActionResult<Result<GetTemplateDto>>> Get([FromQuery] GetTemplateQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);
    [HttpGet]
    public async Task<ActionResult<PaginatedResultDto<GetTemplatesDto>>> GetTemplates([FromQuery] GetTemplatesQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);
    [HttpPut]
    public async Task<ActionResult<Result<Guid>>> Update([FromBody] UpdateTemplateCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);
}
