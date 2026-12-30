using Microsoft.AspNetCore.Mvc;
using Studio.Api.Filter;
using Studio.Api.Constants.Authentication;
using Studio.Application.Common;
using Studio.Application.Constants;
using Studio.Application.Dtos;
using Studio.Application.Features.NotificationTemplates.Commands.SaveProjectTypeTemplates;
using Studio.Application.Features.NotificationTemplates.Commands.UpdateTemplate;
using Studio.Application.Features.NotificationTemplates.Commands.UpdateTemplateText;
using Studio.Application.Features.NotificationTemplates.Queries.GetAllTemplates;
using Studio.Application.Features.NotificationTemplates.Queries.GetProjectTypeTemplates;
using Studio.Application.Features.NotificationTemplates.Queries.GetTemplate;
using Studio.Application.Features.NotificationTemplates.Queries.GetTemplates;
using Studio.Application.Features.ProjectWorker.StepSms;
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
    [RequirePage(Pages.BasicData)]
    public async Task<ActionResult<Result<long>>> Update([FromBody] UpdateTemplateCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpPatch]
    [RequirePage(Pages.BasicData)]
    public async Task<ActionResult<Result>> UpdateText([FromBody] UpdateTemplateTextCommand command,
        CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpGet]
    public async Task<ActionResult<List<ItemComboBoxDto>>> GetAllForNotificationSchedule(
        [FromQuery] GetAllTemplatesQuery query, CancellationToken ct)
    {
        query = new GetAllTemplatesQuery(Keys: NotificationScheduleConstants.TemplateKeys);
        return await Mediator.Send(query, ct);
    }

    /// <summary>The customer SMS of one preparation step (photo, film, album).</summary>
    [HttpGet]
    public async Task<ActionResult<Result<StepSmsDto>>> GetStepSms([FromQuery] GetStepSmsQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);

    [HttpPut]
    [RequirePage(Pages.BasicData)]
    public async Task<ActionResult<Result>> SaveStepSms([FromBody] SaveStepSmsCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    /// <summary>
    /// پیامک‌های نوبت‌دهی یک نوع پروژه با مقادیر مؤثر (تنظیم اختصاصی نوع پروژه یا قالب سراسری)
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<Result<ProjectTypeTemplatesDto>>> GetProjectTypeTemplates(
        [FromQuery] GetProjectTypeTemplatesQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);

    /// <summary>
    /// ذخیره یکجای تنظیمات پیامک‌های نوبت‌دهی یک نوع پروژه (متن، گیرندگان، فعال/غیرفعال)
    /// </summary>
    [HttpPut]
    [RequirePage(Pages.BasicData)]
    public async Task<ActionResult<Result>> SaveProjectTypeTemplates(
        [FromBody] SaveProjectTypeTemplatesCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);
}