using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Studio.Api.Constants.Authentication;
using Studio.Application.Common;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Tenants.Commands.CreateTenant;
using Studio.Application.Features.Tenants.Queries.GetTenantInfoForReport;
using Studio.Domain.Repositories;

namespace Studio.Api.Controllers;

public class TenantController(
    IExportService exportService,
    ICurrentTenantService tenantService,
    IStudioUnitOfWork uow,
    ISettingRepo settingRepo
    ) : BaseController
{

    [HttpPost]
    public async Task<ActionResult<Result<int>>> Create(CreateTenantCommand command, CancellationToken ct)
    => await Mediator.Send(command, ct);


    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<Result<GetTenantInfoForReportDto>>> GetTenantInfoForReport(CancellationToken ct)
       => await Mediator.Send(new GetTenantInfoForReportQuery(), ct);


    [HttpGet]
    [Authorize(Roles = AuthRolesConstants.CoreStaffs)]
    public async Task<ActionResult> ExportData(CancellationToken ct)
    {
        var tenantId = tenantService.CurrentTenant.TenantId;
        var tenant = await uow.Tenants
           .Where(t => t.Id == tenantId)
           .SingleAsync(ct);

        if (tenant.LastExportDate.HasValue && tenant.LastExportDate.Value.Date == DateTime.Now.Date)
        {
            return BadRequest("شما امروز یکبار خروجی گرفته‌اید و امکان تکرار وجود ندارد.");
        }

        var data = await exportService.ExportTenantDataAsync(tenantId, ct);

        tenant.LastExportDate = DateTime.Now;
        var result = await uow.SaveChangesAsync(ct);
        if (result.IsFailure)
        {
            return BadRequest(result.Message);
        }

        return File(data,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"Backup_{DateTime.UtcNow:yyyyMMdd}.xlsx");
    }
}
