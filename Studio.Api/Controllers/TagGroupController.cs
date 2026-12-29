using Microsoft.AspNetCore.Mvc;
using Studio.Api.Filter;
using Studio.Application.Common;
using Studio.Application.Features.Tags.TagGroups.Commands.CreateTagGroup;
using Studio.Application.Features.Tags.TagGroups.Commands.DeleteTagGroup;
using Studio.Application.Features.Tags.TagGroups.Commands.UpdateTagGroup;
using Studio.Application.Features.Tags.TagGroups.Queries.GetTagGroup;
using Studio.Application.Features.Tags.TagGroups.Queries.GetTagGroups;
using Studio.Domain.Enums;

namespace Studio.Api.Controllers;

[Authorize]
public class TagGroupController : BaseController
{
    [HttpPost]
    [RequirePage(Pages.BasicData)]
    public async Task<ActionResult<Result<long>>> Create(CreateTagGroupCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpPut]
    [RequirePage(Pages.BasicData)]
    public async Task<ActionResult<Result>> Update(UpdateTagGroupCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpDelete]
    [RequirePage(Pages.BasicData)]
    public async Task<ActionResult<Result>> Delete([FromQuery] long id, CancellationToken ct)
        => await Mediator.Send(new DeleteTagGroupCommand(id), ct);

    [HttpGet]
    public async Task<ActionResult<List<TagGroupDto>>> GetAll(CancellationToken ct)
        => await Mediator.Send(new GetTagGroupsQuery(), ct);

    [HttpGet]
    public async Task<ActionResult<Result<TagGroupDetailDto>>> Get([FromQuery] long id, CancellationToken ct)
        => await Mediator.Send(new GetTagGroupQuery(id), ct);
}
