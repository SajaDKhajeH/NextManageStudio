namespace Studio.Application.Features.ProjectStatuses.Commands.UpdateProjectStatus
{
    public class UpdateProjectStatusCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<UpdateProjectStatusCommand, Result<long>>
    {
        public async Task<Result<long>> Handle(UpdateProjectStatusCommand request, CancellationToken ct)
        {
            var stepKey = Domain.Enums.ProjectStatuses.Undefined;

            if (request.Step == ((byte)Domain.Enums.ProjectStatuses.ReadyForWorking)|| request.Step == ((byte)Domain.Enums.ProjectStatuses.ReadyForAlbum))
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

            if (request.Step == ((byte)Domain.Enums.ProjectStatuses.SuccessFinished))
            {
                stepKey = Domain.Enums.ProjectStatuses.SuccessFinished;

                var hasSuccessFinishedStatus = await uow.ProjectStatuses.
                    Where(x => x.StepKey == Domain.Enums.ProjectStatuses.SuccessFinished && x.Id != request.Id)
                    .AnyAsync(ct);

                if (hasSuccessFinishedStatus)
                    return Result<long>.Failed("گزینه اتمام پروژه و موفق را فقط برای یک نوع میتوانید مشخص کنید");
            }

            else if (request.Step == ((byte)Domain.Enums.ProjectStatuses.FailedFinished))
            {
                stepKey = Domain.Enums.ProjectStatuses.FailedFinished;

                var hasFailedFinishedStatus = await uow.ProjectStatuses
                    .Where(x => x.StepKey == Domain.Enums.ProjectStatuses.FailedFinished && x.Id != request.Id)
                    .AnyAsync(ct);

                if (hasFailedFinishedStatus)
                    return Result<long>.Failed("گزینه اتمام پروژه و ناموفق را فقط برای یک نوع میتوانید مشخص کنید");
            }
            else if (request.Step == ((byte)Domain.Enums.ProjectStatuses.ReadyForWorking))
            {
                stepKey = Domain.Enums.ProjectStatuses.ReadyForWorking;

                var hasFailedReadyForWorkingStatus = await uow.ProjectStatuses
                    .Where(x => x.StepKey == Domain.Enums.ProjectStatuses.ReadyForWorking && x.Id != request.Id)
                    .AnyAsync(ct);

                if (hasFailedReadyForWorkingStatus)
                    return Result<long>.Failed("گزینه آماده برای طراحی یا تدوین را فقط برای یک نوع میتوانید مشخص کنید");
            }

            var duplicatePriority = await uow.ProjectStatuses
                    .Where(x => x.Priority == request.Priority && x.Id != request.Id)
                    .AnyAsync(ct);

            if (duplicatePriority)
                return Result<long>.Failed("اولویت وارد شده تکراری است!");

            if (!request.Active)
            {
                bool hasProject = await uow.Projects.AnyAsync(x => x.StatusId == request.Id, ct);
                if (hasProject)
                {
                    return Result<long>.Failed("پروژه هایی با این وضعیت وجود دارند که باید اول یک فکری به حالشون بشه");
                }
            }

            var item = await uow.ProjectStatuses
                .Where(x => x.Id == request.Id)
                .SingleOrDefaultAsync(ct);
            if (item == null)
            {
                return Result<long>.Failed("موردی با این شناسه یافت نشد");
            }
            if (!request.Active)
            {
                var hasProjectWithThisStatus = await uow.Projects
                    .Where(x => x.StatusId == request.Id)
                    .AnyAsync(ct);

                if (hasProjectWithThisStatus)
                {
                    return Result<long>.Failed("ابتدا تکلیف پروژه هایی که با این نوع ثبت شده اند را مشخص کنید");
                }
            }

            item.Title = request.Title;
            item.Description = request.Description;
            item.Priority = request.Priority;
            item.Active = request.Active;
            item.StepKey = stepKey;
            item.Color = request.Color;

            uow.ProjectStatuses.Update(item);

            var res = await uow.SaveChangesAsync(ct);

            if (!res.Success)
                return res.Failed<long>();

            return Result<long>.Ok(item.Id);
        }
    }

}
