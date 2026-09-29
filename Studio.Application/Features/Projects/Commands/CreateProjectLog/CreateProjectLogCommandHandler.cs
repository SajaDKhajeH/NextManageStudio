using Studio.Application.Common.Interfaces.Logging;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Projects.Commands.CreateProjectLog;

public class CreateProjectLogCommandHandler(
IStudioUnitOfWork uow,
IProjectActivityLogger activityLogger
) : IRequestHandler<CreateProjectLogCommand, Result>
{
    public async Task<Result> Handle(CreateProjectLogCommand request, CancellationToken ct)
    {
        var exists = await uow.Projects
            .Where(x => x.Id == request.ProjectId)
            .AnyAsync(ct);

        if (!exists)
        {
            var msg = "پروژه‌ای با این شناسه یافت نشد";
            return Result.Failed(msg);
        }

        await activityLogger.LogAsync(
            request.ProjectId,
            request.Text,
            LogTypes.ManualLog,
            true,
            ct);
        return Result.Ok();
    }

}