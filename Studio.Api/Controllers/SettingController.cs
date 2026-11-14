using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Studio.Api.Dto;
using Studio.Application.Common;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Products.Queries.GetSetting;
using Studio.Application.Features.Settings.Commands.SetSetting;
using Studio.Application.Features.Settings.Queries.GetWorkingHours;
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

    [HttpGet]
    [Authorize]
    public async Task<ActionResult<byte>> TaxPercent(CancellationToken ct)
    {
        var taxPercent = await Mediator.Send(new GetSettingQuery(SettingKeys.TaxPercent), ct) ?? "0";
        return byte.Parse(taxPercent);
    }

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
