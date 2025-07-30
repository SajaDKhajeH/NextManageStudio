namespace Studio.Application.Features.ProjectStatuses.Commands.UpdateProjectStatus
{
    public class UpdateProjectStatusCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<UpdateProjectStatusCommand, Result<Guid>>
    {
        public async Task<Result<Guid>> Handle(UpdateProjectStatusCommand request, CancellationToken cancellationToken)
        {
            var stepKey = Domain.Enums.ProjectStatuses.Undefined;

            if (request.Step == ((byte)Domain.Enums.ProjectStatuses.ReadyForWorking))
            {
                stepKey = Domain.Enums.ProjectStatuses.ReadyForWorking;
                //اگر نوع پروژه ای بود که گزینه اتمام پروژه موفق واسش فعال بود
                //نمیتونه نوعی تعریف کنه که گزینه اماده برای طراحی و تدوین واسش فعال باشه
                //و اولویتش بعد از نوع اتمام پروژه موفق باشه
                //یا اتمام پروژه ناموفق باشه

                var successFinishedPriority = await uow.ProjectStatuses.Where
                    (x =>
                        x.StepKey == Domain.Enums.ProjectStatuses.SuccessFinished
                    ).Select(x => x.Priority)
                    .FirstOrDefaultAsync(cancellationToken);
                if (successFinishedPriority != 0 && request.Priority > successFinishedPriority)
                {
                    return Result<Guid>.Failed($"اولویت باید کمتر از {successFinishedPriority} باشد");
                }

                var failedFinishedPriority = await uow.ProjectStatuses.Where
                    (x =>
                        x.StepKey == Domain.Enums.ProjectStatuses.FailedFinished
                    ).Select(x => x.Priority)
                    .FirstOrDefaultAsync(cancellationToken);
                if (failedFinishedPriority != 0 && request.Priority > failedFinishedPriority)
                {
                    return Result<Guid>.Failed($"اولویت باید کمتر از {failedFinishedPriority} باشد");
                }
            }

            if (request.Step == ((byte)Domain.Enums.ProjectStatuses.SuccessFinished))
            {
                stepKey = Domain.Enums.ProjectStatuses.SuccessFinished;

                var hasSuccessFinishedStatus = await uow.ProjectStatuses.
                    Where(x => x.StepKey == Domain.Enums.ProjectStatuses.SuccessFinished && x.Id != request.Id)
                    .AnyAsync(cancellationToken);

                if (hasSuccessFinishedStatus)
                    return Result<Guid>.Failed("گزینه اتمام پروژه و موفق را فقط برای یک نوع میتوانید مشخص کنید");
            }

            if (request.Step == ((byte)Domain.Enums.ProjectStatuses.FailedFinished))
            {
                stepKey = Domain.Enums.ProjectStatuses.FailedFinished;

                var hasFailedFinishedStatus = await uow.ProjectStatuses
                    .Where(x => x.StepKey == Domain.Enums.ProjectStatuses.FailedFinished && x.Id != request.Id)
                    .AnyAsync(cancellationToken);

                if (hasFailedFinishedStatus)
                    return Result<Guid>.Failed("گزینه اتمام پروژه و ناموفق را فقط برای یک نوع میتوانید مشخص کنید");
            }

            var duplicatePriority = await uow.ProjectStatuses
                    .Where(x => x.Priority == request.Priority && x.Id != request.Id)
                    .AnyAsync(cancellationToken);

            if (duplicatePriority)
                return Result<Guid>.Failed("اولویت وارد شده تکراری است!");

            if (!request.Active)
            {
                bool hasProject = await uow.Projects.AnyAsync(x => x.StatusId == request.Id, cancellationToken);
                if (hasProject)
                {
                    return Result<Guid>.Failed("پروژه هایی با این وضعیت وجود دارند که باید اول یک فکری به حالشون بشه");
                }
            }

            var item = await uow.ProjectStatuses
                .Where(x => x.Id == request.Id)
                .SingleOrDefaultAsync(cancellationToken);
            if (item == null)
            {
                return Result<Guid>.Failed("موردی با این شناسه یافت نشد");
            }
            if (!request.Active)
            {
                var hasProjectWithThisStatus = await uow.Projects
                    .Where(x => x.StatusId == request.Id)
                    .AnyAsync(cancellationToken);

                if (hasProjectWithThisStatus)
                {
                    return Result<Guid>.Failed("ابتدا تکلیف پروژه هایی که با این نوع ثبت شده اند را مشخص کنید");
                }
            }

            item.Title = request.Title;
            item.Description = request.Description;
            item.Priority = request.Priority;
            item.Active = request.Active;
            item.StepKey = stepKey;
            item.Color = request.Color;

            uow.ProjectStatuses.Update(item);

            var res = await uow.SaveChangesAsync(cancellationToken);

            if (!res.Success)
                return res.Failed<Guid>();

            return Result<Guid>.Ok(item.Id);
        }
    }

}
