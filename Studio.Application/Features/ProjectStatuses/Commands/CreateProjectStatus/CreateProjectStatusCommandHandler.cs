using Studio.Domain.Entities.Projects;

namespace Studio.Application.Features.ProjectStatuses.Commands.CreateProjectStatus;

public class CreateProjectStatusCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<CreateProjectStatusCommand, Result<long>>
{
    public async Task<Result<long>> Handle(CreateProjectStatusCommand request, CancellationToken ct)
    {
        var stepKey = Domain.Enums.ProjectStatuses.Undefined;

        if (request.Step == ((byte)Domain.Enums.ProjectStatuses.ReadyForWorking))
        {
            stepKey = Domain.Enums.ProjectStatuses.ReadyForWorking;

            var successFinishedPriority = await uow.ProjectStatuses.Where
                (x =>
                    x.StepKey == Domain.Enums.ProjectStatuses.SuccessFinished
                ).Select(x => x.Priority)
                .FirstOrDefaultAsync(ct);
            if (successFinishedPriority != 0 && request.Priority > successFinishedPriority)
            {
                return Result<long>.Failed($"اولویت باید کمتر از {successFinishedPriority} باشد");
            }

            var failedFinishedPriority = await uow.ProjectStatuses.Where
                (x =>
                    x.StepKey == Domain.Enums.ProjectStatuses.FailedFinished
                ).Select(x => x.Priority)
                .FirstOrDefaultAsync(ct);
            if (failedFinishedPriority != 0 && request.Priority > failedFinishedPriority)
            {
                return Result<long>.Failed($"اولویت باید کمتر از {failedFinishedPriority} باشد");
            }
        }

        if (request.Step == ((byte)Domain.Enums.ProjectStatuses.SuccessFinished))
        {
            stepKey = Domain.Enums.ProjectStatuses.SuccessFinished;

            var hasSuccessFinishedStatus = await uow.ProjectStatuses.
                Where(x => x.StepKey == Domain.Enums.ProjectStatuses.SuccessFinished)
                .AnyAsync(ct);

            if (hasSuccessFinishedStatus)
                return Result<long>.Failed("گزینه اتمام پروژه و موفق را فقط برای یک نوع میتوانید مشخص کنید");
        }

        if (request.Step == ((byte)Domain.Enums.ProjectStatuses.FailedFinished))
        {
            stepKey = Domain.Enums.ProjectStatuses.FailedFinished;

            var hasFailedFinishedStatus = await uow.ProjectStatuses
                .Where(x => x.StepKey == Domain.Enums.ProjectStatuses.FailedFinished)
                .AnyAsync(ct);

            if (hasFailedFinishedStatus)
                return Result<long>.Failed("گزینه اتمام پروژه و ناموفق را فقط برای یک نوع میتوانید مشخص کنید");
        }

        if (request.Step == ((byte)Domain.Enums.ProjectStatuses.ReadyForWorking))
        {
            stepKey = Domain.Enums.ProjectStatuses.ReadyForWorking;

            var hasFailedReadyForWorkingStatus = await uow.ProjectStatuses
                .Where(x => x.StepKey == Domain.Enums.ProjectStatuses.ReadyForWorking)
                .AnyAsync(ct);

            if (hasFailedReadyForWorkingStatus)
                return Result<long>.Failed("گزینه آماده برای طراحی یا تدوین را فقط برای یک نوع میتوانید مشخص کنید");
        }

        var duplicatePriority = await uow.ProjectStatuses
                .Where(x => x.Priority == request.Priority)
                .AnyAsync(ct);

        if (duplicatePriority)
            return Result<long>.Failed("اولویت وارد شده تکراری است!");


        var item = new ProjectStatus
        {
            Title = request.Title,
            Description = request.Description,
            Priority = request.Priority,
            Active = request.Active,
            StepKey = stepKey,
            Color = request.Color
        };

        uow.ProjectStatuses.Add(item);

        var res = await uow.SaveChangesAsync(ct);

        if (!res.Success)
            return res.Failed<long>();

        return Result<long>.Ok(item.Id);
    }
}
