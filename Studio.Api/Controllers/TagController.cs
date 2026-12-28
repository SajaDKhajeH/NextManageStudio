using Microsoft.AspNetCore.Mvc;
using Studio.Api.Filter;
using Studio.Application.Common;
using Studio.Application.Features.Tags.Tags.Commands.AssignTagToFamily;
using Studio.Application.Features.Tags.Tags.Commands.AssignTagToProject;
using Studio.Application.Features.Tags.Tags.Commands.CreateTag;
using Studio.Application.Features.Tags.Tags.Commands.DeleteTag;
using Studio.Application.Features.Tags.Tags.Commands.UnassignTagFromFamily;
using Studio.Application.Features.Tags.Tags.Commands.UnassignTagFromProject;
using Studio.Application.Features.Tags.Tags.Commands.UpdateTag;
using Studio.Application.Features.Tags.Tags.Queries.GetTags;
using Studio.Application.Features.Tags.Tags.Queries.GetTagsByFamily;
using Studio.Application.Features.Tags.Tags.Queries.GetTagsByProject;
using Studio.Domain.Enums;

namespace Studio.Api.Controllers;

[Authorize]
public class TagController : BaseController
{
    [HttpPost]
    [RequirePage(Pages.BasicData)]
    public async Task<ActionResult<Result<long>>> Create(CreateTagCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpPut]
    [RequirePage(Pages.BasicData)]
    public async Task<ActionResult<Result>> Update(UpdateTagCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpDelete]
    [RequirePage(Pages.BasicData)]
    public async Task<ActionResult<Result>> Delete([FromQuery] long id, CancellationToken ct)
        => await Mediator.Send(new DeleteTagCommand(id), ct);

    [HttpGet]
    public async Task<ActionResult<List<TagDto>>> GetAll([FromQuery] GetTagsQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);


    [HttpGet]
    public async Task<ActionResult<List<TagDto>>> GetAllForFamily([FromQuery] GetTagsQuery query, CancellationToken ct)
    {
        query = query with
        {
            TagGroupType = Domain.Enums.TagGroupTypes.Family
        };
        return await Mediator.Send(query, ct);
    }

    [HttpGet]
    public async Task<ActionResult<List<TagDto>>> GetAllForProject([FromQuery] GetTagsQuery query, CancellationToken ct)
    {
        query = query with
        {
            TagGroupType = Domain.Enums.TagGroupTypes.Project
        };
        return await Mediator.Send(query, ct);
    }

    [HttpPost]
    public async Task<ActionResult<Result>> AssignToFamily(AssignTagToFamilyCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpPost]
    public async Task<ActionResult<Result>> AssignToProject(AssignTagToProjectCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpDelete]
    public async Task<ActionResult<Result>> UnassignFromFamily([FromQuery] long familyId, [FromQuery] long tagId, CancellationToken ct)
        => await Mediator.Send(new UnassignTagFromFamilyCommand(familyId, tagId), ct);

    [HttpDelete]
    public async Task<ActionResult<Result>> UnassignFromProject([FromQuery] long projectId, [FromQuery] long tagId, CancellationToken ct)
        => await Mediator.Send(new UnassignTagFromProjectCommand(projectId, tagId), ct);

    [HttpGet]
    public async Task<ActionResult<List<FamilyTagDto>>> GetByFamily([FromQuery] long familyId, CancellationToken ct)
        => await Mediator.Send(new GetTagsByFamilyQuery(familyId), ct);

    [HttpGet]
    public async Task<ActionResult<List<ProjectTagDto>>> GetByProject([FromQuery] long projectId, CancellationToken ct)
        => await Mediator.Send(new GetTagsByProjectQuery(projectId), ct);
}
