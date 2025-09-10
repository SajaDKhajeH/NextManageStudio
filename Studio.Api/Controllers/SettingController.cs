using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Products.Queries.GetSetting;
using Studio.Shared.Constants;

namespace Studio.Api.Controllers;
public class SettingController(ICurrentTenantService tenantService) : BaseController
{
    [HttpGet]
    [Authorize]
    public async Task<ActionResult<bool>> IsToman(CancellationToken ct)
    {
        var isToman = await Mediator.Send(new GetSettingQuery(SettingKeys.IsToman), ct);
        return isToman == "1";
    }
    [HttpGet]
    [Authorize]
    public async Task<ActionResult<byte>> TaxPercent(CancellationToken ct)
    {
        var taxPercent = await Mediator.Send(new GetSettingQuery(SettingKeys.TaxPercent), ct) ?? "0";
        return byte.Parse(taxPercent);
    }
    [HttpGet]
    public async Task<ActionResult<string>> StudioName()
        => await Task.FromResult(tenantService.CurrentTenant.TenantName);
}
