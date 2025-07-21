using Studio.Shared.Extentions;

namespace Studio.Application.Features.Projects.Queries.GetCheckList;

public class GetCheckListQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetCheckListQuery, List<ProjectCheckListDto>>
{
    public async Task<List<ProjectCheckListDto>> Handle(GetCheckListQuery request, CancellationToken cancellationToken)
    {
        List<ProjectCheckListDto> items = new List<ProjectCheckListDto>();
        if (request.ProjectId.HasValue)
        {
            var projectCheckList = await uow.Projects
            .AsNoTracking()
            .Where(x => x.Id == request.ProjectId)
            .SelectMany(x => x.CheckList.Select(chk => new ProjectCheckListDto
            {
                Id = chk.ItemId,
                Title = chk.Title,
                DateTime = chk.CreationTime.ToShamsi(),
                Creator = chk.CreatedById.ToString(),
                Done = chk.IsDone
            }))
            .ToListAsync(cancellationToken);

            foreach (var chkList in projectCheckList)
            {
                items.Add(new ProjectCheckListDto
                {
                    Title = chkList.Title,
                    Creator = chkList.Creator,
                    DateTime = chkList.DateTime,
                    Done = chkList.Done
                });
                //var item = items.SingleOrDefault(x => x.Id == chkList.Id);
                //if (item != null)
                //{
                //    item.Title = chkList.Title;
                //    item.DateTime = chkList.DateTime;
                //    item.Creator = chkList.Creator;
                //    item.Done = chkList.Done;
                //}
            }
        }
        else
        {
            items = await uow.Items
               .AsNoTracking()
               .Where(x => x.Id == request.ProjectTypeId)
               .SelectMany(x => x.SubItems.Select(subItem => new ProjectCheckListDto
               {
                   Id = subItem.Id,
                   Title = subItem.Title
               }))
               .ToListAsync(cancellationToken);
        }

        return items;
    }
}
