using Microsoft.AspNetCore.Mvc;
using Studio.Api.Dto;
using Studio.Application.Common;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Loyalty.Queries.GetLoyaltyClubEnabled;
using Studio.Application.Features.Products.Queries.GetSetting;
using Studio.Application.Features.Settings.Commands.SetSetting;
using Studio.Application.Features.Settings.Queries.GetWorkingHours;
using Studio.Application.Features.Settings.StudioSettings;
using Studio.Application.Features.TenantFeatures;
using Studio.Application.Features.Tenants.MoneyUnit;
using Studio.Shared.Constants;

namespace Studio.Api.Controllers;

public class SettingController(ICurrentTenantService tenantService) : BaseController
{
    [HttpGet]
    [Authorize(Policy = StudioPolicies.StaffOrCustomer)]
    public async Task<ActionResult<bool>> IsToman(CancellationToken ct)
    {
        var isToman = await Mediator.Send(new GetSettingQuery(SettingKeys.IsToman), ct);
        return isToman == "1";
    }

    /// <summary>The unit with a version, so a browser can tell that what it kept with amounts is out of date.</summary>
    [HttpGet]
    [Authorize]
    public async Task<ActionResult<MoneyUnitDto>> MoneyUnit(CancellationToken ct)
        => await Mediator.Send(new GetMoneyUnitQuery(), ct);

    [HttpGet]
    [Authorize]
    public async Task<ActionResult<decimal>> DefaultDepositAmount(CancellationToken ct)
    {
        var defaultDepositAmount = await Mediator.Send(new GetSettingQuery(SettingKeys.DefaultDepositAmount), ct) ?? "0";
        return decimal.Parse(defaultDepositAmount);
    }
    [HttpGet]
    [Authorize]
    public async Task<ActionResult<string>> CustomerFastRegisterPriority(CancellationToken ct)
    {
        return await Mediator.Send(new GetSettingQuery(SettingKeys.CustomerFastRegisterPriority), ct);
    }

    /// <summary>Optional modules the platform made available to the tenant; any staff role (drives the menu).</summary>
    [HttpGet]
    [Authorize]
    public async Task<ActionResult<List<string>>> Features(CancellationToken ct)
        => await Mediator.Send(new GetEnabledTenantFeaturesQuery(), ct);

    /// <summary>Loyalty club on/off for the tenant; any staff role (drives the menu and the family form).</summary>
    [HttpGet]
    [Authorize]
    public async Task<ActionResult<bool>> LoyaltyClubEnabled(CancellationToken ct)
        => await Mediator.Send(new GetLoyaltyClubEnabledQuery(), ct);

    /// <summary>Tax percent invoices apply — 0 when tax is switched off on Settings.aspx.</summary>
    [HttpGet]
    [Authorize]
    public async Task<ActionResult<byte>> TaxPercent(CancellationToken ct)
        => await Mediator.Send(new GetEffectiveTaxPercentQuery(), ct);

    /// <summary>Settings.aspx: read the studio settings (with version for the next save).</summary>
    [HttpGet]
    [Authorize(Policy = StudioPolicies.Admin)]
    public async Task<ActionResult<Result<StudioSettingsEnvelope>>> StudioSettings(CancellationToken ct)
        => await Mediator.Send(new GetStudioSettingsQuery(), ct);

    /// <summary>Settings.aspx: save the studio settings; Conflict when they changed since <c>version</c> was read.</summary>
    [HttpPut]
    [Authorize(Policy = StudioPolicies.Admin)]
    public async Task<ActionResult<Result<StudioSettingsEnvelope>>> StudioSettings([FromBody] SaveStudioSettingsCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    /// <summary>Defaults applied by the staff payment / appointment modals when they open.</summary>
    [HttpGet]
    [Authorize]
    public async Task<ActionResult<Result<FormDefaultsDto>>> FormDefaults(CancellationToken ct)
        => await Mediator.Send(new GetFormDefaultsQuery(), ct);

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<string>> StudioName()
        => await Task.FromResult(tenantService.CurrentTenant.TenantName);

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<EnamadDto>> Enamad()
    {
        return new EnamadDto
        {
            EnamadId = tenantService.CurrentTenant.EnamadId,
            EnamadCode = tenantService.CurrentTenant.EnamadCode
        };
    }

    [HttpGet]
    [Authorize]
    public async Task<ActionResult<WorkingHoursDto>> WorkingHours(CancellationToken ct)
        => await Mediator.Send(new GetWorkingHoursQuery(), ct);

    [HttpPut]
    [Authorize]
    public async Task<ActionResult<Result>> WorkingHours(WorkingHoursDto dto, CancellationToken ct)
    {
        var res = await Mediator.Send(new SetSettingCommand(SettingKeys.WorkStartTime, dto.StartTime), ct);
        if (!res.Success)
            return res;
        res = await Mediator.Send(new SetSettingCommand(SettingKeys.WorkEndTime, dto.EndTime), ct);
        if (!res.Success)
            return res;
        res = await Mediator.Send(new SetSettingCommand(SettingKeys.SlotIntervalMinutes, dto.SlotIntervalMinutes.ToString()), ct);
        return res;
    }
}
