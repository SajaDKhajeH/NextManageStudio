using Microsoft.AspNetCore.Mvc;
using Studio.Application.Common;
using Studio.Application.Features.Families.Commands.CreateFamily;
using Studio.Application.Features.Families.Commands.CreateFamilyWithDetails;
using Studio.Application.Features.Families.Commands.DeleteFamily;
using Studio.Application.Features.Families.Commands.UpdateFamily;

namespace Studio.Api.Controllers
{
    public class FamilyController : BaseController
    {
        [HttpPost("CreateFamily")]
        public async Task<ActionResult<Result<Guid>>> Create(CreateFamilyCommand command)
 => await Mediator.Send(command);
        [HttpPut("UpdateFamily")]
        public async Task<ActionResult<Result>> Update(UpdateFamilyCommand command)
 => await Mediator.Send(command);
        [HttpDelete("DeleteFamily/{familyId}")]
        public async Task<ActionResult<Result>> DeleteFamily(Guid familyId)
=> await Mediator.Send(new DeleteFamilyCommand(familyId));

        [HttpPost]
        public async Task<ActionResult<Result<Guid>>> CreateFamilyWithDetails(CreateFamilyWithDetailsCommand command)
=> await Mediator.Send(command);


    }
}
