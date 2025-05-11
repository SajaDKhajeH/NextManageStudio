using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Studio.Application.Features.Products.Queries.GetSetting;
using Studio.Shared.Constants;

namespace Studio.Api.Controllers;
public class SettingController : BaseController
{
    [HttpGet]
    [Authorize]
    public async Task<ActionResult<bool>> IsToman()
    {
        var isToman = await Mediator.Send(new GetSettingQuery(SettingKeys.IsToman));
        return isToman == "1";
    }

    [HttpGet]
    public async Task<ActionResult<string>> StudioName()
        => await Mediator.Send(new GetSettingQuery(SettingKeys.StudioName));
}
