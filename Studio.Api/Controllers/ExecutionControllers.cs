using Microsoft.AspNetCore.Mvc;
using Studio.Application.Common;
using Studio.Application.Features.Execution;

namespace Studio.Api.Controllers;

/// <summary>Execution responsibility catalog. A role here is work someone does, never an access right.</summary>
[Authorize(Policy = StudioPolicies.Admin)]
public class ExecutionRoleController : BaseController
{
    [HttpGet]
    public async Task<ActionResult<Result<ExecutionRoleListDto>>> GetAll([FromQuery] GetExecutionRolesQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);

    [HttpPost]
    public async Task<ActionResult<Result<ExecutionRoleSavedDto>>> Save(SaveExecutionRoleCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpGet]
    public async Task<ActionResult<Result<PersonnelEligibilityDto>>> PersonnelEligibility([FromQuery] long userId, CancellationToken ct)
        => await Mediator.Send(new GetPersonnelEligibilityQuery(userId), ct);

    [HttpPut]
    public async Task<ActionResult<Result<VersionDto>>> PersonnelEligibility(SavePersonnelEligibilityCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpGet]
    public async Task<ActionResult<Result<StatusMappingsDto>>> StatusMappings([FromQuery] long statusId, CancellationToken ct)
        => await Mediator.Send(new GetStatusMappingsQuery(statusId), ct);

    [HttpPut]
    public async Task<ActionResult<Result<VersionDto>>> StatusMappings(SaveStatusMappingsCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);
}

/// <summary>Performance report. Admin, or a staff role granted the page — checked in the handlers.</summary>
public class ExecutionPerformanceController : BaseController
{
    [HttpGet]
    public async Task<ActionResult<Result<PerformanceGridDto>>> Grid([FromQuery] GetPerformanceGridQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);

    [HttpGet]
    public async Task<ActionResult<Result<PerformanceDetailDto>>> Detail([FromQuery] string id, CancellationToken ct)
        => await Mediator.Send(new GetPerformanceDetailQuery(id), ct);

    [HttpPost]
    public async Task<ActionResult<Result>> Correct(CorrectActivityCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpPost]
    public async Task<IActionResult> Export(ExportPerformanceQuery query, CancellationToken ct)
    {
        var result = await Mediator.Send(query, ct);
        return result.Success
            ? File(result.Data, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "Mahya-PersonnelPerformance.xlsx")
            : Ok(new Result(false, result.Message) { ErrorType = result.ErrorType });
    }
}

[Authorize(Policy = StudioPolicies.Admin)]
public class CommissionRuleController : BaseController
{
    [HttpGet]
    public ActionResult<Result<CommissionWorkspaceDto>> GetAll() => Result<CommissionWorkspaceDto>.Ok(CommissionWorkspaceDto.Closed());

    [HttpPost]
    public ActionResult<Result> SaveDraft() => Result.Forbidden(CommissionPhase.NotReadyMessage);

    [HttpPost]
    public ActionResult<Result> Publish() => Result.Forbidden(CommissionPhase.NotReadyMessage);
}

[Authorize(Policy = StudioPolicies.Admin)]
public class CommissionController : BaseController
{
    [HttpGet]
    public ActionResult<Result<CommissionWorkspaceDto>> CalculationContext() => Result<CommissionWorkspaceDto>.Ok(CommissionWorkspaceDto.Closed());

    [HttpGet]
    public ActionResult<Result<CommissionWorkspaceDto>> Payables() => Result<CommissionWorkspaceDto>.Ok(CommissionWorkspaceDto.Closed());

    [HttpGet]
    public ActionResult<Result<CommissionWorkspaceDto>> Settlements() => Result<CommissionWorkspaceDto>.Ok(CommissionWorkspaceDto.Closed());

    [HttpPost]
    public ActionResult<Result> Preview() => Result.Forbidden(CommissionPhase.NotReadyMessage);

    [HttpPost]
    public ActionResult<Result> Approve() => Result.Forbidden(CommissionPhase.NotReadyMessage);

    [HttpPost]
    public ActionResult<Result> Settle() => Result.Forbidden(CommissionPhase.NotReadyMessage);
}
