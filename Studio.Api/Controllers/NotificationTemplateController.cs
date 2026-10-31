using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Studio.Api.Constants.Authentication;
using Studio.Application.Common;
using Studio.Application.Constants;
using Studio.Application.Dtos;
using Studio.Application.Features.NotificationTemplates.Commands.UpdateTemplate;
using Studio.Application.Features.NotificationTemplates.Commands.UpdateTemplateText;
using Studio.Application.Features.NotificationTemplates.Commands.UpsertProjectTypeTemplate;
using Studio.Application.Features.NotificationTemplates.Queries.GetAllTemplates;
using Studio.Application.Features.NotificationTemplates.Queries.GetProjectTypeTemplates;
using Studio.Application.Features.NotificationTemplates.Queries.GetTemplate;
using Studio.Application.Features.NotificationTemplates.Queries.GetTemplates;
using Studio.Domain.Enums;
using Studio.Shared.Dtos;

namespace Studio.Api.Controllers;

[Authorize(Roles = AuthRolesConstants.CoreStaffs)]
public class NotificationTemplateController : BaseController
{
    [HttpGet]
    public async Task<ActionResult<Result<GetTemplateDto>>> Get([FromQuery] GetTemplateQuery query,
        CancellationToken ct)
        => await Mediator.Send(query, ct);

    [HttpGet]
    public async Task<ActionResult<PaginatedResultDto<GetTemplatesDto>>> GetTemplates(
        [FromQuery] GetTemplatesQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);

    [HttpPut]
    public async Task<ActionResult<Result<long>>> Update([FromBody] UpdateTemplateCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpPatch]
    public async Task<ActionResult<Result>> UpdateText([FromBody] UpdateTemplateTextCommand command,
        CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpGet]
    public async Task<ActionResult<Result<GetTemplateDto>>> GetPaymentLinkTemp([FromQuery] GetTemplateQuery query,
        CancellationToken ct)
    {
        query.TemplateKey = NotificationTemplateKeys.PayUrlKey;
        return await Mediator.Send(query, ct);
    }

    [HttpGet]
    public async Task<ActionResult<List<ItemComboBoxDto>>> GetAllForNotificationSchedule(
        [FromQuery] GetAllTemplatesQuery query, CancellationToken ct)
    {
        query = new GetAllTemplatesQuery(Keys: NotificationScheduleConstants.TemplateKeys);
        return await Mediator.Send(query, ct);
    }

    /// <summary>
    /// قالب‌های قابل شخصی‌سازی برای یک نوع پروژه (قالب سراسری + قالب اختصاصی اگر ساخته شده باشد)
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<Result<List<ProjectTypeTemplateDto>>>> GetProjectTypeTemplates(
        [FromQuery] GetProjectTypeTemplatesQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);

    /// <summary>
    /// ذخیره قالب اختصاصی یک نوع پروژه؛ اگر Active نباشد قالب سراسری استفاده می شود
    /// </summary>
    [HttpPut]
    public async Task<ActionResult<Result<long>>> UpsertProjectTypeTemplate(
        [FromBody] UpsertProjectTypeTemplateCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);
}