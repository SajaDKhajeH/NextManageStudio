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
    public async Task<ActionResult<List<TemplateDto>>> GetAll([FromQuery] GetAllTemplatesQuery query)
        => await Mediator.Send(query);
    [HttpGet]
    public async Task<ActionResult<Result<GetTemplateDto>>> Get([FromQuery] GetTemplateQuery query)
        => await Mediator.Send(query);
    [HttpGet]
    public async Task<ActionResult<PaginatedResultDto<GetTemplatesDto>>> GetTemplates([FromQuery] GetTemplatesQuery query)
        => await Mediator.Send(query);
    [HttpPut]
    public async Task<ActionResult<Result<int>>> Update([FromQuery] UpdateTemplateCommand command)
        => await Mediator.Send(command);
}
