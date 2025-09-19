using Studio.Application.Common.Interfaces;

namespace Studio.Application.Features.Projects.Commands.SubmitProject;

public class SubmitProjectCommandHandler(IStudioUnitOfWork uow, ICurrentTenantService currentTenantService) : IRequestHandler<SubmitProjectCommand, Result>
{
    public async Task<Result> Handle(SubmitProjectCommand request, CancellationToken cancellationToken)
    {
        var tenantId = currentTenantService.CurrentTenant.TenantId;
        var project = await uow.Projects
            .IgnoreQueryFilters()
            .Where(x => x.Deleted == false && x.TenantId == tenantId && x.Id == request.Id)
            .SingleOrDefaultAsync(cancellationToken);

        if (project == null)
        {
            return Result.Failed("پروژه ای با این شناسه یافت نشد!");
        }

        if (project.SubmitStatus == Domain.Enums.ProjectSubmitStatus.Submitted)
        {
            return Result.Failed("این پروژه قبلاً ثبت نهایی شده!!!");
        }

        project.SubmitStatus = Domain.Enums.ProjectSubmitStatus.Submitted;

        var result = await uow.SaveChangesAsync(cancellationToken);
        return result;
    }
}