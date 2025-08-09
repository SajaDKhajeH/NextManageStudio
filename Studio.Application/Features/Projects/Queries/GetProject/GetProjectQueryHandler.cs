using Studio.Application.Dtos;
using Studio.Application.Features.Projects.Commands.CreateProject;
using Studio.Application.Features.Projects.Commands.Shared;
using Studio.Application.Features.Projects.Dtos;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Projects.Queries.GetProject;

public class GetProjectQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetProjectQuery, Result<CreateProjectCommand>>
{
    public async Task<Result<CreateProjectCommand>> Handle(GetProjectQuery request, CancellationToken cancellationToken)
    {
        var project = await uow.Projects
        .Where(x => x.Id == request.Id)
        .Select(x => new CreateProjectCommand
        {
            FamilyId = x.FamilyId,
            ProjectTypeId = x.ProjectTypeId,
            ProjectTitle = x.Title,
            StartDate = x.StartDate,
            EndDate = x.EndDate,
            IsForce = x.IsForce,
            DesignerId = x.DesginerId,
            PhotoBaseDir = x.PicturesDirectory,
            EditorId = x.EditorId,
            VideoBaseDir = x.VideosDirectory,
            Locations = x.Locations.Select(x => new ProjectLocationModel
            {
                Id = x.Id,
                Desc = x.Description,
                Expense = x.Price,
                Location = new ItemComboBoxDto { Id = x.ItemId, Title = x.Title }
            }).ToList(),
            Materials = x.Materials.Select(x => new ProjectMaterialModel
            {
                Id = x.Id,
                Desc = x.Description,
                Expense = x.Price,
                Material = new ItemComboBoxDto { Id = x.ItemId, Title = x.Title }
            }).ToList(),
            Photos = x.Pictures.Select(x => new ProjectFileItemModel
            {
                Id = x.Id,
                Desc = x.Description,
                Code = x.Title,
                Worker = new ItemComboBoxDto
                {
                    Id = x.WorkerId ?? Guid.Empty,
                    Title = $"{x.Worker.FirstName} {x.Worker.LastName}"
                }
            }).ToList(),
            Videos = x.Videos.Select(x => new ProjectFileItemModel
            {
                Id = x.Id,
                Desc = x.Description,
                Code = x.Title,
                Worker = new ItemComboBoxDto
                {
                    Id = x.WorkerId ?? Guid.Empty,
                    Title = $"{x.Worker.FirstName} {x.Worker.LastName}"
                }
            }).ToList(),
            CheckList = x.CheckList.Select(x => new ProjectCheckListDto
            {
                Title = x.Title,
                DoneBy = x.DoneBy == null ? "-" : $"{x.DoneBy.FirstName} {x.DoneBy.LastName}",
                IsDone = x.IsDone,
                DoneTime = x.DoneTime == null ? "-" : x.DoneTime.Value.ToShamsiWithTime(),
                ItemId = x.ItemId,
                Priority = x.Priority
            }).ToList(),
        }).FirstOrDefaultAsync(cancellationToken);
        if (project == null)
        {
            return Result<CreateProjectCommand>.Failed("پروژه با این شناسه یافت نشد!");
        }
        return Result<CreateProjectCommand>.Ok(project);
    }
}
