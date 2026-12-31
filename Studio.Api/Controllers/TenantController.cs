using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Studio.Api.Authorization;
using Studio.Api.Constants.Authentication;
using Studio.Application.Common;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Authentication.Impersonation;
using Studio.Application.Features.ProjectPhotos;
using Studio.Application.Features.TenantFeatures;
using Studio.Application.Features.Tenants.Commands.CreateTenant;
using Studio.Application.Features.Tenants.Commands.ResetTenantUserTwoFactor;
using Studio.Application.Features.Tenants.Commands.SetTenantUserPassword;
using Studio.Application.Features.Tenants.Commands.UpdateTenant;
using Studio.Application.Features.Tenants.MoneyUnit;
using Studio.Application.Features.Tenants.Queries.GetLegacyPasswords;
using Studio.Application.Features.Tenants.Queries.GetTenant;
using Studio.Application.Features.Tenants.Queries.GetTenantInfoForReport;
using Studio.Application.Features.Tenants.Queries.GetTenantUsers;
using Studio.Application.Features.Tenants.Queries.GetTenants;
using Studio.Domain.Repositories;
using Studio.Shared.Constants;
using Studio.Shared.Dtos;

namespace Studio.Api.Controllers;

public class TenantController(
    IExportService exportService,
    ICurrentTenantService tenantService,
    IStudioUnitOfWork uow,
    ISettingRepo settingRepo
    ) : BaseController
{
    private string PlatformUserName
        => User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? User.FindFirst(JwtRegisteredClaimNames.NameId)?.Value;

    [HttpPost]
    [Authorize(Policy = StudioPolicies.PlatformAdmin)]
    public async Task<ActionResult<Result<CreateTenantResultDto>>> Create(CreateTenantCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);


    [HttpGet]
    [Authorize(Policy = StudioPolicies.PlatformAdmin)]
    public async Task<ActionResult<PaginatedResultDto<TenantDto>>> GetTenants([FromQuery] GetTenantsQuery query, CancellationToken ct)
    => await Mediator.Send(query, ct);


    [HttpGet]
    [Authorize(Policy = StudioPolicies.PlatformAdmin)]
    public async Task<ActionResult<Result<TenantDetailsDto>>> GetById([FromQuery] int id, CancellationToken ct)
        => await Mediator.Send(new GetTenantQuery(id), ct);


    [HttpPut]
    [Authorize(Policy = StudioPolicies.PlatformAdmin)]
    public async Task<ActionResult<Result<int>>> Update(UpdateTenantCommand command, CancellationToken ct)
        => await Mediator.Send(command with { AdminUserName = PlatformUserName }, ct);


    /// <summary>What converting the recorded amounts of a studio to the given unit would change; changes nothing.</summary>
    [HttpGet]
    [Authorize(Policy = StudioPolicies.PlatformAdmin)]
    public async Task<ActionResult<Result<MoneyConversionDto>>> GetMoneyConversion([FromQuery] int tenantId, [FromQuery] bool isToman, CancellationToken ct)
        => await Mediator.Send(new GetMoneyConversionQuery(tenantId, isToman), ct);


    [HttpPost]
    [Authorize(Policy = StudioPolicies.PlatformAdmin)]
    public async Task<ActionResult<Result<MoneyConversionDto>>> ConvertMoney(ConvertMoneyCommand command, CancellationToken ct)
        => await Mediator.Send(command with { AdminUserName = PlatformUserName }, ct);


    [HttpGet]
    [Authorize(Policy = StudioPolicies.PlatformAdmin)]
    public async Task<ActionResult<Result<List<TenantUserDto>>>> GetUsers([FromQuery] int tenantId, CancellationToken ct)
        => await Mediator.Send(new GetTenantUsersQuery(tenantId), ct);


    [HttpPost]
    [Authorize(Policy = StudioPolicies.PlatformAdmin)]
    public async Task<ActionResult<Result>> SetUserPassword(SetTenantUserPasswordCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);


    /// <summary>A link that signs the caller in, on the studio's domain, as one of its staff.</summary>
    [HttpPost]
    [Authorize(Policy = StudioPolicies.PlatformAdmin)]
    public async Task<ActionResult<Result<ImpersonationLinkDto>>> StartImpersonation(StartImpersonationCommand command, CancellationToken ct)
        => await Mediator.Send(command with
        {
            // Who is asking comes from the token, never from the body.
            PlatformUserName = PlatformUserName,
            PlatformMfa = User.HasClaim(c => c.Type == StudioClaimTypes.PlatformMfa)
        }, ct);


    [HttpGet]
    [Authorize(Policy = StudioPolicies.PlatformAdmin)]
    public async Task<ActionResult<Result<List<LegacyPasswordsDto>>>> GetLegacyPasswords(CancellationToken ct)
        => await Mediator.Send(new GetLegacyPasswordsQuery(), ct);


    [HttpPost]
    [Authorize(Policy = StudioPolicies.PlatformAdmin)]
    public async Task<ActionResult<Result>> ResetUserTwoFactor(ResetTenantUserTwoFactorCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);


    [HttpGet]
    [Authorize(Policy = StudioPolicies.PlatformAdmin)]
    public async Task<ActionResult<Result<List<TenantFeatureDto>>>> GetFeatures([FromQuery] int tenantId, CancellationToken ct)
        => await Mediator.Send(new GetTenantFeaturesQuery(tenantId), ct);


    [HttpPost]
    [Authorize(Policy = StudioPolicies.PlatformAdmin)]
    public async Task<ActionResult<Result>> SetFeature(SetTenantFeatureCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);


    /// <summary>The FTP host and limits of a studio's project photos; the password is write-only.</summary>
    [HttpGet]
    [Authorize(Policy = StudioPolicies.PlatformAdmin)]
    public async Task<ActionResult<Result<TenantStorageDto>>> GetStorage([FromQuery] int tenantId, CancellationToken ct)
        => await Mediator.Send(new GetTenantStorageQuery(tenantId), ct);


    [HttpPost]
    [Authorize(Policy = StudioPolicies.PlatformAdmin)]
    public async Task<ActionResult<Result>> SaveStorage(SaveTenantStorageCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);


    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<Result<GetTenantInfoForReportDto>>> GetTenantInfoForReport(CancellationToken ct)
       => await Mediator.Send(new GetTenantInfoForReportQuery(), ct);

    [HttpGet]
    [Authorize]
    public async Task<ActionResult<List<string>>> GetProjectTabs(CancellationToken ct)
    {
        var tenantId = tenantService.CurrentTenant.TenantId;
        var res = await settingRepo.GetUiConfigAsync(tenantId, ct);
        return res.ProjectTabs;
    }

    [HttpGet]
    [Authorize(Roles = AuthRolesConstants.Admin)]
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
            $"Backup_{DateTime.Now:yyyyMMdd}.xlsx");
    }
}
