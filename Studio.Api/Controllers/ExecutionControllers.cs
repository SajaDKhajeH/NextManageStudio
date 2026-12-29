using Microsoft.AspNetCore.Mvc;
using Studio.Application.Common;
using Studio.Application.Features.Execution;

namespace Studio.Api.Controllers;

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
    public async Task<IActionResult> Export(ExportPerformanceQuery query, CancellationToken ct)
    {
        var result = await Mediator.Send(query, ct);
        return result.Success
            ? File(result.Data, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "Mahya-PersonnelPerformance.xlsx")
            : Ok(new Result(false, result.Message) { ErrorType = result.ErrorType });
    }
}
