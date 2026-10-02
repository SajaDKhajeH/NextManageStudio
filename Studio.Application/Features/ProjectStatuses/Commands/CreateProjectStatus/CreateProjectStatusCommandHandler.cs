using Studio.Domain.Entities.Projects;

namespace Studio.Application.Features.ProjectStatuses.Commands.CreateProjectStatus;

public class CreateProjectStatusCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<CreateProjectStatusCommand, Result<long>>
{
    public async Task<Result<long>> Handle(CreateProjectStatusCommand request, CancellationToken ct)
    {
        var stepKey = Domain.Enums.ProjectStatuses.Undefined;

        if (request.Step == ((byte)Domain.Enums.ProjectStatuses.ReadyForWorking) ||
            request.Step == ((byte)Domain.Enums.ProjectStatuses.ReadyForAlbum))
        {
            stepKey = (Domain.Enums.ProjectStatuses)request.Step;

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

        if (request.Step != (byte)Domain.Enums.ProjectStatuses.Undefined)
        {
            stepKey = (Domain.Enums.ProjectStatuses)request.Step;

            var hasCurrentStep = await uow.ProjectStatuses
                .Where(x => x.StepKey == stepKey)
                .AnyAsync(ct);

            if (hasCurrentStep)
            {
                return stepKey switch
                {
                    Domain.Enums.ProjectStatuses.SuccessFinished => Result<long>.Failed("گزینه اتمام پروژه و موفق را فقط برای یک نوع میتوانید مشخص کنید"),
                    Domain.Enums.ProjectStatuses.FailedFinished => Result<long>.Failed("گزینه اتمام پروژه و ناموفق را فقط برای یک نوع میتوانید مشخص کنید"),
                    Domain.Enums.ProjectStatuses.ReadyForWorking => Result<long>.Failed("گزینه آماده برای طراحی یا تدوین را فقط برای یک نوع میتوانید مشخص کنید"),
                    Domain.Enums.ProjectStatuses.ReadyForAlbum => Result<long>.Failed("گزینه آماده برای آلبوم را فقط برای یک نوع میتوانید مشخص کنید"),
                    _ => throw new Exception("Invalid request.Step value")
                };
            }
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
