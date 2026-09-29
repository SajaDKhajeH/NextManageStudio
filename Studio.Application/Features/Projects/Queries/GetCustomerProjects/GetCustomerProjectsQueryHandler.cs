using Studio.Application.Common.Interfaces;
using Studio.Application.Dtos;
using Studio.Domain.Repositories;

namespace Studio.Application.Features.Projects.Queries.GetCustomerProjects;

public class GetCustomerProjectsQueryHandler(
    ICurrentUserService currentUserService,
    IStudioUnitOfWork uow,
    ISettingRepo settingRepo
) : IRequestHandler<GetCustomerProjectsQuery, Result<CustomerPanelViewModel>>
{
    public async Task<Result<CustomerPanelViewModel>> Handle(GetCustomerProjectsQuery request, CancellationToken ct)
    {
        var customerId = currentUserService.UserId;
        var family = await uow.Families
            .AsNoTracking()
            .Include(x => x.Transactions)
            .Where(x => (x.FatherId ?? 0) == customerId || (x.MotherId ?? 0) == customerId)
            .FirstOrDefaultAsync(ct);

        if (family == null)
        {
            return Result<CustomerPanelViewModel>.Failed("اطلاعات مشتری یافت نشد!");
        }


        var panelInfo = new CustomerPanelViewModel
        {
            DebitPrice = family.Transactions.Sum(x => x.BedPrice - x.BesPrice)
        };
        panelInfo.DebitPrice = Math.Max(0, panelInfo.DebitPrice);
        var isSettled = panelInfo.DebitPrice == 0;
        if (!isSettled && family.RequireSettlementForMediaApproval)
        {
            return Result<CustomerPanelViewModel>.Ok(panelInfo);
        }


        string baseUrl = await settingRepo.GetBaseUrlAsync(ct);

        var projects = await uow.Projects
             .AsNoTracking()
             .Where(x => x.FamilyId == family.Id)
             .Select(x => new GetCustomerProjectDto
             {
                 Id = x.Id,
                 Title = x.Title,
                 DeliverDate = "-",//TODO: javad fekr kone bege chikar konim
                 StatusTitle = x.Status == null ? "" : x.Status.Title,
                 StatusColor = x.Status.Color,
                 //Pictures = x.ProjectFiles
                 //   //.Where(f => f.File != null && f.File.IsUploaded && f.ProjectFileType == Domain.Enums.ProjectFileTypes.Picture)
                 //   .Where(f => f.WorkerFile != null && f.WorkerFile.IsUploaded && f.ProjectFileType == Domain.Enums.ProjectFileTypes.Picture)
                 //   .Select(x => new GetCustomerFileDto
                 //   {
                 //       Id = x.Id,
                 //       Title = x.Title,
                 //       Url = (x.WorkerFile != null && x.WorkerFile.IsUploaded && !string.IsNullOrEmpty(baseUrl)) ? $"{baseUrl}{x.WorkerFile.Path}" : "",
                 //       //DesignerFileTitle = (x.WorkerFile != null && x.WorkerFile.IsUploaded) ? x.WorkerFile.Title : ""
                 //       //Url = (x.File != null && x.File.IsUploaded && !string.IsNullOrEmpty(baseUrl)) ? $"{baseUrl}{x.File.Path}" : "",
                 //       //FileTitle = (x.File != null && x.File.IsUploaded) ? x.File.Title : "",
                 //       //DesignerFile = (x.WorkerFile != null && x.WorkerFile.IsUploaded && !string.IsNullOrEmpty(baseUrl)) ? $"{baseUrl}{x.WorkerFile.Path}" : "",
                 //       //DesignerFileTitle = (x.WorkerFile != null && x.WorkerFile.IsUploaded) ? x.WorkerFile.Title : ""
                 //   }).ToList()
             }).ToListAsync(ct);

        var projectIds = projects.Select(x => x.Id).ToList();
        var customerFeedbacks = await uow.CustomerFileReactions
            .Where(x => projectIds.Contains(x.ProjectId))
            .ToListAsync(ct);


        //if (customerFeedbacks.Any())
        //{
        //    foreach (var project in projects)
        //    {
        //        foreach (var pic in project.Pictures)
        //        {
        //            var picFeedback = customerFeedbacks.SingleOrDefault(x => x.ProjectFileId == pic.Id && !x.Deleted);
        //            pic.HasFeedback = picFeedback != null;
        //            if (pic.HasFeedback)
        //            {
        //                pic.IsApproved = picFeedback.IsApproved;
        //                pic.RejectionReason = picFeedback.RejectionReason;
        //            }
        //        }
        //    }
        //}

        panelInfo.Projects = projects;
        return Result<CustomerPanelViewModel>.Ok(panelInfo);
    }
}