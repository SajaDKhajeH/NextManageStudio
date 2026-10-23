using Studio.Application.Common.Interfaces;
using Studio.Application.Features.ProjectWorker.Command.DeleteWorkerFile;

namespace Studio.Application.Features.ProjectWorker.Command.DeleteProjectFile;

public class DeleteProjectFileCommandHandler(
    IStudioUnitOfWork uow,
    ICurrentUserService currentUserService
    ) : IRequestHandler<DeleteProjectFileCommand, Result>
{
    public async Task<Result> Handle(DeleteProjectFileCommand request, CancellationToken ct)
    {
        //TODO:
        //var projectFile = await uow.ProjectFiles.FindAsync(request.ProjectFileId, ct);

        //if (projectFile == null)
        //{
        //    return Result.Failed("فایل پروژه با این شناسه یافت نشد!");
        //}

        //if (currentUserService.Role != Domain.Enums.Roles.Admin)
        //{
        //    if (projectFile.WorkerId == currentUserService.UserId)
        //    {
        //        return Result.Failed("شما فقط اجازه حذف تصاویری که ثبت کننده آن خودتان هستید را دارید");
        //    }
        //}

        //projectFile.WorkerFileId = null;

        //var result = await uow.SaveChangesAsync(ct);
        //return result;

        return Result.Failed("not implemented");
    }
}