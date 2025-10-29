using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Studio.Application.Common;
using Studio.Application.Features.Tenants.Commands.CreateTenant;
using Studio.Application.Features.Tenants.Queries.GetTenantInfoForReport;

namespace Studio.Api.Controllers;

public class TenantController : BaseController
{
    [HttpPost]
    public async Task<ActionResult<Result<int>>> Create(CreateTenantCommand command, CancellationToken ct)
    => await Mediator.Send(command, ct);


    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<Result<GetTenantInfoForReportDto>>> GetTenantInfoForReport(CancellationToken ct)
       => await Mediator.Send(new GetTenantInfoForReportQuery(), ct);
}
